Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Windows.Forms

Namespace Theming
    ''' <summary>A buffered horizontal resize grip for the activity log.</summary>
    Friend NotInheritable Class DarkLogSplitter
        Inherits Control

        ''' <summary>Initializes the dark grip and enables keyboard resizing.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            Me.BackColor = DarkTheme.Window
            Me.Cursor = Cursors.SizeNS
            Me.Margin = System.Windows.Forms.Padding.Empty
            Me.TabStop = True
            Me.AccessibleName = "Resize activity log"
            Me.AccessibleRole = AccessibleRole.Grip
        End Sub

        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Dim key As Keys = keyData And Keys.KeyCode
            Return key = Keys.Up OrElse key = Keys.Down OrElse MyBase.IsInputKey(keyData)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim gripColor As Color = If(Me.Focused OrElse Me.Capture OrElse Me.ClientRectangle.Contains(Me.PointToClient(System.Windows.Forms.Cursor.Position)), DarkTheme.Blue, DarkTheme.HoverBorder)
            Dim middle As Integer = Me.ClientSize.Height \ 2
            Dim gripWidth As Integer = Math.Min(Me.ClientSize.Width, DarkTheme.Scale(Me, 48))
            Using line As New Pen(DarkTheme.Border), grip As New Pen(gripColor, Math.Max(1, DarkTheme.Scale(Me, 2)))
                e.Graphics.DrawLine(line, 0, middle, Math.Max(0, Me.ClientSize.Width - 1), middle)
                e.Graphics.DrawLine(grip, (Me.ClientSize.Width - gripWidth) \ 2, middle, (Me.ClientSize.Width + gripWidth) \ 2, middle)
            End Using
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            MyBase.OnMouseCaptureChanged(e)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e)
            Me.Invalidate()
        End Sub
    End Class
End Namespace
