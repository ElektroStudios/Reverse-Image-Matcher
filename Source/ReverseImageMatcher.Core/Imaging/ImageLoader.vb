Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports SkiaSharp

Namespace Imaging
    ''' <summary>Decodes, orients and resizes image files using SkiaSharp.</summary>
    Public NotInheritable Class ImageLoader
        Private Sub New()
        End Sub

        ' Decode independently of GDI+ (including WebP); apply EXIF orientation.
        ''' <summary>Loads an image and applies its EXIF orientation. The caller owns the returned bitmap.</summary>
        ''' <param name="filePath">Image path to decode.</param>
        ''' <returns>Decoded bitmap.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="InvalidDataException">The image is damaged, unsupported or exceeds the decoded-pixel limit.</exception>
        Public Shared Function Load(filePath As String) As SKBitmap
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            Using stream As FileStream = File.OpenRead(filePath)
                Using codec As SKCodec = SKCodec.Create(stream)
                    If codec Is Nothing Then Throw New InvalidDataException("Unsupported or damaged image: " & filePath)
                    Dim info As SKImageInfo = codec.Info
                    If CLng(info.Width) * info.Height > 100000000L Then Throw New InvalidDataException("Image exceeds the 100 MP safety limit.")
                    Dim bitmap As New SKBitmap(New SKImageInfo(info.Width, info.Height, SKColorType.Bgra8888, If(info.AlphaType = SKAlphaType.Opaque, SKAlphaType.Opaque, SKAlphaType.Premul)))
                    Try
                        Dim result As SKCodecResult = codec.GetPixels(bitmap.Info, bitmap.GetPixels())
                        If result <> SKCodecResult.Success Then Throw New InvalidDataException("Image decode failed: " & result.ToString())
                        Dim orientation As Integer = CInt(codec.EncodedOrigin)
                        If orientation <= 1 OrElse orientation > 8 Then Return bitmap
                        ' EXIF orientations 2–8, mapping source coordinates to destination.
                        Dim w As Integer = bitmap.Width, h As Integer = bitmap.Height
                        Dim swapped As Boolean = orientation >= 5
                        Dim rotated As New SKBitmap(If(swapped, h, w), If(swapped, w, h), SKColorType.Bgra8888, SKAlphaType.Premul)
                        Try
                            Using canvas As New SKCanvas(rotated)
                                Dim matrix As SKMatrix
                                Select Case orientation
                                    Case 2 : matrix = New SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1)
                                    Case 3 : matrix = New SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1)
                                    Case 4 : matrix = New SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1)
                                    Case 5 : matrix = New SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1)
                                    Case 6 : matrix = New SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1)
                                    Case 7 : matrix = New SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1)
                                    Case Else : matrix = New SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1)
                                End Select
                                canvas.SetMatrix(matrix)
                                canvas.DrawBitmap(bitmap, 0, 0)
                            End Using
                            bitmap.Dispose()
                            Return rotated
                        Catch
                            rotated.Dispose()
                            Throw
                        End Try
                    Catch
                        bitmap.Dispose()
                        Throw
                    End Try
                End Using
            End Using
        End Function

        ''' <summary>Resamples a bitmap to the requested dimensions. The caller owns the returned bitmap.</summary>
        ''' <param name="source">Source bitmap.</param>
        ''' <param name="width">Target width in pixels.</param>
        ''' <param name="height">Target height in pixels.</param>
        ''' <returns>Resampled bitmap.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentOutOfRangeException">A target dimension is not positive.</exception>
        Public Shared Function Resize(source As SKBitmap, width As Integer, height As Integer) As SKBitmap
            ArgumentNullException.ThrowIfNull(source)
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width)
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height)
            Dim output As New SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque)
            Using canvas As New SKCanvas(output)
                canvas.Clear(New SKColor(127, 127, 127))
                Using image As SKImage = SKImage.FromBitmap(source)
                    canvas.DrawImage(image, New SKRect(0, 0, width, height), New SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                End Using
            End Using
            Return output
        End Function

        ''' <summary>Encodes an aspect-preserving, reduced preview as PNG.</summary>
        ''' <param name="filePath">Image path.</param>
        ''' <param name="maxSide">Maximum width or height in pixels.</param>
        ''' <returns>PNG-encoded preview bytes.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="ArgumentOutOfRangeException">The maximum side length is not positive.</exception>
        Public Shared Function Preview(filePath As String, Optional maxSide As Integer = 1920) As Byte()
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSide)
            Using source As SKBitmap = Load(filePath)
                Dim scale As Double = Math.Min(1.0, maxSide / CDbl(Math.Max(source.Width, source.Height)))
                Using resized As SKBitmap = Resize(source, Math.Max(1, CInt(source.Width * scale)), Math.Max(1, CInt(source.Height * scale)))
                    Using encoded As SKData = resized.Encode(SKEncodedImageFormat.Png, 100)
                        Return encoded.ToArray()
                    End Using
                End Using
            End Using
        End Function
    End Class
End Namespace
