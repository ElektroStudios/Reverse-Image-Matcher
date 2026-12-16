Option Strict On
Option Explicit On
Option Infer Off

Imports System.Diagnostics
Imports System.Drawing
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports ReverseImageMatcher.Core.Storage

Namespace Theming
    ''' <summary>Shows the exact image pair associated with a session acceptance before reversing it.</summary>
    Friend NotInheritable Class UndoRenameDialog
        Inherits Form

        Private ReadOnly originalPath As String
        Private ReadOnly generatedPath As String
        Private ReadOnly originalHeading As Label
        Private ReadOnly generatedHeading As Label
        Private ReadOnly confirmationOnly As Boolean
        ''' <summary>Displays the recorded original reference.</summary>
        Friend ReadOnly OriginalPreview As DarkPictureBox
        ''' <summary>Displays the recorded accepted image.</summary>
        Friend ReadOnly GeneratedPreview As DarkPictureBox

        ''' <summary>Builds a dark confirmation dialog from the recorded acceptance, not the current review.</summary>
        ''' <param name="owner">The parent form, used for the dialog font and monitor working area.</param>
        ''' <param name="record">The recorded acceptance to review before undoing it.</param>
        ''' <exception cref="ArgumentNullException">The owner or record is Nothing.</exception>
        Friend Sub New(owner As Form, record As RenameRecord)
            ArgumentNullException.ThrowIfNull(owner)
            ArgumentNullException.ThrowIfNull(record)
            Me.originalPath = record.Original
            Me.generatedPath = record.Target
            Me.confirmationOnly = String.Equals(record.Status, "verified", StringComparison.Ordinal)

            Me.SuspendLayout()
            Me.Font = owner.Font
            Me.BackColor = DarkTheme.Window
            Me.ForeColor = DarkTheme.TextColor
            Me.DoubleBuffered = True
            Me.Text = If(Me.confirmationOnly, "Undo match confirmation", "Undo last rename")
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.ShowIcon = False
            Me.ShowInTaskbar = False
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            ' The working area and all row heights below are already in device pixels.
            Me.AutoScaleMode = AutoScaleMode.None
            Dim area As Rectangle = Screen.FromControl(owner).WorkingArea
            Dim inset As Integer = DarkTheme.Scale(owner, 12)
            Dim rowHeight As Integer = Math.Max(DarkTheme.Scale(owner, 32), Me.Font.Height + DarkTheme.Scale(owner, 12))
            Dim buttonHeight As Integer = Math.Max(DarkTheme.Scale(owner, 46), Me.Font.Height + DarkTheme.Scale(owner, 26))
            Me.ClientSize = New Size(Math.Max(1, CInt(area.Width * 0.88)), Math.Max(1, CInt(area.Height * 0.82)))

            Dim root As New DarkTable With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 7, .Padding = New Padding(inset), .AutoSize = False}
            root.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, rowHeight))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            For i As Integer = 1 To 4
                root.RowStyles.Add(New RowStyle(SizeType.Absolute, rowHeight))
            Next
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, buttonHeight))

            Dim prompt As New Label With {.Text = If(Me.confirmationOnly, "Review the images below before withdrawing the match confirmation.", "Review the images below before restoring the previous filename."), .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .AutoEllipsis = True, .UseMnemonic = False}
            root.Controls.Add(prompt, 0, 0)

            Dim pair As New DarkTable With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2, .AutoSize = False}
            pair.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
            pair.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
            pair.RowStyles.Add(New RowStyle(SizeType.Absolute, rowHeight))
            pair.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Me.originalHeading = MakeHeading("Original reference image")
            Me.generatedHeading = MakeHeading(If(Me.confirmationOnly, "Confirmed image", "Renamed image"))
            Me.OriginalPreview = New DarkPictureBox With {.Dock = DockStyle.Fill, .TabStop = False, .AccessibleName = "Original reference image", .Margin = New Padding(0, 0, inset \ 2, 0)}
            Me.GeneratedPreview = New DarkPictureBox With {.Dock = DockStyle.Fill, .TabStop = False, .AccessibleName = If(Me.confirmationOnly, "Confirmed image", "Renamed image"), .Margin = New Padding(inset \ 2, 0, 0, 0)}
            Me.originalHeading.Margin = Me.OriginalPreview.Margin
            Me.generatedHeading.Margin = Me.GeneratedPreview.Margin
            pair.Controls.Add(Me.originalHeading, 0, 0)
            pair.Controls.Add(Me.generatedHeading, 1, 0)
            pair.Controls.Add(Me.OriginalPreview, 0, 1)
            pair.Controls.Add(Me.GeneratedPreview, 1, 1)
            root.Controls.Add(pair, 0, 1)

            root.Controls.Add(MakePathRow("Original image:", record.Original, owner, 0), 0, 2)
            root.Controls.Add(MakePathRow("Current filename:", record.Target, owner, 1), 0, 3)
            root.Controls.Add(MakePathRow(If(Me.confirmationOnly, "Filename remains:", "Restore filename to:"), record.Source, owner, 2), 0, 4)
            Dim note As New Label With {.Text = If(Me.confirmationOnly, "The match will be reopened for review. The filename and image contents will remain unchanged.", "Only the filename will change. Neither image will be edited."), .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = DarkTheme.Muted, .AutoEllipsis = True, .UseMnemonic = False}
            root.Controls.Add(note, 0, 5)

            Dim buttons As New DarkFlow With {.Dock = DockStyle.Fill, .AutoSize = False, .WrapContents = False, .FlowDirection = FlowDirection.RightToLeft, .TabIndex = 3}
            Dim restoreButton As New DarkButton With {.Text = If(Me.confirmationOnly, "Undo confirmation", "Restore filename"), .Glyph = ButtonGlyph.Undo, .AccentColor = DarkTheme.Amber, .DialogResult = DialogResult.Yes, .TabIndex = 1}
            Dim cancelButton As New DarkButton With {.Text = "Cancel", .Glyph = ButtonGlyph.Close, .DialogResult = DialogResult.No, .TabIndex = 0}
            buttons.Controls.Add(restoreButton)
            buttons.Controls.Add(cancelButton)
            root.Controls.Add(buttons, 0, 6)
            Me.AcceptButton = cancelButton
            Me.CancelButton = cancelButton
            AddHandler Me.Shown, Sub(sender As Object, e As EventArgs) cancelButton.Focus()
            Me.Controls.Add(root)
            Me.ResumeLayout(True)
            Me.PerformLayout()
        End Sub

        Private Shared Function MakeHeading(caption As String) As Label
            Return New Label With {.Text = caption, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleCenter, .BackColor = DarkTheme.Surface, .ForeColor = DarkTheme.TextColor, .UseMnemonic = False, .AutoEllipsis = True}
        End Function

        Private Shared Function MakePathRow(caption As String, value As String, owner As Form, index As Integer) As Control
            Dim row As New DarkTable With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .AutoSize = False, .TabIndex = index, .Margin = New Padding(0, 3, 0, 0)}
            Dim labelWidth As Integer = TextRenderer.MeasureText("Restore filename to:", owner.Font).Width + DarkTheme.Scale(owner, 20)
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, labelWidth))
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            row.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Dim heading As New Label With {.Text = caption, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}
            Dim field As New DarkFrame With {.Dock = DockStyle.Fill, .Margin = System.Windows.Forms.Padding.Empty, .TabIndex = 0}
            Dim editor As New DarkTextBox With {.Text = value, .[ReadOnly] = True, .Dock = DockStyle.Fill, .TabStop = True, .TabIndex = 0, .AccessibleName = caption}
            field.Controls.Add(editor)
            row.Controls.Add(heading, 0, 0)
            row.Controls.Add(field, 1, 0)
            Return row
        End Function

        ''' <summary>Loads the two recorded images off the UI thread, without retaining file locks.</summary>
        ''' <param name="token">A token that cancels preview loading.</param>
        Friend Async Function LoadPreviewsAsync(token As CancellationToken) As Task
            Await LoadPreviewAsync(Me.OriginalPreview, Me.originalHeading, Me.originalPath, "Original reference image", token).ConfigureAwait(True)
            Await LoadPreviewAsync(Me.GeneratedPreview, Me.generatedHeading, Me.generatedPath, If(Me.confirmationOnly, "Confirmed image", "Renamed image"), token).ConfigureAwait(True)
        End Function

        Private Shared Async Function LoadPreviewAsync(picture As DarkPictureBox, heading As Label, filePath As String, caption As String, token As CancellationToken) As Task
            Dim rendered As Bitmap = Nothing
            Try
                Dim bounds As New Size(Math.Max(1, picture.ClientSize.Width), Math.Max(1, picture.ClientSize.Height))
                rendered = Await Task.Run(Function() PreviewRenderer.Load(filePath, bounds, token), token).ConfigureAwait(True)
                token.ThrowIfCancellationRequested()
                Dim old As Image = picture.BackgroundImage
                picture.BackgroundImage = rendered
                rendered = Nothing
                If old IsNot Nothing Then old.Dispose()
                heading.Text = caption
                heading.ForeColor = DarkTheme.TextColor
            Catch ex As OperationCanceledException
                Throw
            Catch ex As Exception
                ' A missing original does not invalidate a safe filename restoration.
                heading.Text = caption & " — preview unavailable"
                heading.ForeColor = DarkTheme.Amber
                Trace.TraceWarning("Undo preview unavailable: " & filePath & " — " & ex.Message)
            Finally
                If rendered IsNot Nothing Then rendered.Dispose()
            End Try
        End Function

        Protected Overrides Sub OnHandleCreated(e As EventArgs)
            MyBase.OnHandleCreated(e)
            DarkTheme.ApplyTitleBar(Me.Handle)
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then
                Dim pictures As DarkPictureBox() = {Me.OriginalPreview, Me.GeneratedPreview}
                For Each picture As DarkPictureBox In pictures
                    If picture Is Nothing Then Continue For
                    Dim oldImage As Image = picture.BackgroundImage
                    picture.BackgroundImage = Nothing
                    If oldImage IsNot Nothing Then oldImage.Dispose()
                Next
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class
End Namespace
