Option Strict On
Option Explicit On
Option Infer Off

Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports ReverseImageMatcher.Core.Files
Imports ReverseImageMatcher.Core.Imaging
Imports ReverseImageMatcher.Core.Matching
Imports ReverseImageMatcher.Core.Models
Imports ReverseImageMatcher.Core.Storage
Imports ReverseImageMatcher.WinForms.Theming

''' <summary>Displays suggested source images and manages the current review session.</summary>
Partial Public Class MainForm
    ''' <summary>Filename of the persistent matching database.</summary>
    Private Const DatabaseFileName As String = "index.sqlite3"
    Private ReadOnly dataFolder As String
    Private ReadOnly logLock As New Object()
    Private engine As ReviewSession
    Private cancellation As CancellationTokenSource
    Private files As String() = Array.Empty(Of String)()
    Private position As Integer = -1
    Private candidateIndex As Integer
    Private candidates As New List(Of MatchCandidate)
    Private query As ImageFeatures
    Private busy As Boolean
    Private resetInProgress As Boolean
    Private stopRequested As Boolean
    Private workFinished As TaskCompletionSource(Of Boolean)
    Private ReadOnly acceptedPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly skippedPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly alreadyNamedPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly unreadablePaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly sessionRenames As New Stack(Of SessionRename)()
    Private activeOriginals As String
    Private activeGenerated As String
    Private ReadOnly previewTimer As New System.Windows.Forms.Timer With {.Interval = 180}
    Private ReadOnly indexProgressTimer As New System.Windows.Forms.Timer With {.Interval = 33}
    Private ReadOnly indexProgressLock As New Object()
    Private indexProgressPending As Boolean
    Private indexProgressDone As Integer
    Private indexProgressTotal As Integer
    Private indexProgressMessage As String
    Private resizingWindow As Boolean
    Private draggingLogSplitter As Boolean
    Private refreshRequested As Boolean
    Private generatedPreviewBounds As Size
    Private originalPreviewBounds As Size

    Private NotInheritable Class SessionRename
        ''' <summary>Creates an immutable reference to a accepted match in this session.</summary>
        '''
        ''' <param name="record">
        ''' The record.
        ''' </param>
        '''
        ''' <param name="originals">
        ''' The originals.
        ''' </param>
        '''
        ''' <param name="generated">
        ''' The generated.
        ''' </param>
        '''
        ''' <exception cref="ArgumentNullException"></exception>
        Public Sub New(record As RenameRecord, originals As String, generated As String)
            ArgumentNullException.ThrowIfNull(record)
            Me.Record = record
            Me.Originals = originals
            Me.Generated = generated
        End Sub

        ''' <summary>Gets the accepted match owned by this application session.</summary>
        Public ReadOnly Property Record As RenameRecord
        ''' <summary>Gets the original image folder used for this rename.</summary>
        Public ReadOnly Property Originals As String
        ''' <summary>Gets the unidentified image folder used for this rename.</summary>
        Public ReadOnly Property Generated As String
    End Class
    Private reviewTopK As Integer
    Private skipAlreadyNamed As Boolean
    Private previewValid As Boolean

    ''' <summary>Initializes the image review window and its default settings.</summary>
    Public Sub New()
        Me.New(ApplicationDataPaths.CurrentFolder)
    End Sub

    ' Allows isolated UI tests without touching the user's database.
    ''' <summary>Initializes the review window using an isolated application data folder.</summary>
    ''' <param name="localDataFolder">The folder for persistent application data.</param>
    Friend Sub New(localDataFolder As String)
        Me.dataFolder = localDataFolder
        Me.InitializeComponent()
        Directory.CreateDirectory(Me.dataFolder)
        Me.Text = $"{ApplicationDataPaths.ProductName} v{My.Application.Info.Version} ({If(Environment.Is64BitProcess, "64-bit", "32-bit")})"
        AddHandler Me.previewTimer.Tick, AddressOf Me.RefreshPreviewTick
        AddHandler Me.indexProgressTimer.Tick, AddressOf Me.IndexProgressTick
        AddHandler Me.picOriginal.SizeChanged, AddressOf Me.PreviewSizeChanged
        AddHandler Me.picGenerated.SizeChanged, AddressOf Me.PreviewSizeChanged
        AddHandler Me.picOriginal.MouseDoubleClick, AddressOf Me.OpenPreviewFile
        AddHandler Me.picGenerated.MouseDoubleClick, AddressOf Me.OpenPreviewFile
        Me.txtOriginals.Text = "C:\Windows\Web\Wallpaper\Windows\Fantasy (Girls)"
        Me.txtGenerated.Text = "C:\Users\Administrador\Downloads\Wallpapers\walls"
        Me.txtModel.Text = Path.Combine(AppContext.BaseDirectory, "models", "dinov2-small.onnx")
        Me.txtOriginals.AllowDrop = True
        Me.txtGenerated.AllowDrop = True
        Me.txtModel.AllowDrop = True
        Me.UpdateControls()
        Me.ActiveControl = Me.txtOriginals
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        DarkTheme.ApplyTitleBar(Me.Handle)
    End Sub

    ''' <summary>Gets the single existing path accepted by the specified configuration field.</summary>
    ''' <param name="field">The destination path editor.</param>
    ''' <param name="e">The drag operation data and allowed effects.</param>
    ''' <returns>The accepted path, or Nothing when the drop is not allowed.</returns>
    Private Function GetDroppedPath(field As TextBox, e As DragEventArgs) As String
        If Me.busy OrElse Me.resetInProgress OrElse Me.engine IsNot Nothing OrElse
            field.[ReadOnly] OrElse Not field.Enabled OrElse
            (e.AllowedEffect And DragDropEffects.Copy) <> DragDropEffects.Copy OrElse
            e.Data Is Nothing OrElse Not e.Data.GetDataPresent(DataFormats.FileDrop, False) Then Return Nothing

        Dim paths As String() = TryCast(e.Data.GetData(DataFormats.FileDrop, False), String())
        If paths Is Nothing OrElse paths.Length <> 1 OrElse String.IsNullOrWhiteSpace(paths(0)) Then Return Nothing

        Dim droppedPath As String = paths(0)
        If field Is Me.txtModel Then
            If String.Equals(Path.GetExtension(droppedPath), ".onnx", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(droppedPath) Then Return droppedPath
        ElseIf (field Is Me.txtOriginals OrElse field Is Me.txtGenerated) AndAlso Directory.Exists(droppedPath) Then
            Return droppedPath
        End If
        Return Nothing
    End Function

    ''' <summary>Advertises a copy effect only for a valid single path without changing the editor.</summary>
    ''' <param name="sender">The destination path editor.</param>
    ''' <param name="e">The current drag operation.</param>
    Friend Sub PathField_DragEnterOrOver(sender As Object, e As DragEventArgs) Handles txtOriginals.DragEnter, txtGenerated.DragEnter, txtModel.DragEnter,
                                                                                     txtOriginals.DragOver, txtGenerated.DragOver, txtModel.DragOver
        Dim field As TextBox = DirectCast(sender, TextBox)
        e.Effect = If(Me.GetDroppedPath(field, e) IsNot Nothing, DragDropEffects.Copy, DragDropEffects.None)
    End Sub

    ''' <summary>Revalidates the drop and replaces the path editor text only on success.</summary>
    ''' <param name="sender">The destination path editor.</param>
    ''' <param name="e">The completed drag operation.</param>
    Friend Sub PathField_DragDrop(sender As Object, e As DragEventArgs) Handles txtOriginals.DragDrop, txtGenerated.DragDrop, txtModel.DragDrop
        Dim field As TextBox = DirectCast(sender, TextBox)
        Dim droppedPath As String = Me.GetDroppedPath(field, e)
        e.Effect = DragDropEffects.None
        If droppedPath Is Nothing Then Return
        field.Text = droppedPath
        e.Effect = DragDropEffects.Copy
    End Sub

    Private Sub BrowseFolder(field As TextBox)
        Using dialog As New FolderBrowserDialog With {.Description = If(field Is Me.txtOriginals, "Select the original image folder", "Select the unidentified image folder"), .UseDescriptionForTitle = True}
            If Directory.Exists(field.Text) Then dialog.SelectedPath = field.Text
            If dialog.ShowDialog(Me) = DialogResult.OK Then field.Text = dialog.SelectedPath
        End Using
    End Sub
    Private Sub BtnOriginals_Click(sender As Object, e As EventArgs) Handles btnOriginals.Click
        Me.BrowseFolder(Me.txtOriginals)
    End Sub
    Private Sub BtnGenerated_Click(sender As Object, e As EventArgs) Handles btnGenerated.Click
        Me.BrowseFolder(Me.txtGenerated)
    End Sub
    Private Sub BtnModel_Click(sender As Object, e As EventArgs) Handles btnModel.Click
        Using dialog As New OpenFileDialog With {.Filter = "ONNX models (*.onnx)|*.onnx", .CheckFileExists = True}
            If dialog.ShowDialog(Me) = DialogResult.OK Then Me.txtModel.Text = dialog.FileName
        End Using
    End Sub
    ''' <summary>Opens the application data folder in Windows File Explorer.</summary>
    ''' <param name="sender">The log button.</param>
    ''' <param name="e">The click event arguments.</param>
    Private Sub BtnLog_Click(sender As Object, e As EventArgs) Handles btnLog.Click
        Try
            NativeMethods.OpenPath(Me.dataFolder)
        Catch ex As Exception
            DarkDialog.ShowError(Me, "Could not open the application data folder:" & Environment.NewLine & Me.dataFolder & Environment.NewLine & ex.Message)
        End Try
    End Sub

    Private Sub Log(message As String)
        Dim line As String = Date.Now.ToString("HH:mm:ss") & "  " & message
        SyncLock Me.logLock
            Try
                File.AppendAllText(Path.Combine(Me.dataFolder, "activity.log"), line & Environment.NewLine, Encoding.UTF8)
            Catch ex As IOException
                ' Keep the UI usable even when the optional activity log cannot be written.
                Trace.TraceWarning("Could not write activity log: " & ex.Message)
            Catch ex As UnauthorizedAccessException
                Trace.TraceWarning("Could not access activity log: " & ex.Message)
            End Try
        End SyncLock
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If Me.InvokeRequired Then
            Me.BeginInvoke(New Action(Sub() Me.AppendLog(line)))
        Else
            Me.AppendLog(line)
        End If
    End Sub
    Private Sub AppendLog(line As String)
        If Not Me.resetInProgress Then Me.txtLog.AppendLine(line)
    End Sub
    Private Sub ShowProgress(done As Integer, total As Integer, message As String)
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If Me.InvokeRequired Then
            Me.BeginInvoke(New Action(Sub() Me.ShowProgress(done, total, message)))
            Return
        End If
        If Not Me.busy OrElse Me.resetInProgress OrElse Me.stopRequested Then Return
        Me.bar.Maximum = Math.Max(1, total)
        Me.bar.Value = Math.Clamp(done, 0, Me.bar.Maximum)
        Me.lblStatus.Text = message
    End Sub
    ' Publish every completed file, coalescing UI paints to at most ~30 Hz.
    ' The indexing worker never waits for the UI or queues one delegate per image.
    Private Sub ReportIndexProgress(done As Integer, total As Integer, filePath As String)
        SyncLock Me.indexProgressLock
            Me.indexProgressDone = done
            Me.indexProgressTotal = total
            Me.indexProgressMessage = $"Indexing original images {done:N0}/{total:N0}" & If(String.IsNullOrEmpty(filePath), "", ": " & Path.GetFileName(filePath))
            Me.indexProgressPending = True
        End SyncLock
    End Sub

    Private Sub IndexProgressTick(sender As Object, e As EventArgs)
        Me.FlushIndexProgress()
    End Sub

    Private Sub FlushIndexProgress()
        Dim done As Integer
        Dim total As Integer
        Dim message As String
        SyncLock Me.indexProgressLock
            If Not Me.indexProgressPending Then Return
            done = Me.indexProgressDone
            total = Me.indexProgressTotal
            message = Me.indexProgressMessage
            Me.indexProgressPending = False
        End SyncLock
        Me.ShowProgress(done, total, message)
    End Sub

    ''' <summary>Indicates whether an operation is in progress independently of the visual state of the controls.</summary>
    Friend ReadOnly Property IsProcessing As Boolean
        Get
            Return Me.busy OrElse Me.resetInProgress
        End Get
    End Property

    Private Function CanNavigateReview() As Boolean
        Return Not Me.busy AndAlso Not Me.resetInProgress AndAlso Me.engine IsNot Nothing AndAlso
            Me.query IsNot Nothing AndAlso Me.picGenerated.BackgroundImage IsNot Nothing AndAlso
            Me.candidateIndex >= 0 AndAlso Me.candidateIndex < Me.candidates.Count
    End Function

    Private Sub UpdateControls()
        Dim idle As Boolean = Not Me.busy AndAlso Not Me.resetInProgress
        Dim ready As Boolean = Me.CanNavigateReview()
        Dim configurationLocked As Boolean = Not idle OrElse Me.engine IsNot Nothing
        Me.btnStart.Enabled = Not Me.resetInProgress AndAlso (Not Me.busy OrElse Me.engine IsNot Nothing)
        Me.btnCancel.Enabled = Not Me.resetInProgress AndAlso ((Me.busy AndAlso Me.cancellation IsNot Nothing AndAlso Not Me.cancellation.IsCancellationRequested) OrElse (idle AndAlso Me.engine IsNot Nothing))
        ' Never disable a focused review button just because an async operation started.
        ' Handlers independently reject re-entrant clicks while busy.
        If Not Me.busy OrElse Me.resetInProgress Then
            Me.UpdateReviewControls(ready)
        End If
        Me.btnReset.Enabled = Not Me.resetInProgress
        Me.btnLog.Enabled = Not Me.resetInProgress
        For Each field As TextBox In New TextBox() {Me.txtOriginals, Me.txtGenerated, Me.txtModel}
            field.[ReadOnly] = configurationLocked
            field.TabStop = Not configurationLocked
        Next
        For Each control As Control In New Control() {Me.btnOriginals, Me.btnGenerated, Me.btnModel, Me.chkGpu, Me.chkOriginalSubfolders, Me.chkGeneratedSubfolders, Me.chkSkipAlreadyNamed}
            control.Enabled = Not configurationLocked
        Next
        Me.numDevice.IsReadOnly = configurationLocked OrElse Not Me.chkGpu.Checked
        Me.numTopK.IsReadOnly = configurationLocked
    End Sub

    ''' <summary>Updates the review actions after transient work has finished.</summary>
    ''' <param name="ready">Whether the current image can be reviewed.</param>
    Private Sub UpdateReviewControls(ready As Boolean)
        Me.btnAccept.Enabled = ready AndAlso Me.previewValid
        Me.btnReject.Enabled = ready
        Me.btnPrevious.Enabled = ready AndAlso Me.candidateIndex > 0
        Me.btnSkip.Enabled = ready
        Me.btnPreviousImage.Enabled = ready AndAlso Me.FindReviewable(Me.position, -1) >= 0
        Me.RefreshUndoAvailability()
    End Sub

    Private Sub RefreshUndoAvailability()
        If Me.busy AndAlso Not Me.resetInProgress Then Return
        If Me.btnUndo IsNot Nothing Then Me.btnUndo.Enabled = Me.IsUndoAvailable()
    End Sub

    Private Function IsUndoAvailable() As Boolean
        If Me.busy OrElse Me.resetInProgress OrElse Me.sessionRenames.Count = 0 Then Return False
        Dim entry As SessionRename = Me.sessionRenames.Peek()
        Dim databasePath As String = Path.Combine(Me.dataFolder, DatabaseFileName)
        If Not File.Exists(databasePath) Then Return False
        Try
            Using store As New FeatureStore(databasePath)
                Dim renamer As New RenameService(store, entry.Originals, entry.Generated)
                Return renamer.CanUndoRecord(entry.Record)
            End Using
        Catch ex As Exception
            Trace.TraceWarning("Could not check session rename: " & ex.Message)
            Return False
        End Try
    End Function

    Protected Overrides Sub OnActivated(e As EventArgs)
        MyBase.OnActivated(e)
        Me.RefreshUndoAvailability()
    End Sub

    Private Sub ChkGpu_CheckedChanged(sender As Object, e As EventArgs) Handles chkGpu.CheckedChanged
        ' Checked can change while InitializeComponent is still constructing the form.
        If Me.numDevice IsNot Nothing Then Me.numDevice.IsReadOnly = Not Me.chkGpu.Checked OrElse Me.busy OrElse Me.resetInProgress OrElse Me.engine IsNot Nothing
    End Sub

    Private Sub ClearReview()
        Me.query = Nothing
        Me.previewTimer.Stop()
        Me.refreshRequested = False
        Me.candidates.Clear()
        Me.candidateIndex = 0
        Me.btnAccept.Text = "Accept (rename unidentified image)"
        Me.previewValid = False
        Me.generatedPreviewBounds = System.Drawing.Size.Empty
        Me.originalPreviewBounds = System.Drawing.Size.Empty
        Me.SetPicture(Me.picOriginal, Nothing)
        Me.SetPicture(Me.picGenerated, Nothing)
        Me.lblOriginal.Text = "Suggested original image — no image"
        Me.lblGenerated.Text = "Unidentified image — no image"
    End Sub
    ' Associate the file with the bitmap actually displayed, not the next pending candidate.
    Friend Sub SetPicture(picture As DarkPictureBox, value As Image, Optional filePath As String = Nothing)
        If value IsNot Nothing Then ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
        Dim old As Image = picture.BackgroundImage
        picture.Tag = If(value Is Nothing, Nothing, filePath)
        picture.BackgroundImage = value
        Me.UpdatePreviewHelp(picture)
        If old IsNot Nothing AndAlso old IsNot value Then old.Dispose()
    End Sub

    Private Sub UpdatePreviewHelp(picture As DarkPictureBox)
        Dim message As String = If(picture Is Me.picOriginal,
            "The suggested original image will appear here. The original file is never renamed.",
            "The unidentified image will appear here. Only this file is renamed when you accept a match.")
        If picture.BackgroundImage Is Nothing Then
            Me.Help(picture, message)
            picture.Cursor = Cursors.Default
        Else
            Me.helpTips.Hide(picture)
            Me.helpTips.SetToolTip(picture, String.Empty)
            picture.AccessibleDescription = "Double-click to open the full-size image in your default image viewer."
            picture.Cursor = Cursors.Hand
        End If
    End Sub

    ''' <summary>Opens the displayed image with its registered default application.</summary>
    ''' <param name="sender">The image preview control.</param>
    ''' <param name="e">The mouse event arguments.</param>
    Private Sub OpenPreviewFile(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left Then Return
        Dim picture As DarkPictureBox = TryCast(sender, DarkPictureBox)
        If picture Is Nothing OrElse picture.BackgroundImage Is Nothing Then Return
        Dim filePath As String = TryCast(picture.Tag, String)
        If String.IsNullOrEmpty(filePath) Then Return
        Try
            If Not File.Exists(filePath) Then Throw New FileNotFoundException("The displayed image file no longer exists.", filePath)
            NativeMethods.OpenPath(filePath)
        Catch ex As Exception
            DarkDialog.ShowError(Me, "Could not open the image:" & Environment.NewLine & filePath & Environment.NewLine & ex.Message)
        End Try
    End Sub
    Private Sub PreviewSizeChanged(sender As Object, e As EventArgs)
        Me.SchedulePreviewRefresh()
    End Sub

    Protected Overrides Sub OnResizeBegin(e As EventArgs)
        MyBase.OnResizeBegin(e)
        Me.resizingWindow = True
        Me.previewTimer.Stop()
    End Sub

    Protected Overrides Sub OnResizeEnd(e As EventArgs)
        MyBase.OnResizeEnd(e)
        Me.resizingWindow = False
        Me.SchedulePreviewRefresh()
    End Sub

    Private Sub SchedulePreviewRefresh()
        If Me.IsDisposed OrElse Me.Disposing OrElse Me.query Is Nothing Then Return
        Me.refreshRequested = True
        If Me.busy OrElse Me.resetInProgress OrElse Me.resizingWindow OrElse Me.draggingLogSplitter Then Return
        Me.previewTimer.Stop()
        Me.previewTimer.Start()
    End Sub

    Private Async Sub RefreshPreviewTick(sender As Object, e As EventArgs)
        Me.previewTimer.Stop()
        If Me.IsDisposed OrElse Me.Disposing OrElse Me.query Is Nothing OrElse Me.resetInProgress OrElse Me.busy OrElse Me.resizingWindow OrElse Me.draggingLogSplitter OrElse Me.WindowState = FormWindowState.Minimized Then Return
        Me.refreshRequested = False
        If Not Me.previewValid OrElse Me.candidateIndex >= Me.candidates.Count Then Return
        Dim original As ImageFeatures = Me.candidates(Me.candidateIndex).Original
        Dim generatedBounds As Size = Me.picGenerated.ClientSize
        Dim originalBounds As Size = Me.picOriginal.ClientSize
        If generatedBounds = Me.generatedPreviewBounds AndAlso originalBounds = Me.originalPreviewBounds Then Return
        If generatedBounds.Width <= 0 OrElse generatedBounds.Height <= 0 OrElse originalBounds.Width <= 0 OrElse originalBounds.Height <= 0 Then Return
        Dim resizeGenerated As Boolean = PreviewRenderer.Fit(New Size(Me.query.Width, Me.query.Height), generatedBounds) <> Me.picGenerated.BackgroundImage.Size
        Dim resizeOriginal As Boolean = PreviewRenderer.Fit(New Size(original.Width, original.Height), originalBounds) <> Me.picOriginal.BackgroundImage.Size
        If Not resizeGenerated AndAlso Not resizeOriginal Then
            Me.generatedPreviewBounds = generatedBounds
            Me.originalPreviewBounds = originalBounds
            Return
        End If
        ' Keep the existing bitmaps visible while producing the replacement previews.
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                             Try
                                 If resizeGenerated Then Await Me.LoadPreviewAsync(Me.picGenerated, Me.query.FilePath, generatedBounds, token).ConfigureAwait(True)
                                 Me.generatedPreviewBounds = generatedBounds
                                 If resizeOriginal Then Await Me.LoadPreviewAsync(Me.picOriginal, original.FilePath, originalBounds, token).ConfigureAwait(True)
                                 Me.originalPreviewBounds = originalBounds
                             Catch ex As OperationCanceledException
                                 Throw
                             Catch ex As Exception
                                 Me.Log("Could not refresh resized preview: " & ex.Message)
                             End Try
                         End Function).ConfigureAwait(True)
    End Sub

    Private Async Function LoadPreviewAsync(picture As DarkPictureBox, filePath As String, bounds As Size, token As CancellationToken) As Task
        If bounds.Width <= 0 OrElse bounds.Height <= 0 Then Throw New InvalidOperationException("The image preview has no available space.")
        Dim rendered As Bitmap = Await Task.Run(Function() PreviewRenderer.Load(filePath, bounds, token), token).ConfigureAwait(True)
        Try
            token.ThrowIfCancellationRequested()
            Me.SetPicture(picture, rendered, filePath)
            rendered = Nothing
        Finally
            If rendered IsNot Nothing Then rendered.Dispose()
        End Try
    End Function

    ' All awaits in this form resume on the Windows Forms synchronization context.
    ' Task.Run performs background work; continuations update controls and session state.
    Private Async Function RunBusy(work As Func(Of CancellationToken, Task)) As Task
        If Me.busy OrElse Me.resetInProgress Then Return
        Me.busy = True
        Me.workFinished = New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)
        Me.cancellation = New CancellationTokenSource()
        Me.UpdateControls()
        Try
            Await work(Me.cancellation.Token).ConfigureAwait(True)
        Catch ex As OperationCanceledException
            Me.Log("Cancelled. Cached work has been retained.")
            If Not Me.resetInProgress Then Me.lblStatus.Text = "Review stopped. Click Scan images to resume reviewing unaccepted images."
        Catch ex As Exception
            Me.Log(ex.ToString())
            Me.lblStatus.Text = "Error — see activity log."
            If Not Me.resetInProgress Then DarkDialog.ShowError(Me, ex.Message)
        Finally
            Me.cancellation.Dispose()
            Me.cancellation = Nothing
            Me.busy = False
            Try
                If Me.stopRequested AndAlso Not Me.resetInProgress Then
                    Me.EndReview("Review stopped. Click Scan images to resume reviewing unaccepted images.")
                End If
            Finally
                Me.stopRequested = False
                Me.UpdateControls()
                Me.workFinished.TrySetResult(True)
                If Me.refreshRequested Then Me.SchedulePreviewRefresh()
            End Try
        End Try
    End Function
    Private Async Sub BtnStart_Click(sender As Object, e As EventArgs) Handles btnStart.Click
        If Me.busy OrElse Me.resetInProgress Then Return
        Await Me.RunBusy(AddressOf Me.StartScanAsync).ConfigureAwait(True)
    End Sub
    Private Async Function StartScanAsync(token As CancellationToken) As Task
        Me.ClearReview()
        Me.bar.Value = 0
        Me.bar.Maximum = 1
        Me.lblStatus.Text = "Preparing scan…"
        If Me.engine IsNot Nothing Then
            Me.engine.Dispose()
            Me.engine = Nothing
        End If
        Dim originals As String = ImageFiles.Root(Me.txtOriginals.Text)
        Dim generated As String = ImageFiles.Root(Me.txtGenerated.Text)
        Dim modelPath As String = Me.txtModel.Text
        Dim gpu As Boolean = Me.chkGpu.Checked
        Dim device As Integer = Me.numDevice.Value
        Dim originalSubfolders As Boolean = Me.chkOriginalSubfolders.Checked
        Dim generatedSubfolders As Boolean = Me.chkGeneratedSubfolders.Checked
        Me.reviewTopK = CInt(Me.numTopK.Value)
        Me.skipAlreadyNamed = Me.chkSkipAlreadyNamed.Checked
        ImageFiles.ValidateRoots(originals, generated)
        Me.position = -1
        Me.files = Array.Empty(Of String)()
        Me.acceptedPaths.Clear()
        Me.skippedPaths.Clear()
        Me.alreadyNamedPaths.Clear()
        Me.unreadablePaths.Clear()
        Me.lblMatch.Text = "Checking which unidentified images still need review…"
        Dim newEngine As ReviewSession = Nothing
        SyncLock Me.indexProgressLock
            Me.indexProgressPending = False
        End SyncLock
        Me.indexProgressTimer.Start()
        Try
            Await Task.Run(Sub()
                               Dim extractor As DinoFeatureExtractor = Nothing
                               Dim store As FeatureStore = Nothing
                               Try
                                   store = New FeatureStore(Path.Combine(Me.dataFolder, DatabaseFileName))
                                   Dim renamer As New RenameService(store, originals, generated)
                                   Dim warnings As List(Of String) = renamer.Recover()
                                   For Each warning As String In warnings
                                       Me.Log(warning)
                                   Next
                                   If warnings.Count > 0 Then Throw New IOException("Unresolved rename journal entries. Review activity.log before continuing.")
                                   Dim pending As New List(Of String)
                                   For Each generatedPath As String In ImageFiles.Enumerate(generated, generatedSubfolders, token)
                                       token.ThrowIfCancellationRequested()
                                       Try
                                           If Not renamer.AlreadyAccepted(generatedPath) Then pending.Add(generatedPath)
                                       Catch ex As IOException
                                           Me.Log("Cannot read unidentified image: " & generatedPath & " — " & ex.Message)
                                       End Try
                                   Next
                                   token.ThrowIfCancellationRequested()
                                   Me.files = pending.ToArray()
                                   ' With no pending unidentified images, there is nothing to infer or index.
                                   If Me.files.Length = 0 Then Return
                                   Dim model As String = Path.GetFullPath(modelPath)
                                   If Not File.Exists(model) Then Throw New FileNotFoundException("Model missing. Run Download-ModelAndBuild.ps1 or select dinov2-small.onnx.", model)
                                   extractor = New DinoFeatureExtractor(model, gpu, device)
                                   Me.Log("Inference: " & extractor.Provider)
                                   If extractor.ProviderWarning <> "" Then Me.Log(extractor.ProviderWarning)
                                   newEngine = New ReviewSession(extractor, store, originals, generated)
                                   extractor = Nothing
                                   store = Nothing
                                   newEngine.Index(originals, AddressOf Me.ReportIndexProgress, AddressOf Me.Log, originalSubfolders, token)
                               Finally
                                   If extractor IsNot Nothing Then extractor.Dispose()
                                   If store IsNot Nothing Then store.Dispose()
                               End Try
                           End Sub, token).ConfigureAwait(True)
            Me.indexProgressTimer.Stop()
            Me.FlushIndexProgress()
            token.ThrowIfCancellationRequested()
            If Me.files.Length = 0 Then
                Me.CompleteReview()
                Return
            End If
            Me.engine = newEngine
            Me.activeOriginals = originals
            Me.activeGenerated = generated
            newEngine = Nothing
        Finally
            Me.indexProgressTimer.Stop()
            SyncLock Me.indexProgressLock
                Me.indexProgressPending = False
            End SyncLock
            If newEngine IsNot Nothing Then newEngine.Dispose()
        End Try
        Me.Log($"Indexed {Me.engine.OriginalCount} originals; {Me.files.Length} unidentified files to review.")
        Await Me.AdvanceAsync(token).ConfigureAwait(True)
    End Function

    ' Returns the next reviewable file in either direction, excluding already accepted images.
    Private Function FindReviewable(start As Integer, direction As Integer) As Integer
        Return ReviewNavigation.FindReviewable(Me.files, start, direction, Me.acceptedPaths, Me.unreadablePaths, Me.alreadyNamedPaths)
    End Function

    Private Function AdvanceAsync(token As CancellationToken) As Task
        Return Me.NavigateAsync(1, token)
    End Function

    Private Async Function NavigateAsync(direction As Integer, token As CancellationToken) As Task
        Dim originPosition As Integer = Me.position
        Dim nextPosition As Integer = Me.FindReviewable(Me.position, direction)
        If direction < 0 AndAlso nextPosition < 0 Then Return
        Me.ClearReview()
        While nextPosition >= 0 OrElse direction < 0
            token.ThrowIfCancellationRequested()
            If nextPosition < 0 Then
                ' Earlier files were unreadable. Try the original position, then move forward.
                direction = 1
                nextPosition = Me.FindReviewable(originPosition - 1, direction)
                If nextPosition < 0 Then Exit While
            End If
            Me.position = nextPosition
            Dim currentPath As String = Me.files(Me.position)
            Me.ShowProgress(Me.position + 1, Me.files.Length, $"Matching {Me.position + 1}/{Me.files.Length}: {Path.GetFileName(currentPath)}")
            Try
                If Await Me.PrepareReviewImageAsync(currentPath, token).ConfigureAwait(True) Then Return
                Me.ClearReview()
                nextPosition = Me.FindReviewable(Me.position, direction)
                Continue While
            Catch ex As OperationCanceledException
                Me.ClearReview()
                Throw
            Catch ex As Exception
                Me.Log("Cannot review unidentified image: " & currentPath & " — " & ex.Message)
                Me.skippedPaths.Add(currentPath)
                Me.unreadablePaths.Add(currentPath)
                Me.ClearReview()
                nextPosition = Me.FindReviewable(Me.position, direction)
            End Try
        End While
        Me.CompleteReview()
    End Function

    ''' <summary>Matches and loads one unidentified image or records why it is omitted.</summary>
    ''' <param name="currentPath">Path of the current unidentified image.</param>
    ''' <param name="token">Cancellation token for matching and preview loading.</param>
    ''' <returns>True when the image is ready for manual review.</returns>
    Private Async Function PrepareReviewImageAsync(currentPath As String, token As CancellationToken) As Task(Of Boolean)
        Dim result As (Features As ImageFeatures, Ranked As List(Of MatchCandidate)) = Await Task.Run(Function() As (Features As ImageFeatures, Ranked As List(Of MatchCandidate))
                                        Dim features As ImageFeatures = Me.engine.Features(currentPath, token)
                                        Dim ranked As List(Of MatchCandidate) = Me.engine.Match(features, Me.reviewTopK, token)
                                        Return (Features:=features, Ranked:=ranked)
                                    End Function, token).ConfigureAwait(True)
        token.ThrowIfCancellationRequested()
        Me.query = result.Features
        Me.candidates = result.Ranked
        If Me.candidates.Count = 0 Then
            Me.skippedPaths.Add(currentPath)
            Me.unreadablePaths.Add(currentPath)
            Return False
        End If
        ' Do not treat a filename heuristic as a permanent, manually verified acceptance.
        ' Only the highest-ranked visual match can trigger automatic omission.
        Dim omitNamed As Boolean = False
        If Me.skipAlreadyNamed AndAlso RenameService.HasMatchingName(currentPath, Me.candidates(0).Original.FilePath) Then
            Dim reviewAgain As Boolean = Await Task.Run(Function() As Boolean
                                                            Return Me.engine.Renamer.RequiresNameReview(currentPath)
                                                        End Function, token).ConfigureAwait(True)
            omitNamed = Not reviewAgain
        End If
        If omitNamed Then
            Me.alreadyNamedPaths.Add(currentPath)
            Me.skippedPaths.Remove(currentPath)
            Return False
        End If
        Me.candidateIndex = 0
        Dim bounds As Size = Me.picGenerated.ClientSize
        Await Me.LoadPreviewAsync(Me.picGenerated, currentPath, bounds, token).ConfigureAwait(True)
        Me.generatedPreviewBounds = bounds
        Me.lblGenerated.Text = $"Unidentified image — {Path.GetFileName(Me.query.FilePath)}{Environment.NewLine}{Me.query.Width} × {Me.query.Height}"
        Await Me.DisplayCandidateAsync(token).ConfigureAwait(True)
        Return True
    End Function

    Private Async Function DisplayCandidateAsync(token As CancellationToken) As Task
        Me.previewValid = False
        Me.SetPicture(Me.picOriginal, Nothing)
        Dim item As MatchCandidate = Me.candidates(Me.candidateIndex)
        Me.lblOriginal.Text = $"Suggested original — {Path.GetFileName(item.Original.FilePath)}{Environment.NewLine}{item.Original.Width} × {item.Original.Height}"
        Try
            Dim bounds As Size = Me.picOriginal.ClientSize
            Await Me.LoadPreviewAsync(Me.picOriginal, item.Original.FilePath, bounds, token).ConfigureAwait(True)
            Me.originalPreviewBounds = bounds
            Await Me.UpdateMatchCaptionAsync(token).ConfigureAwait(True)
            Me.lblStatus.Text = $"Image {Me.position + 1}/{Me.files.Length} — accepted {Me.acceptedPaths.Count}, skipped {Me.skippedPaths.Count}, already named {Me.alreadyNamedPaths.Count}. Scores are similarities, not probabilities."
            Me.previewValid = True
        Catch ex As OperationCanceledException
            Throw
        Catch ex As Exception
            Me.Log("Candidate preview unavailable: " & ex.Message)
            Me.lblMatch.Text = "Original preview unavailable. Show the next original or skip this unidentified image."
        End Try
    End Function
    Private Async Function UpdateMatchCaptionAsync(token As CancellationToken) As Task
        Dim item As MatchCandidate = Me.candidates(Me.candidateIndex)
        Dim source As String = Me.query.FilePath
        Dim originalPath As String = item.Original.FilePath
        Dim target As String = Await Task.Run(Function() RenameService.NextName(source, originalPath), token).ConfigureAwait(True)
        token.ThrowIfCancellationRequested()
        Dim alreadyNamed As Boolean = RenameService.HasMatchingName(Me.query.FilePath, item.Original.FilePath)
        Me.btnAccept.Text = If(alreadyNamed, "Accept (keep filename)", "Accept (rename unidentified image)")
        Dim filenameCaption As String = If(alreadyNamed, "Keep existing filename: ", "New filename: ") & Path.GetFileName(target)
        Me.lblMatch.Text = $"Suggested original {Me.candidateIndex + 1} of {Me.candidates.Count}  |  Visual similarity: {item.Score:F3}  (overall {item.GlobalScore:F3}; composition {item.SpatialScore:F3}){Environment.NewLine}{filenameCaption}"
    End Function

    Private Async Sub BtnAccept_Click(sender As Object, e As EventArgs) Handles btnAccept.Click
        If Not Me.CanNavigateReview() OrElse Not Me.previewValid OrElse Me.picOriginal.BackgroundImage Is Nothing Then Return
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                          Dim original As ImageFeatures = Me.candidates(Me.candidateIndex).Original
                          Dim source As String = Me.query.FilePath
                          Dim record As RenameRecord = Await Task.Run(Function() Me.engine.Renamer.AcceptRecord(Me.query, original), token).ConfigureAwait(True)
                          Me.previewValid = False
                          Me.acceptedPaths.Add(source)
                          Me.skippedPaths.Remove(source)
                          Me.sessionRenames.Push(New SessionRename(record, Me.activeOriginals, Me.activeGenerated))
                          If String.Equals(record.Status, "completed", StringComparison.Ordinal) Then
                              Dim target As String = record.Target
                              Me.Log($"Renamed: {source} -> {target} | original: {original.FilePath} | rank {Me.candidateIndex + 1} | score {Me.candidates(Me.candidateIndex).Score:F4}")
                          Else
                              Me.Log($"Confirmed (filename unchanged): {source} | original: {original.FilePath}")
                          End If
                          Await Me.AdvanceAsync(token).ConfigureAwait(True)
                      End Function).ConfigureAwait(True)
    End Sub
    Private Async Sub BtnReject_Click(sender As Object, e As EventArgs) Handles btnReject.Click
        If Not Me.CanNavigateReview() Then Return
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                          If Me.candidateIndex + 1 < Me.candidates.Count Then
                              Me.candidateIndex += 1
                              Await Me.DisplayCandidateAsync(token).ConfigureAwait(True)
                          Else
                              Me.skippedPaths.Add(Me.query.FilePath)
                              Await Me.AdvanceAsync(token).ConfigureAwait(True)
                          End If
                      End Function).ConfigureAwait(True)
    End Sub
    Private Async Sub BtnPrevious_Click(sender As Object, e As EventArgs) Handles btnPrevious.Click
        If Not Me.CanNavigateReview() OrElse Me.candidateIndex <= 0 Then Return
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                          Me.candidateIndex -= 1
                          Await Me.DisplayCandidateAsync(token).ConfigureAwait(True)
                      End Function).ConfigureAwait(True)
    End Sub
    Private Async Sub BtnSkip_Click(sender As Object, e As EventArgs) Handles btnSkip.Click
        If Not Me.CanNavigateReview() Then Return
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                          Me.skippedPaths.Add(Me.query.FilePath)
                          Await Me.AdvanceAsync(token).ConfigureAwait(True)
                      End Function).ConfigureAwait(True)
    End Sub
    Private Async Sub BtnPreviousImage_Click(sender As Object, e As EventArgs) Handles btnPreviousImage.Click
        If Not Me.CanNavigateReview() OrElse Me.FindReviewable(Me.position, -1) < 0 Then Return
        Await Me.RunBusy(Function(token As CancellationToken) Me.NavigateAsync(-1, token)).ConfigureAwait(True)
    End Sub

    Private Async Sub BtnUndo_Click(sender As Object, e As EventArgs) Handles btnUndo.Click
        If Me.busy OrElse Me.resetInProgress Then Return
        Me.RefreshUndoAvailability()
        If Not Me.btnUndo.Enabled Then Return
        Dim entry As SessionRename = Me.sessionRenames.Peek()
        Dim record As RenameRecord = entry.Record
        Dim databasePath As String = Path.Combine(Me.dataFolder, DatabaseFileName)
        Await Me.RunBusy(Async Function(token As CancellationToken) As Task
                             Using dialog As New UndoRenameDialog(Me, record)
                                 Await dialog.LoadPreviewsAsync(token).ConfigureAwait(True)
                                 token.ThrowIfCancellationRequested()
                                 If dialog.ShowDialog(Me) <> DialogResult.Yes Then Return
                             End Using
                             token.ThrowIfCancellationRequested()
                             Dim restored As String = Await Task.Run(Function() As String
                                                                         Using store As New FeatureStore(databasePath)
                                                                             Dim renamer As New RenameService(store, entry.Originals, entry.Generated)
                                                                             Return renamer.UndoRecord(record)
                                                                         End Using
                                                                     End Function, token).ConfigureAwait(True)
                             Me.sessionRenames.Pop()
                             Dim confirmationOnly As Boolean = String.Equals(record.Status, "verified", StringComparison.Ordinal)
                             Dim restoredIndex As Integer = -1
                             If Me.engine IsNot Nothing AndAlso String.Equals(Me.activeOriginals, entry.Originals, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(Me.activeGenerated, entry.Generated, StringComparison.OrdinalIgnoreCase) Then
                                 Me.acceptedPaths.Remove(restored)
                                 Me.unreadablePaths.Remove(restored)
                                 Me.alreadyNamedPaths.Remove(restored)
                                 Me.skippedPaths.Remove(restored)
                                 If (Me.chkGeneratedSubfolders.Checked OrElse String.Equals(Path.GetDirectoryName(restored), Me.activeGenerated, StringComparison.OrdinalIgnoreCase)) AndAlso Not Me.files.Contains(restored, StringComparer.OrdinalIgnoreCase) Then
                                     ' Rescanning may have excluded the renamed file; add it back to this review.
                                     Dim wasComplete As Boolean = Me.position >= Me.files.Length
                                     Dim queue As New List(Of String)(Me.files) From {restored}
                                     Me.files = queue.ToArray()
                                     If wasComplete Then Me.position = Me.files.Length
                                 End If
                                 restoredIndex = Array.FindIndex(Of String)(Me.files, Function(filePath As String) String.Equals(filePath, restored, StringComparison.OrdinalIgnoreCase))
                             End If
                             If confirmationOnly Then
                                 Me.Log("Confirmation undone (filename unchanged): " & restored)
                                 If restoredIndex >= 0 Then
                                     Me.position = restoredIndex - 1
                                     Await Me.AdvanceAsync(token).ConfigureAwait(True)
                                     Return
                                 End If
                                 Me.lblStatus.Text = "Match confirmation undone. Click Scan images to review it again."
                             Else
                                 Me.Log("Restored: " & record.Target & " -> " & restored)
                                 Me.lblStatus.Text = "Filename restored. Click Scan images to include it in a new review."
                             End If
                             If Me.query IsNot Nothing AndAlso Me.candidates.Count > 0 Then
                                 ' Undo can free a numbered target; update the proposed filename without reloading images.
                                 Await Me.UpdateMatchCaptionAsync(token).ConfigureAwait(True)
                             End If
                         End Function).ConfigureAwait(True)
    End Sub
    Private Sub BtnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        If Me.resetInProgress Then Return
        If Me.busy Then
            Me.stopRequested = True
            Me.cancellation?.Cancel()
            Me.lblStatus.Text = "Stopping scan — waiting for the current operation to finish…"
        Else
            Me.EndReview("Review stopped. Click Scan images to resume reviewing unaccepted images.")
            Me.Log("Scan stopped. Cached image features and accepted matches have been retained.")
        End If
        Me.UpdateControls()
    End Sub

    Private Sub CompleteReview()
        ' Capture the summary before EndReview clears the queue and counters.
        Dim total As Integer = Me.files.Length
        Dim accepted As Integer = Me.acceptedPaths.Count
        Dim skipped As Integer = Me.skippedPaths.Count
        Dim status As String = If(total = 0,
            "No pending unidentified images were found in the selected folder scope.",
            $"Review complete. Accepted: {accepted}; skipped: {skipped}.")
        If Me.alreadyNamedPaths.Count > 0 Then status &= $" Already named (unchanged): {Me.alreadyNamedPaths.Count}."
        Me.EndReview(status)
        Me.lblMatch.Text = "No images remain in this review. Select folders or click Scan images to start a new review."
        Me.bar.Maximum = Math.Max(1, total)
        Me.bar.Value = Me.bar.Maximum
        Me.Log(status)
        ' RunBusy updates the controls after the current async operation has returned.
    End Sub

    Private Sub EndReview(status As String)
        Me.ClearReview()
        Me.files = Array.Empty(Of String)()
        Me.position = -1
        Me.acceptedPaths.Clear()
        Me.skippedPaths.Clear()
        Me.alreadyNamedPaths.Clear()
        Me.unreadablePaths.Clear()
        Me.activeOriginals = Nothing
        Me.activeGenerated = Nothing
        Me.previewTimer.Stop()
        Me.refreshRequested = False
        Me.reviewTopK = 0
        Me.bar.Value = 0
        Me.bar.Maximum = 1
        Me.lblMatch.Text = "Scan your image folders to review suggested matches."
        Me.lblStatus.Text = status
        Dim previous As ReviewSession = Me.engine
        Me.engine = Nothing
        If previous IsNot Nothing Then previous.Dispose()
    End Sub

    Private Async Sub BtnReset_Click(sender As Object, e As EventArgs) Handles btnReset.Click
        If Me.resetInProgress Then Return
        Dim message As String = "This stops the scan, clears the previews and resets all cached image features and accepted match history for every collection in the database. The acceptance undo stack for this application session will also be cleared." & Environment.NewLine & Environment.NewLine &
            "A SQLite backup will be saved first. Existing image filenames will NOT be restored or changed. Previously accepted images may appear again on the next scan. An operation already writing a filename will be allowed to finish safely." & Environment.NewLine & Environment.NewLine &
            "Reset the database and return to the ready state?"
        If Not DarkDialog.Confirm(Me, "Reset matching database", message, "Reset database") Then Return
        Me.resetInProgress = True
        Me.UpdateControls()
        Me.lblStatus.Text = "Stopping processing before database reset…"
        Try
            If Me.busy Then
                Me.cancellation?.Cancel()
                Await Me.workFinished.Task.ConfigureAwait(True)
            End If
            Me.EndReview("Backing up and resetting the database…")
            Me.txtLog.ClearLog()
            Dim databasePath As String = Path.Combine(Me.dataFolder, DatabaseFileName)
            Dim backup As String = Await Task.Run(Function() DatabaseResetService.Reset(databasePath)).ConfigureAwait(True)
            Me.sessionRenames.Clear()
            Me.resetInProgress = False
            If backup Is Nothing Then
                Me.Log("Database reset: no existing database was found.")
            Else
                Me.Log("Database reset. Previous database backed up to: " & backup)
            End If
            Me.lblStatus.Text = "Database reset. Ready to scan."
        Catch ex As Exception
            Me.resetInProgress = False
            Me.Log("Database reset failed: " & ex.ToString())
            Me.lblStatus.Text = "Reset failed. See activity log."
            DarkDialog.ShowError(Me, ex.Message)
        Finally
            Me.resetInProgress = False
            Me.stopRequested = False
            Me.UpdateControls()
        End Try
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If Me.resetInProgress Then
            e.Cancel = True
            Me.lblStatus.Text = "Database reset in progress. Close after it completes."
        ElseIf Me.busy Then
            Me.stopRequested = True
            Me.cancellation?.Cancel()
            e.Cancel = True
            Me.lblStatus.Text = "Stopping scan. Close again after the current operation finishes."
        ElseIf Me.engine IsNot Nothing Then
            Me.engine.Dispose()
            Me.engine = Nothing
        End If
        MyBase.OnFormClosing(e)
    End Sub
End Class
