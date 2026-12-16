Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Windows.Forms

Namespace Theming
    Friend NotInheritable Class DarkDialog
        Inherits Form
        Private Sub New(owner As Form, heading As String, message As String, affirmative As String, confirm As Boolean)
            Me.SuspendLayout()
            Me.Font = owner.Font
            Me.BackColor = DarkTheme.Window
            Me.ForeColor = DarkTheme.TextColor
            Me.DoubleBuffered = True
            Me.Text = heading
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.ShowIcon = False
            Me.ShowInTaskbar = False
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.AutoSize = True
            Me.AutoSizeMode = AutoSizeMode.GrowAndShrink
            Me.ClientSize = New Size(540, 180)
            Dim body As New DarkTable With {.Dock = DockStyle.Fill, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .ColumnCount = 1, .RowCount = 2, .Padding = New Padding(18), .MinimumSize = New Size(540, 0)}
            body.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            body.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            body.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            Dim detail As New Label With {.Text = message, .AutoSize = True, .MaximumSize = New Size(500, 0), .ForeColor = DarkTheme.TextColor, .UseMnemonic = False, .Margin = New Padding(0, 0, 0, 18)}
            Dim buttons As New DarkFlow With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft}
            Dim yes As New DarkButton With {.Text = affirmative, .Glyph = If(confirm, ButtonGlyph.Accept, ButtonGlyph.Close), .DialogResult = If(confirm, DialogResult.Yes, DialogResult.OK), .AccentColor = If(confirm, DarkTheme.Amber, DarkTheme.Blue)}
            buttons.Controls.Add(yes)
            If confirm Then
                Dim no As New DarkButton With {.Text = "Cancel", .Glyph = ButtonGlyph.Close, .DialogResult = DialogResult.No}
                buttons.Controls.Add(no)
                Me.AcceptButton = no
                Me.CancelButton = no
                AddHandler Me.Shown, Sub(sender As Object, e As EventArgs) no.Focus()
            Else
                Me.AcceptButton = yes
                Me.CancelButton = yes
            End If
            body.Controls.Add(detail, 0, 0)
            body.Controls.Add(buttons, 0, 1)
            Me.Controls.Add(body)
            Me.AutoScaleDimensions = New SizeF(96, 96)
            Me.AutoScaleMode = AutoScaleMode.Dpi
            Me.ResumeLayout(True)
        End Sub
        Protected Overrides Sub OnHandleCreated(e As EventArgs)
            MyBase.OnHandleCreated(e)
            DarkTheme.ApplyTitleBar(Me.Handle)
        End Sub
        ''' <summary>Shows a dark confirmation dialog and returns whether the user confirmed.</summary>
        ''' <param name="owner">The parent form that owns the modal dialog.</param>
        ''' <param name="heading">The dialog title.</param>
        ''' <param name="message">The confirmation message displayed to the user.</param>
        ''' <param name="affirmative">The caption of the button that confirms the operation.</param>
        Public Shared Function Confirm(owner As Form, heading As String, message As String, affirmative As String) As Boolean
            Using dialog As New DarkDialog(owner, heading, message, affirmative, True)
                Return dialog.ShowDialog(owner) = DialogResult.Yes
            End Using
        End Function
        ''' <summary>Shows an error in a dark modal dialog.</summary>
        ''' <param name="owner">The parent form that owns the modal dialog.</param>
        ''' <param name="message">The error message displayed to the user.</param>
        Public Shared Sub ShowError(owner As Form, message As String)
            If message.Length > 1200 Then message = String.Concat(message.AsSpan(0, 1200), "… (See the activity log for details.)")
            Using dialog As New DarkDialog(owner, "Operation failed", message, "Close", False)
                dialog.ShowDialog(owner)
            End Using
        End Sub
    End Class
End Namespace
