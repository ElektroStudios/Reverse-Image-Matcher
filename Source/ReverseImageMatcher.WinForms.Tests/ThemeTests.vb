Option Strict On
Option Explicit On
Option Infer Off

Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Drawing.Imaging
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Forms
Imports ReverseImageMatcher.Core.Files
Imports ReverseImageMatcher.Core.Storage
Imports ReverseImageMatcher.WinForms
Imports ReverseImageMatcher.WinForms.Theming
Imports Xunit

''' <summary>Regression tests for the dark palette and the custom Windows Forms controls.</summary>
Public NotInheritable Class ThemeTests

    ''' <summary>Initializes the regression test fixture.</summary>
    Public Sub New()
    End Sub

    ''' <summary>Checks descending RGB arithmetic and the reverse direction, including channel boundaries.</summary>
    <Fact>
    Public Sub BlendSupportsBothChannelDirections()
        Dim startColor As Color = Color.FromArgb(240, 0, 200)
        Dim endColor As Color = Color.FromArgb(0, 240, 40)
        Dim expected As Integer = Color.FromArgb(180, 60, 160).ToArgb()
        Assert.Equal(expected, DarkTheme.Blend(startColor, endColor, 0.25).ToArgb())
        Assert.Equal(expected, DarkTheme.Blend(endColor, startColor, 0.75).ToArgb())
        Assert.Equal(startColor.ToArgb(), DarkTheme.Blend(startColor, endColor, 0.0).ToArgb())
        Assert.Equal(endColor.ToArgb(), DarkTheme.Blend(startColor, endColor, 1.0).ToArgb())
        Assert.Equal(Color.FromArgb(128, 128, 128).ToArgb(), DarkTheme.Blend(Color.White, Color.Black, 0.5).ToArgb())
        Assert.Equal(Color.FromArgb(128, 128, 128).ToArgb(), DarkTheme.Blend(Color.Black, Color.White, 0.5).ToArgb())
    End Sub

    ''' <summary>Checks bounds and rejects non-finite interpolation factors.</summary>
    <Fact>
    Public Sub BlendClampsFiniteFactors()
        Assert.Equal(Color.Black.ToArgb(), DarkTheme.Blend(Color.Black, Color.White, -1.0).ToArgb())
        Assert.Equal(Color.White.ToArgb(), DarkTheme.Blend(Color.Black, Color.White, 2.0).ToArgb())
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() DarkTheme.Blend(Color.Black, Color.White, Double.NaN))
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() DarkTheme.Blend(Color.Black, Color.White, Double.PositiveInfinity))
    End Sub

    ''' <summary>Exercises the actual button painting code with every palette accent and interaction state.</summary>
    <Fact>
    Public Sub ButtonPaintHandlesNormalHoverPressedAndDisabledStates()
        RunSta(Sub()
                   Dim accents As Color() = {Color.Empty, DarkTheme.Blue, DarkTheme.Green, DarkTheme.Red, DarkTheme.Amber}
                   For Each accent As Color In accents
                       Using button As New PaintProbeButton With {.AutoSize = False, .Size = New Size(260, 40), .Text = "Test", .AccentColor = accent}
                           For Each glyph As ButtonGlyph In [Enum].GetValues(Of ButtonGlyph)()
                               button.Glyph = glyph
                               button.Enabled = True
                               button.PaintState()
                               button.Hover()
                               button.PaintState()
                               button.Press()
                               button.PaintState()
                               button.Release()
                               button.Enabled = False
                               button.PaintState()
                           Next
                       End Using
                   Next
               End Sub)
    End Sub

    ''' <summary>Checks repeated valid glyph assignments and rejects undefined enum values.</summary>
    <Fact>
    Public Sub ButtonGlyphValidatesValues()
        RunSta(Sub()
                   Using button As New DarkButton()
                       button.Glyph = ButtonGlyph.Accept
                       button.Glyph = ButtonGlyph.Accept
                       Assert.Equal(ButtonGlyph.Accept, button.Glyph)
                       Assert.Throws(Of ArgumentOutOfRangeException)(Sub() button.Glyph = CType(-1, ButtonGlyph))
                       Assert.Equal(ButtonGlyph.Accept, button.Glyph)
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks that real button captions fit beside their icons at the preferred size and with additional space.</summary>
    <Fact>
    Public Sub ButtonCaptionsFitWithoutEllipsis()
        RunSta(Sub()
                   Using button As New PaintProbeButton With {.AutoSize = False, .Glyph = ButtonGlyph.Accept}
                       Using captionFont As New Font("Segoe UI", 10.75F, FontStyle.Regular, GraphicsUnit.Point)
                           button.Font = captionFont
                           For Each caption As String In New String() {"Accept (rename unidentified image)", "Reject (next original)", "Previous original", "Skip unidentified image", "Previous unidentified image", "Undo last acceptance", "Scan images", "Stop scan", "Open log folder", "Reset database…", "Hide setup", "Show setup", "Hide log", "Show log", "Browse…"}
                               button.Text = caption
                               Dim expected As Size = TextRenderer.MeasureText(caption, captionFont, New Size(4096, 4096), TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix)
                               Dim preferred As Size = button.GetPreferredSize(Size.Empty)
                               For Each extra As Integer In New Integer() {0, 100}
                                   button.Size = New Size(preferred.Width + extra, preferred.Height)
                                   Dim glyphBounds As Rectangle
                                   Dim textBounds As Rectangle = button.GetCaptionBounds(glyphBounds)
                                   Assert.True(textBounds.Width >= expected.Width, $"Caption clipped: {caption}")
                                   Assert.True(textBounds.Height >= expected.Height, $"Caption height insufficient: {caption}")
                                   Assert.True(glyphBounds.Right < textBounds.Left, $"Icon overlaps caption: {caption}")
                                   Assert.True(button.ClientRectangle.Contains(textBounds))
                                   Assert.True(button.ClientRectangle.Contains(glyphBounds))
                                   button.Enabled = True
                                   button.PaintState()
                                   button.Enabled = False
                                   button.PaintState()
                               Next
                           Next
                       End Using
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks the numeric and progress controls at their limits.</summary>
    <Fact>
    Public Sub NumericControlsClampValues()
        RunSta(Sub()
                   Using number As New DarkNumberBox With {.Minimum = 1, .Maximum = 100, .Value = 50}
                       Assert.Equal(50, number.Value)
                       number.Value = -1
                       Assert.Equal(1, number.Value)
                       number.Value = Integer.MaxValue
                       Assert.Equal(100, number.Value)
                       number.IsReadOnly = True
                       Assert.True(number.IsReadOnly)
                   End Using
                   Using progress As New DarkProgressBar With {.Maximum = 100, .Value = 150}
                       Assert.Equal(100, progress.Value)
                       progress.Maximum = 10
                       Assert.Equal(10, progress.Value)
                       progress.Value = -1
                       Assert.Equal(0, progress.Value)
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks that custom properties explicitly configure designer serialization.</summary>
    <Fact>
    Public Sub DesignerPropertiesDeclareSerialization()
        AssertSerialization(GetType(DarkButton), "AccentColor")
        AssertSerialization(GetType(DarkButton), "Glyph")
        AssertSerialization(GetType(DarkNumberBox), "Minimum")
        AssertSerialization(GetType(DarkNumberBox), "Maximum")
        AssertSerialization(GetType(DarkNumberBox), "Value")
        AssertSerialization(GetType(DarkNumberBox), "IsReadOnly")
        AssertSerialization(GetType(DarkProgressBar), "Maximum")
        AssertSerialization(GetType(DarkProgressBar), "Value")
    End Sub

    ''' <summary>Checks compact path rows, visible toolbars and the expandable preview area on the real form.</summary>
    <Fact>
    Public Sub MainWindowKeepsPreviewsLargeAndControlsUnclipped()
        RunSta(Sub()
                   Using form As New Global.ReverseImageMatcher.WinForms.MainForm()
                       form.WindowState = FormWindowState.Normal
                       form.Show()
                       form.ClientSize = New Size(DarkTheme.Scale(form, 1440), DarkTheme.Scale(form, 900))
                       Application.DoEvents()
                       AssertCompactLayout(form)
                       Assert.Equal(1, form.numTopK.Minimum)
                       Assert.Equal(999, form.numTopK.Maximum)
                       Assert.Equal(ContentAlignment.MiddleLeft, form.lblMatch.TextAlign)
                       Assert.InRange(form.Font.SizeInPoints, 10.74F, 10.76F)
                       Assert.Equal(form.Font, form.btnAccept.Font)
                       Assert.Equal(form.Font, form.txtOriginals.Font)
                       Assert.True(form.txtOriginals.Parent.TabIndex < form.btnOriginals.TabIndex)
                       Assert.True(form.btnOriginals.TabIndex < form.chkOriginalSubfolders.TabIndex)
                       Assert.True(form.chkOriginalSubfolders.TabIndex < form.txtGenerated.Parent.TabIndex)
                       Assert.True(form.btnGenerated.TabIndex < form.chkGeneratedSubfolders.TabIndex)
                       Assert.True(form.chkGeneratedSubfolders.TabIndex < form.txtModel.Parent.TabIndex)
                       Assert.True(form.chkOriginalSubfolders.Checked)
                       Assert.True(form.chkGeneratedSubfolders.Checked)
                       Assert.True(form.chkSkipAlreadyNamed.Checked)
                       Assert.NotNull(form.Icon)
                       Assert.True(form.btnAccept.TabIndex < form.btnReject.TabIndex)
                       Assert.True(form.btnReject.TabIndex < form.btnPrevious.TabIndex)
                       Assert.True(form.btnPrevious.TabIndex < form.btnSkip.TabIndex)
                       Assert.True(form.btnSkip.TabIndex < form.btnPreviousImage.TabIndex)
                       Assert.True(form.btnPreviousImage.TabIndex < form.btnUndo.TabIndex)
                       Assert.False(form.btnUndo.Enabled)
                       Assert.False(form.btnPreviousImage.Enabled)
                       Assert.Contains("Reverse Image Matcher v", form.Text)
                       Assert.Contains(If(Environment.Is64BitProcess, "(64-bit)", "(32-bit)"), form.Text)
                       Assert.Equal(ButtonGlyph.Folder, form.btnOriginals.Glyph)
                       Assert.Equal(form.btnOriginals.Glyph, form.btnGenerated.Glyph)
                       Assert.Equal(form.btnOriginals.Glyph, form.btnModel.Glyph)
                       Assert.True(form.picOriginal.Height >= CInt(form.ClientSize.Height * 0.3), "Preview must receive the remaining vertical space with the larger initial log.")
                       Dim initialHeight As Integer = form.picOriginal.Height
                       Dim initialLogHeight As Integer = form.txtLog.Height
                       Assert.True(initialLogHeight >= DarkTheme.Scale(form, 100), "Initial log must show several lines.")
                       Assert.Equal(form.lblOriginal.Bounds.Left, form.optionsPanel.GetControlFromPosition(0, 0).Bounds.Left)
                       Assert.Equal(form.lblOriginal.Bounds.Right, form.optionsPanel.GetControlFromPosition(0, 0).Bounds.Right)
                       Assert.Equal(form.lblGenerated.Bounds.Left, form.optionsPanel.GetControlFromPosition(1, 0).Bounds.Left)
                       Assert.Equal(form.lblGenerated.Bounds.Right, form.optionsPanel.GetControlFromPosition(1, 0).Bounds.Right)
                       Assert.True(form.logSplitter.Visible)
                       form.btnToggleSetup.PerformClick()
                       Application.DoEvents()
                       Assert.False(form.txtOriginals.Visible)
                       Assert.False(form.chkGpu.Visible)
                       Assert.True(form.picOriginal.Height >= initialHeight + DarkTheme.Scale(form, 150))
                       Dim expandedHeight As Integer = form.picOriginal.Height
                       form.btnToggleLog.PerformClick()
                       Application.DoEvents()
                       Assert.False(form.txtLog.Visible)
                       Assert.False(form.logSplitter.Visible)
                       Assert.True(form.picOriginal.Height >= expandedHeight + DarkTheme.Scale(form, 70))
                       form.btnToggleSetup.PerformClick()
                       form.btnToggleLog.PerformClick()
                       Application.DoEvents()
                       Assert.True(form.txtOriginals.Visible)
                       Assert.True(form.txtLog.Visible)
                       Assert.True(form.logSplitter.Visible)
                       Assert.InRange(form.picOriginal.Height, initialHeight - 2, initialHeight + 2)
                       form.ResizeActivityLog(DarkTheme.Scale(form, 220))
                       Application.DoEvents()
                       Dim resizedLogHeight As Integer = form.txtLog.Height
                       Assert.True(resizedLogHeight > initialLogHeight)
                       Assert.True(form.picOriginal.Height < initialHeight)
                       form.btnToggleLog.PerformClick()
                       Application.DoEvents()
                       form.btnToggleLog.PerformClick()
                       Application.DoEvents()
                       Assert.InRange(form.txtLog.Height, resizedLogHeight - 2, resizedLogHeight + 2)
                       form.ResizeActivityLog(DarkTheme.Scale(form, 10000))
                       Application.DoEvents()
                       Assert.True(form.picOriginal.Height >= DarkTheme.Scale(form, 130))
                       form.ResizeActivityLog(DarkTheme.Scale(form, 144))
                       form.Size = form.MinimumSize
                       Application.DoEvents()
                       AssertCompactLayout(form)
                       Assert.True(form.picOriginal.Height > 0)
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks repeated live layout changes without pumping the application message queue.</summary>
    <Fact>
    Public Sub LiveLogResizeKeepsReviewControlsInTheirRows()
        RunSta(Sub()
                   Using form As New Global.ReverseImageMatcher.WinForms.MainForm()
                       form.WindowState = FormWindowState.Normal
                       form.ClientSize = New Size(1440, 900)
                       form.Show()
                       Application.DoEvents()
                       Dim reviewLayout As DarkReviewLayout = Assert.IsType(Of DarkReviewLayout)(form.logSplitter.Parent)
                       Dim previousHeight As Integer = form.txtLog.Height
                       For Each height As Integer In New Integer() {180, 220, 260, 180, 144}
                           form.ResizeActivityLog(DarkTheme.Scale(form, height))
                           Assert.True(form.picOriginal.Height > 0)
                           Assert.True(form.picGenerated.Height > 0)
                           Assert.True(form.btnUndo.Parent.Bottom <= form.logSplitter.Top)
                           Assert.True(form.logSplitter.Bottom <= form.txtLog.Parent.Top)
                           Assert.True(form.txtLog.Height > 0)
                       Next
                       Assert.InRange(form.txtLog.Height, previousHeight - 2, previousHeight + 2)
                       reviewLayout.RepaintChildren()
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks that loaded previews lose their tooltip and retain the actual source file path.</summary>
    <Fact>
    Public Sub PreviewHelpAndFullSizeFileFollowDisplayedBitmap()
        RunSta(Sub()
                   Using form As New Global.ReverseImageMatcher.WinForms.MainForm()
                       form.Show()
                       Application.DoEvents()
                       For Each picture As DarkPictureBox In New DarkPictureBox() {form.picOriginal, form.picGenerated}
                           Dim emptyHelp As String = form.helpTips.GetToolTip(picture)
                           Assert.False(String.IsNullOrWhiteSpace(emptyHelp))
                           Dim filePath As String = Path.Combine(Path.GetTempPath(), "full-size-image.png")
                           form.SetPicture(picture, New Bitmap(20, 10), filePath)
                           Assert.Equal(String.Empty, form.helpTips.GetToolTip(picture))
                           Assert.Equal(filePath, TryCast(picture.Tag, String))
                           Assert.Equal(Cursors.Hand, picture.Cursor)
                           Dim replacement As String = Path.Combine(Path.GetTempPath(), "next-full-size-image.jpg")
                           form.SetPicture(picture, New Bitmap(30, 15), replacement)
                           Assert.Equal(replacement, TryCast(picture.Tag, String))
                           Assert.Equal(String.Empty, form.helpTips.GetToolTip(picture))
                           form.SetPicture(picture, Nothing)
                           Assert.Equal(emptyHelp, form.helpTips.GetToolTip(picture))
                           Assert.Null(picture.Tag)
                           Assert.Equal(Cursors.Default, picture.Cursor)
                       Next
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks numeric step buttons, their bounds and their single-tab-stop editor.</summary>
    <Fact>
    Public Sub NumericStepButtonsUseOneKeyboardTabStop()
        RunSta(Sub()
                   Using host As New Form()
                       Dim number As New DarkNumberBox With {.Minimum = 1, .Maximum = 100, .Value = 50}
                       host.Controls.Add(number)
                       host.Show()
                       Application.DoEvents()
                       Dim row As Control = number.Controls(0)
                       Dim minus As DarkRepeatButton = DirectCast(row.Controls(1), DarkRepeatButton)
                       Dim plus As DarkRepeatButton = DirectCast(row.Controls(2), DarkRepeatButton)
                       Dim editor As Control = row.Controls(0).Controls(0)
                       Assert.False(number.TabStop)
                       Assert.True(editor.TabStop)
                       Assert.False(minus.TabStop)
                       Assert.False(plus.TabStop)
                       plus.PerformClick()
                       Assert.Equal(51, number.Value)
                       minus.PerformClick()
                       Assert.Equal(50, number.Value)
                       number.Value = 100
                       plus.PerformClick()
                       Assert.Equal(100, number.Value)
                       number.Value = 1
                       minus.PerformClick()
                       Assert.Equal(1, number.Value)
                       number.IsReadOnly = True
                       Assert.False(editor.TabStop)
                       Assert.False(minus.Enabled)
                       Assert.False(plus.Enabled)
                   End Using
               End Sub)
    End Sub

    ''' <summary>Checks that preview bitmaps fit the viewport and no file handle remains open.</summary>
    <Fact>
    Public Sub PreviewBitmapFitsWithoutUpscalingOrLockingFile()
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim pathName As String = Path.Combine(root, "preview.png")
            Using source As New Bitmap(320, 180)
                Using canvas As Graphics = Graphics.FromImage(source)
                    canvas.Clear(Color.CornflowerBlue)
                End Using
                source.Save(pathName, ImageFormat.Png)
            End Using
            Assert.Equal(New Size(800, 450), PreviewRenderer.Fit(New Size(1920, 1080), New Size(800, 900)))
            Assert.Equal(New Size(450, 800), PreviewRenderer.Fit(New Size(1080, 1920), New Size(900, 800)))
            Assert.Equal(New Size(320, 180), PreviewRenderer.Fit(New Size(320, 180), New Size(900, 900)))
            Using preview As Bitmap = PreviewRenderer.Load(pathName, New Size(160, 160), CancellationToken.None)
                Assert.Equal(New Size(160, 90), preview.Size)
                Dim pixel As Color = preview.GetPixel(80, 45)
                Assert.Equal(255, CInt(pixel.A))
                Assert.Equal(Color.CornflowerBlue.ToArgb(), pixel.ToArgb())
                File.Delete(pathName)
                Assert.False(File.Exists(pathName))
            End Using
        Finally
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks the recorded image pair, safe default action and missing reference handling in Undo.</summary>
    <Fact>
    Public Sub UndoDialogShowsRecordedImagePair()
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim record As New RenameRecord With {
                .Original = Path.Combine(root, "original.png"),
                .Target = Path.Combine(root, "original-1.png"),
                .Source = Path.Combine(root, "previous-name.png")
            }
            Using bitmap As New Bitmap(60, 40)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.CornflowerBlue)
                End Using
                bitmap.Save(record.Original, ImageFormat.Png)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.OrangeRed)
                End Using
                bitmap.Save(record.Target, ImageFormat.Png)
            End Using
            RunSta(Sub()
                       Using owner As New Form()
                           owner.Show()
                           Using dialog As New UndoRenameDialog(owner, record)
                               Dim work As System.Threading.Tasks.Task = dialog.LoadPreviewsAsync(CancellationToken.None)
                               While Not work.IsCompleted
                                   Application.DoEvents()
                                   Thread.Sleep(10)
                               End While
                               work.GetAwaiter().GetResult()
                               Assert.Equal(Color.CornflowerBlue.ToArgb(), DirectCast(dialog.OriginalPreview.BackgroundImage, Bitmap).GetPixel(0, 0).ToArgb())
                               Assert.Equal(Color.OrangeRed.ToArgb(), DirectCast(dialog.GeneratedPreview.BackgroundImage, Bitmap).GetPixel(0, 0).ToArgb())
                               Assert.Same(dialog.CancelButton, dialog.AcceptButton)
                               Assert.False(dialog.ShowIcon)
                               Assert.Equal(FormBorderStyle.FixedDialog, dialog.FormBorderStyle)
                               Assert.True(File.Exists(record.Target))
                               Assert.False(File.Exists(record.Source))
                               File.Delete(record.Original)
                           End Using
                           Using dialog As New UndoRenameDialog(owner, record)
                               Dim work As System.Threading.Tasks.Task = dialog.LoadPreviewsAsync(CancellationToken.None)
                               While Not work.IsCompleted
                                   Application.DoEvents()
                                   Thread.Sleep(10)
                               End While
                               work.GetAwaiter().GetResult()
                               Assert.Null(dialog.OriginalPreview.BackgroundImage)
                               Assert.NotNull(dialog.GeneratedPreview.BackgroundImage)
                               Assert.True(File.Exists(record.Target))
                           End Using
                       End Using
                   End Sub)
        Finally
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks both directions, including skipping accepted, missing and unreadable files.</summary>
    <Fact>
    Public Sub PreviousImageNavigationSkipsUnavailableEntries()
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim files As String() = Enumerable.Range(0, 5).Select(Function(i As Integer) Path.Combine(root, i.ToString() & ".png")).ToArray()
            For Each item As String In files
                File.WriteAllText(item, "test")
            Next
            Dim accepted As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {files(1)}
            Dim unreadable As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {files(3)}
            File.Delete(files(2))
            Assert.Equal(0, ReviewNavigation.FindReviewable(files, -1, 1, accepted, unreadable))
            Assert.Equal(4, ReviewNavigation.FindReviewable(files, 0, 1, accepted, unreadable))
            Assert.Equal(0, ReviewNavigation.FindReviewable(files, 4, -1, accepted, unreadable))
            Assert.Equal(4, ReviewNavigation.FindReviewable(files, files.Length, -1, accepted, unreadable))
            Assert.Equal(-1, ReviewNavigation.FindReviewable(files, 0, -1, accepted, unreadable))
            accepted.Remove(files(1))
            Assert.Equal(1, ReviewNavigation.FindReviewable(files, 4, -1, accepted, unreadable))
            Dim alreadyNamed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {files(1)}
            Assert.Equal(0, ReviewNavigation.FindReviewable(files, 4, -1, accepted, unreadable, alreadyNamed))
            Assert.Equal(4, ReviewNavigation.FindReviewable(files, 0, 1, accepted, unreadable, alreadyNamed))
        Finally
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks migration of the complete legacy folder and prevents overwriting a second journal.</summary>
    <Theory>
    <InlineData("WallpaperMatcher")>
    <InlineData("AI Image Source Matcher")>
    <InlineData("AI Wallpaper Source Matcher")>
    Public Sub LocalDataMigrationPreservesJournalAndRejectsConflicts(legacyName As String)
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim oldFolder As String = Directory.CreateDirectory(Path.Combine(root, legacyName)).FullName
            Dim newFolder As String = Path.Combine(root, "Reverse Image Matcher")
            File.WriteAllText(Path.Combine(oldFolder, "index.sqlite3"), "database bytes")
            File.WriteAllText(Path.Combine(oldFolder, "index.sqlite3-wal"), "wal bytes")
            Directory.CreateDirectory(Path.Combine(oldFolder, "backups"))
            File.WriteAllText(Path.Combine(oldFolder, "backups", "sample.sqlite3"), "backup")
            ApplicationDataPaths.MigrateLegacyFolder(root)
            Assert.False(Directory.Exists(oldFolder))
            Assert.Equal("database bytes", File.ReadAllText(Path.Combine(newFolder, "index.sqlite3")))
            Assert.Equal("wal bytes", File.ReadAllText(Path.Combine(newFolder, "index.sqlite3-wal")))
            Assert.Equal("backup", File.ReadAllText(Path.Combine(newFolder, "backups", "sample.sqlite3")))
            ApplicationDataPaths.MigrateLegacyFolder(root)
            Directory.CreateDirectory(oldFolder)
            File.WriteAllText(Path.Combine(oldFolder, "index.sqlite3"), "different database")
            Assert.Throws(Of IOException)(Sub() ApplicationDataPaths.MigrateLegacyFolder(root))
            Assert.Equal("database bytes", File.ReadAllText(Path.Combine(newFolder, "index.sqlite3")))
            Assert.Equal("different database", File.ReadAllText(Path.Combine(oldFolder, "index.sqlite3")))
        Finally
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Verifies that a scan with no in-scope unidentified files returns to the idle state without loading ONNX.</summary>
    <Theory>
    <InlineData(False)>
    <InlineData(True)>
    Public Sub EmptyScanUnlocksConfigurationAndStopsReview(alreadyAccepted As Boolean)
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
            Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
            Dim nested As String = Directory.CreateDirectory(Path.Combine(generated, "nested")).FullName
            Dim dataFolder As String = Path.Combine(root, "data")
            Dim target As String = Path.Combine(nested, "source-1.png")
            File.WriteAllText(target, "not decoded when excluded or already accepted")
            If alreadyAccepted Then
                Using store As New FeatureStore(Path.Combine(dataFolder, "index.sqlite3"))
                    Dim id As Long = store.BeginRename(Path.Combine(nested, "old.png"), target, Path.Combine(originals, "source.png"), RenameService.Hash(target))
                    store.SetStatus(id, "completed")
                End Using
            End If
            RunSta(Sub()
                       Using form As New Global.ReverseImageMatcher.WinForms.MainForm(dataFolder)
                           form.Show()
                           form.txtOriginals.Text = originals
                           form.txtGenerated.Text = generated
                           form.txtModel.Text = Path.Combine(root, "not-installed.onnx")
                           form.chkOriginalSubfolders.Checked = True
                           form.chkGeneratedSubfolders.Checked = alreadyAccepted
                           form.btnStart.PerformClick()
                           Dim deadline As Date = Date.UtcNow.AddSeconds(10)
                           While form.IsProcessing AndAlso Date.UtcNow < deadline
                               Application.DoEvents()
                               Thread.Sleep(10)
                           End While
                           Assert.True(form.btnStart.Enabled)
                           Assert.False(form.btnCancel.Enabled)
                           Assert.True(form.btnOriginals.Enabled)
                           Assert.True(form.btnGenerated.Enabled)
                           Assert.True(form.btnModel.Enabled)
                           Assert.True(form.chkOriginalSubfolders.Enabled)
                           Assert.True(form.chkGeneratedSubfolders.Enabled)
                           Assert.False(form.txtGenerated.[ReadOnly])
                           Assert.False(form.btnAccept.Enabled)
                           Assert.False(form.btnPreviousImage.Enabled)
                           Assert.Contains("No pending unidentified images", form.lblStatus.Text)
                           Assert.Null(form.picOriginal.BackgroundImage)
                           Assert.Null(form.picGenerated.BackgroundImage)
                           Assert.False(form.btnUndo.Enabled)
                           form.Close()
                       End Using
                   End Sub)
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Exercises the last acceptance, completion and a subsequent scan with the real model when configured.</summary>
    <Fact>
    Public Sub OptionalLastAcceptanceEndsReviewAndPreservesUndo()
        Dim model As String = Environment.GetEnvironmentVariable("REVERSE_IMAGE_MATCHER_TEST_MODEL")
        If String.IsNullOrWhiteSpace(model) Then Return
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
            Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
            Dim nestedOriginal As String = Directory.CreateDirectory(Path.Combine(originals, "nested")).FullName
            Dim nestedGenerated As String = Directory.CreateDirectory(Path.Combine(generated, "nested")).FullName
            Dim source As String = Path.Combine(originals, "source.png")
            Dim query As String = Path.Combine(nestedGenerated, "ai.png")
            Using bitmap As New Bitmap(320, 180)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.Navy)
                    canvas.FillEllipse(Brushes.Coral, 50, 20, 120, 120)
                End Using
                bitmap.Save(source, ImageFormat.Png)
                bitmap.Save(Path.Combine(nestedOriginal, "excluded.png"), ImageFormat.Png)
                bitmap.Save(query, ImageFormat.Png)
            End Using
            RunSta(Sub()
                       Using form As New Global.ReverseImageMatcher.WinForms.MainForm(Path.Combine(root, "data"))
                           form.Show()
                           form.txtOriginals.Text = originals
                           form.txtGenerated.Text = generated
                           form.txtModel.Text = model
                           form.chkGpu.Checked = False
                           form.chkOriginalSubfolders.Checked = False
                           form.chkGeneratedSubfolders.Checked = True
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.True(form.btnAccept.Enabled)
                           Assert.True(form.btnCancel.Enabled)
                           Assert.False(form.chkOriginalSubfolders.Enabled)
                           Assert.False(form.chkGeneratedSubfolders.Enabled)
                           Assert.Contains("Suggested original 1 of 1", form.lblMatch.Text)
                           form.btnAccept.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("Review complete. Accepted: 1; skipped: 0.", form.lblStatus.Text)
                           Assert.False(form.btnCancel.Enabled)
                           Assert.True(form.btnOriginals.Enabled)
                           Assert.True(form.chkGeneratedSubfolders.Enabled)
                           Assert.True(form.btnUndo.Enabled)
                           Assert.False(form.btnAccept.Enabled)
                           Assert.False(File.Exists(query))
                           Assert.True(File.Exists(Path.Combine(nestedGenerated, "source-1.png")))
                           Assert.True(File.Exists(source))
                           ' No model is necessary when all files are already accepted.
                           form.txtModel.Text = Path.Combine(root, "not-installed.onnx")
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("No pending unidentified images", form.lblStatus.Text)
                           Assert.False(form.btnCancel.Enabled)
                           Assert.True(form.btnUndo.Enabled)
                           form.Close()
                       End Using
                   End Sub, 180)
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks that a numbered filename with the top visual match is omitted even with no previous journal entry.</summary>
    <Fact>
    Public Sub OptionalAlreadyNamedImageCompletesWithoutRenaming()
        Dim model As String = Environment.GetEnvironmentVariable("REVERSE_IMAGE_MATCHER_TEST_MODEL")
        If String.IsNullOrWhiteSpace(model) Then Return
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
            Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
            Dim dataFolder As String = Path.Combine(root, "data")
            Dim original As String = Path.Combine(originals, "source.png")
            Dim numbered As String = Path.Combine(generated, "SOURCE-1.png")
            Using bitmap As New Bitmap(320, 180)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.Navy)
                    canvas.FillEllipse(Brushes.Coral, 50, 20, 120, 120)
                End Using
                bitmap.Save(original, ImageFormat.Png)
                bitmap.Save(numbered, ImageFormat.Png)
            End Using
            Dim hashBefore As String = RenameService.Hash(numbered)
            RunSta(Sub()
                       Using form As New Global.ReverseImageMatcher.WinForms.MainForm(dataFolder)
                           form.Show()
                           form.txtOriginals.Text = originals
                           form.txtGenerated.Text = generated
                           form.txtModel.Text = model
                           form.chkGpu.Checked = False
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("Already named (unchanged): 1", form.lblStatus.Text)
                           Assert.False(form.btnAccept.Enabled)
                           Assert.False(form.btnCancel.Enabled)
                           Assert.False(form.btnUndo.Enabled)
                           Assert.True(form.btnOriginals.Enabled)
                           Assert.Equal(hashBefore, RenameService.Hash(numbered))
                           Assert.Single(Directory.GetFiles(generated))
                           form.Close()
                       End Using
                   End Sub, 180)
            Using store As New FeatureStore(Path.Combine(dataFolder, "index.sqlite3"))
                Assert.Empty(store.ReadRenames("completed"))
                Assert.Empty(store.ReadRenames("verified"))
            End Using
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks candidate resets in both directions and keeps review focus across asynchronous rejection.</summary>
    <Fact>
    Public Sub OptionalNavigationResetsRankAndPreservesReviewFocus()
        Dim model As String = Environment.GetEnvironmentVariable("REVERSE_IMAGE_MATCHER_TEST_MODEL")
        If String.IsNullOrWhiteSpace(model) Then Return
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
            Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
            Using bitmap As New Bitmap(320, 180)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.Navy)
                    canvas.FillEllipse(Brushes.Coral, 50, 20, 120, 120)
                    bitmap.Save(Path.Combine(originals, "source-a.png"), ImageFormat.Png)
                    bitmap.Save(Path.Combine(generated, "query-a.png"), ImageFormat.Png)
                    canvas.Clear(Color.DarkGreen)
                    canvas.FillRectangle(Brushes.Gold, 20, 20, 70, 100)
                    bitmap.Save(Path.Combine(originals, "source-b.png"), ImageFormat.Png)
                    bitmap.Save(Path.Combine(generated, "query-b.png"), ImageFormat.Png)
                End Using
            End Using
            RunSta(Sub()
                       Using form As New Global.ReverseImageMatcher.WinForms.MainForm(Path.Combine(root, "data"))
                           form.Show()
                           form.txtOriginals.Text = originals
                           form.txtGenerated.Text = generated
                           form.txtModel.Text = model
                           form.chkGpu.Checked = False
                           form.numTopK.Value = 999
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("Suggested original 1 of 2", form.lblMatch.Text)
                           form.ActiveControl = form.btnReject
                           Assert.True(form.btnReject.Focused)
                           form.btnReject.PerformClick()
                           Assert.True(form.btnReject.Enabled)
                           Assert.True(form.btnReject.Focused)
                           Assert.True(form.btnStart.Enabled)
                           form.btnStart.PerformClick() ' A scan request during review work must be ignored.
                           ' No second click can advance the rank while the first operation is busy.
                           form.btnReject.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("Suggested original 2 of 2", form.lblMatch.Text)
                           Assert.True(form.btnReject.Focused)
                           form.btnSkip.PerformClick()
                           Assert.True(form.btnStart.Enabled)
                           WaitForIdle(form)
                           Assert.Contains("query-b.png", form.lblGenerated.Text)
                           Assert.Contains("Suggested original 1 of 2", form.lblMatch.Text)
                           form.btnReject.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("Suggested original 2 of 2", form.lblMatch.Text)
                           form.btnPreviousImage.PerformClick()
                           Assert.True(form.btnStart.Enabled)
                           WaitForIdle(form)
                           Assert.Contains("query-a.png", form.lblGenerated.Text)
                           Assert.Contains("Suggested original 1 of 2", form.lblMatch.Text)
                           form.btnSkip.PerformClick()
                           Assert.True(form.btnStart.Enabled)
                           WaitForIdle(form)
                           Assert.Contains("query-b.png", form.lblGenerated.Text)
                           Assert.Contains("Suggested original 1 of 2", form.lblMatch.Text)
                           Assert.Equal(DarkTheme.Red, form.btnCancel.AccentColor)
                           form.btnCancel.PerformClick()
                           form.Close()
                       End Using
                   End Sub, 180)
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub

    ''' <summary>Checks manual review of compliant names, reversible acceptance, and review after completion.</summary>
    <Fact>
    Public Sub OptionalVerifiedAcceptanceCanBeUndoneAndReviewedAgain()
        Dim model As String = Environment.GetEnvironmentVariable("REVERSE_IMAGE_MATCHER_TEST_MODEL")
        If String.IsNullOrWhiteSpace(model) Then Return
        Dim root As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
            Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "unidentified")).FullName
            Dim numbered As String = Path.Combine(generated, "source-2.png")
            Dim other As String = Path.Combine(generated, "z.png")
            Using bitmap As New Bitmap(320, 180)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    canvas.Clear(Color.Navy)
                    canvas.FillEllipse(Brushes.Coral, 50, 20, 120, 120)
                End Using
                bitmap.Save(Path.Combine(originals, "source.png"), ImageFormat.Png)
                bitmap.Save(numbered, ImageFormat.Png)
                bitmap.Save(other, ImageFormat.Png)
            End Using
            Dim hashBefore As String = RenameService.Hash(numbered)
            RunSta(Sub()
                       Using form As New Global.ReverseImageMatcher.WinForms.MainForm(Path.Combine(root, "data"))
                           form.Show()
                           form.txtOriginals.Text = originals
                           form.txtGenerated.Text = generated
                           form.txtModel.Text = model
                           form.chkGpu.Checked = False
                           form.chkSkipAlreadyNamed.Checked = False
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.False(form.chkSkipAlreadyNamed.Enabled)
                           Assert.Contains("source-2.png", form.lblGenerated.Text)
                           Assert.Equal("Accept (keep filename)", form.btnAccept.Text)
                           form.btnAccept.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("z.png", form.lblGenerated.Text)
                           Assert.True(form.btnUndo.Enabled)
                           ConfirmUndo(form)
                           Assert.Contains("source-2.png", form.lblGenerated.Text)
                           Assert.Contains("Suggested original 1 of 1", form.lblMatch.Text)
                           Assert.Equal(hashBefore, RenameService.Hash(numbered))
                           form.btnAccept.PerformClick()
                           WaitForIdle(form)
                           form.btnSkip.PerformClick()
                           WaitForIdle(form)
                           Assert.False(form.btnCancel.Enabled)
                           Assert.True(form.btnUndo.Enabled)
                           ConfirmUndo(form)
                           Assert.False(form.btnUndo.Enabled)
                           form.chkSkipAlreadyNamed.Checked = True
                           form.btnStart.PerformClick()
                           WaitForIdle(form)
                           Assert.Contains("source-2.png", form.lblGenerated.Text)
                           Assert.Equal("Accept (keep filename)", form.btnAccept.Text)
                           Assert.Equal(hashBefore, RenameService.Hash(numbered))
                           Assert.False(File.Exists(Path.Combine(generated, "source-3.png")))
                           form.btnCancel.PerformClick()
                           form.Close()
                       End Using
                   End Sub, 240)
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub

    Private Shared Sub ConfirmUndo(form As Global.ReverseImageMatcher.WinForms.MainForm)
        Using timer As New System.Windows.Forms.Timer With {.Interval = 30}
            AddHandler timer.Tick, Sub(sender As Object, e As EventArgs)
                                       For Each window As Form In Application.OpenForms
                                           If TypeOf window Is UndoRenameDialog Then
                                               timer.Stop()
                                               window.DialogResult = DialogResult.Yes
                                               Exit For
                                           End If
                                       Next
                                   End Sub
            timer.Start()
            form.btnUndo.PerformClick()
            WaitForIdle(form)
        End Using
    End Sub

    Private Shared Sub WaitForIdle(form As Global.ReverseImageMatcher.WinForms.MainForm)
        Dim deadline As Date = Date.UtcNow.AddSeconds(60)
        While form.IsProcessing AndAlso Date.UtcNow < deadline
            Application.DoEvents()
            Thread.Sleep(10)
        End While
        Assert.False(form.IsProcessing, "The scan did not return to an idle review state.")
        Assert.True(form.btnStart.Enabled)
    End Sub

    Private Shared Sub AssertCompactLayout(form As Global.ReverseImageMatcher.WinForms.MainForm)
        For Each field As DarkTextBox In New DarkTextBox() {form.txtOriginals, form.txtGenerated, form.txtModel}
            Assert.False(field.Multiline)
            Assert.InRange(field.Parent.Height, field.PreferredHeight, DarkTheme.Scale(form, 41))
            Assert.True(field.Parent.ClientRectangle.Contains(field.Bounds), "Path editor is clipped.")
        Next
        For Each button As DarkButton In New DarkButton() {form.btnOriginals, form.btnGenerated, form.btnModel, form.btnStart, form.btnCancel, form.btnLog, form.btnReset, form.btnToggleSetup, form.btnToggleLog, form.btnAccept, form.btnReject, form.btnSkip, form.btnPrevious, form.btnPreviousImage, form.btnUndo}
            Assert.True(button.Parent.ClientRectangle.Contains(button.Bounds), $"Button is clipped: {button.Text}")
            Assert.NotEqual(ButtonGlyph.None, button.Glyph)
            Assert.DoesNotContain("&", button.Text)
            Dim glyphBounds As Rectangle
            Dim textBounds As Rectangle = button.GetCaptionBounds(glyphBounds)
            Dim expected As Size = TextRenderer.MeasureText(button.Text, button.Font, New Size(4096, 4096), TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix)
            Assert.True(textBounds.Width >= expected.Width, $"Button caption is clipped: {button.Text}")
        Next
        For Each setting As Control In New Control() {form.chkGpu, form.numDevice, form.numTopK, form.chkOriginalSubfolders, form.chkGeneratedSubfolders, form.chkSkipAlreadyNamed}
            Assert.True(setting.Parent.ClientRectangle.Contains(setting.Bounds), "A recognition setting is clipped.")
        Next
        Assert.Equal(form.picOriginal.Height, form.picGenerated.Height)
        Assert.InRange(Math.Abs(form.picOriginal.Width - form.picGenerated.Width), 0, 1)
    End Sub

    Private Shared Sub AssertSerialization(controlType As Type, propertyName As String)
        Dim descriptor As PropertyDescriptor = TypeDescriptor.GetProperties(controlType)(propertyName)
        Assert.NotNull(descriptor)
        Dim attribute As DesignerSerializationVisibilityAttribute = DirectCast(descriptor.Attributes(GetType(DesignerSerializationVisibilityAttribute)), DesignerSerializationVisibilityAttribute)
        Assert.NotNull(attribute)
        Assert.Equal(DesignerSerializationVisibility.Visible, attribute.Visibility)
    End Sub

    Private Shared Sub RunSta(action As Action, Optional timeoutSeconds As Integer = 30)
        Dim failure As ExceptionDispatchInfo = Nothing
        Dim worker As New Thread(Sub()
                                     Try
                                         action()
                                     Catch ex As Exception
                                         failure = ExceptionDispatchInfo.Capture(ex)
                                     End Try
                                 End Sub) With {
            .IsBackground = True
                                 }
        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        Assert.True(worker.Join(TimeSpan.FromSeconds(timeoutSeconds)), "The STA UI regression test timed out.")
        If failure IsNot Nothing Then failure.Throw()
    End Sub

    Private NotInheritable Class PaintProbeButton
        Inherits DarkButton

        ''' <summary>Initializes a button for direct paint regression testing.</summary>
        Public Sub New()
        End Sub

        ''' <summary>Paints the button into an off-screen bitmap.</summary>
        Public Sub PaintState()
            Using bitmap As New Bitmap(Me.Width, Me.Height)
                Using canvas As Graphics = Graphics.FromImage(bitmap)
                    Using args As New PaintEventArgs(canvas, Me.ClientRectangle)
                        MyBase.OnPaintBackground(args)
                        MyBase.OnPaint(args)
                    End Using
                End Using
            End Using
        End Sub

        ''' <summary>Simulates the pointer entering the button.</summary>
        Public Sub Hover()
            MyBase.OnMouseEnter(EventArgs.Empty)
        End Sub

        ''' <summary>Simulates the keyboard pressing the button.</summary>
        Public Sub Press()
            MyBase.OnKeyDown(New KeyEventArgs(Keys.Space))
        End Sub

        ''' <summary>Simulates releasing the button and leaving its bounds.</summary>
        Public Sub Release()
            MyBase.OnKeyUp(New KeyEventArgs(Keys.Space))
            MyBase.OnMouseLeave(EventArgs.Empty)
        End Sub
    End Class
End Class
