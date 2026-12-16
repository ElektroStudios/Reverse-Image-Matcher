Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports System.Security.Cryptography
Imports System.Threading
Imports SkiaSharp
Imports Microsoft.ML.OnnxRuntime
Imports ReverseImageMatcher.Core.Models
Imports ReverseImageMatcher.Core.Matching

Namespace Imaging
    ''' <summary>Extracts normalized global and spatial DINOv2 features with ONNX Runtime.</summary>
    Public NotInheritable Class DinoFeatureExtractor
        Implements IImageFeatureExtractor
        Private Const Side As Integer = 224
        Private Const PatchSide As Integer = 16
        Private ReadOnly session As InferenceSession
        Private ReadOnly inputName As String
        Private ReadOnly outputName As String
        ''' <summary>Gets the model and preprocessing identifier used to invalidate cached features.</summary>
        Public ReadOnly Property CacheKey As String Implements IImageFeatureExtractor.CacheKey
        ''' <summary>Gets the inference provider selected for this session.</summary>
        Public ReadOnly Property Provider As String Implements IImageFeatureExtractor.Provider
        ''' <summary>Gets details of a GPU initialization failure when CPU fallback was required.</summary>
        Public ReadOnly Property ProviderWarning As String = ""

        ''' <summary>Initializes the model and validates its input and output tensors.</summary>
        ''' <param name="modelPath">Path to the ONNX model.</param>
        ''' <param name="preferGpu">Whether to attempt GPU acceleration before CPU fallback.</param>
        ''' <param name="deviceId">Zero-based graphics adapter index.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="ArgumentOutOfRangeException">The device index is negative.</exception>
        Public Sub New(modelPath As String, preferGpu As Boolean, Optional deviceId As Integer = 0)
            ArgumentException.ThrowIfNullOrWhiteSpace(modelPath)
            ArgumentOutOfRangeException.ThrowIfNegative(deviceId)
            Using stream As FileStream = File.OpenRead(modelPath)
                Me.CacheKey = "dino-full224-grid4-v1:" & Convert.ToHexString(SHA256.HashData(stream))
            End Using
            If preferGpu Then
                Try
                    Me.session = OpenSession(modelPath, True, deviceId)
                    Me.Provider = "DirectML GPU " & deviceId.ToString() & " (CPU fallback for unsupported operators)"
                Catch ex As Exception
                    Me.ProviderWarning = $"DirectML initialization failed (Adapter {deviceId})." & Environment.NewLine &
                                      $"Stage: {ex.Data("InitializationStage")}" & Environment.NewLine &
                                      $"Exception type: {ex.GetType().FullName}" & Environment.NewLine &
                                      $"HRESULT: 0x{ex.HResult:X8}" & Environment.NewLine &
                                      ex.ToString()
                End Try
            End If
            If Me.session Is Nothing Then
                Me.session = OpenSession(modelPath, False, 0)
                Me.Provider = "CPU"
            End If
            Me.inputName = Me.session.InputMetadata.Keys.Single()
            Me.outputName = "last_hidden_state"
        End Sub

        Private Shared Function OpenSession(model As String, gpu As Boolean, device As Integer) As InferenceSession
            Dim stage As String = "SessionOptions creation/configuration"
            Try
                Using options As New SessionOptions()
                    options.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
                    If gpu Then
                        options.EnableMemoryPattern = False
                        options.ExecutionMode = ExecutionMode.ORT_SEQUENTIAL
                        stage = "AppendExecutionProvider_DML"
                        options.AppendExecutionProvider_DML(device)
                    End If
                    stage = "InferenceSession constructor"
                    Dim instance As New InferenceSession(model, options)
                    Try
                        stage = "Model metadata validation"
                        Dim name As String = instance.InputMetadata.Keys.Single()
                        If Not instance.OutputMetadata.ContainsKey("last_hidden_state") Then Throw New InvalidDataException("Model must expose last_hidden_state.")
                        Dim shape As Integer() = instance.InputMetadata(name).Dimensions
                        If shape.Length <> 4 OrElse (shape(1) > 0 AndAlso shape(1) <> 3) OrElse (shape(2) > 0 AndAlso shape(2) <> Side) OrElse (shape(3) > 0 AndAlso shape(3) <> Side) Then Throw New InvalidDataException("Expected input [batch, 3, 224, 224].")
                        ' Validate actual output shape by running into a preallocated output tensor.
                        Dim warmup(3 * Side * Side - 1) As Single
                        stage = "Warm-up inference (preallocated OrtValues)"
                        RunTensor(instance, name, "last_hidden_state", warmup)
                        stage = "SessionOptions disposal"
                        Return instance
                    Catch
                        instance.Dispose()
                        Throw
                    End Try
                End Using
            Catch ex As Exception
                ex.Data("InitializationStage") = stage
                Throw
            End Try
        End Function

        ' Use managed arrays and preallocated OrtValues, avoiding Span APIs unavailable in VB.
        Private Shared Function RunTensor(instance As InferenceSession, inputName As String, outputName As String, input As Single()) As Single()
            Dim output((1 + PatchSide * PatchSide) * ImageFeatures.Dimensions - 1) As Single
            Using inputValue As OrtValue = OrtValue.CreateTensorValueFromMemory(Of Single)(input, New Long() {1, 3, Side, Side}),
                  outputValue As OrtValue = OrtValue.CreateTensorValueFromMemory(Of Single)(output, New Long() {1, 1 + PatchSide * PatchSide, ImageFeatures.Dimensions}),
                  options As New RunOptions()
                Dim inputNames As String() = {inputName}
                Dim inputValues As OrtValue() = {inputValue}
                Dim outputNames As String() = {outputName}
                Dim outputValues As OrtValue() = {outputValue}
                instance.Run(options, inputNames, inputValues, outputNames, outputValues)
            End Using
            Return output
        End Function

        ''' <summary>Decodes an image and computes its normalized global and spatial feature vectors.</summary>
        ''' <param name="filePath">Path of the image to analyze.</param>
        ''' <param name="cancellation">Token used to cancel processing between inference stages.</param>
        ''' <returns>Features and source file metadata.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="OperationCanceledException">Feature extraction was canceled.</exception>
        ''' <exception cref="IOException">The image changed during extraction.</exception>
        Public Function Extract(filePath As String, cancellation As CancellationToken) As ImageFeatures Implements IImageFeatureExtractor.Extract
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            cancellation.ThrowIfCancellationRequested()
            Dim stamp As New FileInfo(filePath)
            Dim length As Long = stamp.Length, ticks As Long = stamp.LastWriteTimeUtc.Ticks
            Using bitmap As SKBitmap = ImageLoader.Load(filePath)
                Dim input(3 * Side * Side - 1) As Single
                Dim mean As Single() = {0.485F, 0.456F, 0.406F}, std As Single() = {0.229F, 0.224F, 0.225F}
                ' Full-frame resize (no center crop): retain composition at the cost of aspect distortion.
                Using resized As SKBitmap = ImageLoader.Resize(bitmap, Side, Side)
                    Dim pixels As SKColor() = resized.Pixels
                    For y As Integer = 0 To Side - 1
                        For x As Integer = 0 To Side - 1
                            Dim c As SKColor = pixels(y * Side + x)
                            input(y * Side + x) = (c.Red / 255.0F - mean(0)) / std(0)
                            input(Side * Side + y * Side + x) = (c.Green / 255.0F - mean(1)) / std(1)
                            input(2 * Side * Side + y * Side + x) = (c.Blue / 255.0F - mean(2)) / std(2)
                        Next
                    Next
                End Using
                cancellation.ThrowIfCancellationRequested()
                Dim output As Single() = RunTensor(Me.session, Me.inputName, Me.outputName, input)
                Dim d As Integer = ImageFeatures.Dimensions, g As Integer = ImageFeatures.GridSize
                Dim cls(d - 1) As Single, average(d - 1) As Single, regions(g * g * d - 1) As Single
                For k As Integer = 0 To d - 1
                    cls(k) = output(k)
                Next
                For y As Integer = 0 To PatchSide - 1
                    For x As Integer = 0 To PatchSide - 1
                        Dim region As Integer = ((y * g \ PatchSide) * g + (x * g \ PatchSide)) * d
                        For k As Integer = 0 To d - 1
                            Dim value As Single = output((1 + y * PatchSide + x) * d + k)
                            average(k) += value
                            regions(region + k) += value
                        Next
                    Next
                Next
                Normalize(cls)
                Normalize(average)
                For i As Integer = 0 To g * g - 1
                    Normalize(regions, i * d, d)
                Next
                cancellation.ThrowIfCancellationRequested()
                stamp.Refresh()
                If stamp.Length <> length OrElse stamp.LastWriteTimeUtc.Ticks <> ticks Then Throw New IOException("Image changed during extraction.")
                Return New ImageFeatures With {.FilePath = filePath, .Length = length, .ModifiedTicks = ticks, .Width = bitmap.Width, .Height = bitmap.Height, .GlobalVector = cls, .MeanVector = average, .Regions = regions}
            End Using
        End Function

        ''' <summary>Releases the ONNX Runtime inference session.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            Me.session.Dispose()
        End Sub
    End Class
End Namespace
