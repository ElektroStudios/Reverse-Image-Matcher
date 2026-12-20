Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Windows.Forms

Namespace Theming
    ' Read-only, buffered log with a fully painted vertical scrollbar (including Windows 10).
    Friend Class DarkLog
        Inherits Control
        Private Const MaxLines As Integer = 1500
        Private ReadOnly lines As New List(Of String)
        Private first As Integer
        Private selected As Integer = -1
        Private selectAllLines As Boolean
        Private dragging As Boolean
        Private dragOffset As Integer
        ''' <summary>Initializes the scrollable, buffered activity log.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
            Me.BackColor = DarkTheme.Field
            Me.ForeColor = DarkTheme.Muted
            Me.TabStop = True
            Me.AccessibleRole = AccessibleRole.Text
            Me.AccessibleName = "Activity log"
            Dim menu As New ContextMenuStrip With {.Renderer = New DarkMenuRenderer(), .BackColor = DarkTheme.Surface, .ForeColor = DarkTheme.TextColor, .ShowImageMargin = False}
            menu.Items.Add("Copy selected line", Nothing, Sub(sender As Object, e As EventArgs) Me.CopySelected())
            menu.Items.Add("Copy entire visible log history", Nothing, Sub(sender As Object, e As EventArgs) Me.CopyAll())
            menu.Items.Add("Scroll to latest message", Nothing, Sub(sender As Object, e As EventArgs) Me.SetFirst(Me.MaxFirst()))
            Me.ContextMenuStrip = menu
            menu.Font = Me.Font
        End Sub
        Protected Overrides Sub OnFontChanged(e As EventArgs)
            MyBase.OnFontChanged(e)
            If Me.ContextMenuStrip IsNot Nothing Then Me.ContextMenuStrip.Font = Me.Font
            If Me.lines IsNot Nothing Then Me.SetFirst(Me.first)
        End Sub
        Private Function LineHeight() As Integer
            Return Me.Font.Height + DarkTheme.Scale(Me, 3)
        End Function
        Private Function PageLines() As Integer
            Return Math.Max(1, (Me.Height - DarkTheme.Scale(Me, 10)) \ Me.LineHeight())
        End Function
        Private Function MaxFirst() As Integer
            Return Math.Max(0, Me.lines.Count - Me.PageLines())
        End Function
        Private Sub SetFirst(value As Integer)
            Me.first = Math.Clamp(value, 0, Me.MaxFirst())
            Me.Invalidate()
        End Sub
        ''' <summary>Gets the index of the first currently visible retained log line.</summary>
        Friend ReadOnly Property FirstVisibleLine As Integer
            Get
                Return Me.first
            End Get
        End Property

        ''' <summary>Gets the greatest valid first-visible line index for the current log contents.</summary>
        Friend ReadOnly Property MaximumFirstLine As Integer
            Get
                Return Me.MaxFirst()
            End Get
        End Property

        ''' <summary>Gets the number of retained log lines.</summary>
        Friend ReadOnly Property RetainedLineCount As Integer
            Get
                Return Me.lines.Count
            End Get
        End Property

        ''' <summary>Appends a message to the bounded activity log.</summary>
        ''' <param name="value">The message to append; embedded line breaks are split into individual log lines.</param>
        ''' <param name="autoScroll">True to follow the newest message; otherwise, preserve the current reading position.</param>
        Public Sub AppendLine(value As String, Optional autoScroll As Boolean = True)
            Me.lines.AddRange(value.Replace(vbCrLf, vbLf, StringComparison.Ordinal).Replace(vbCr, vbLf, StringComparison.Ordinal).Split(ChrW(10)))
            If Me.lines.Count > MaxLines Then
                Dim removed As Integer = Me.lines.Count - MaxLines
                Me.lines.RemoveRange(0, removed)
                Me.first = Math.Max(0, Me.first - removed)
                Me.selected = If(Me.selected >= removed, Me.selected - removed, -1)
            End If
            Me.SetFirst(If(autoScroll, Me.MaxFirst(), Me.first))
        End Sub

        ''' <summary>Moves the activity log to the newest retained message.</summary>
        Friend Sub ScrollToLatest()
            Me.SetFirst(Me.MaxFirst())
        End Sub

        ''' <summary>Clears the visible activity log and its selection.</summary>
        Public Sub ClearLog()
            Me.lines.Clear()
            Me.first = 0
            Me.selected = -1
            Me.selectAllLines = False
            Me.Invalidate()
        End Sub
        Private Function Track() As Rectangle
            Dim trackWidth As Integer = DarkTheme.Scale(Me, 12)
            Return New Rectangle(Math.Max(1, Me.ClientSize.Width - trackWidth - 2), 2, trackWidth, Math.Max(1, Me.Height - 4))
        End Function
        Private Function Thumb(trackBounds As Rectangle) As Rectangle
            If Me.MaxFirst() = 0 Then Return trackBounds
            Dim h As Integer = Math.Min(trackBounds.Height, Math.Max(DarkTheme.Scale(Me, 18), CInt(Math.Round(trackBounds.Height * CDbl(Me.PageLines()) / Me.lines.Count))))
            Dim y As Integer = trackBounds.Top + CInt(Math.Round((trackBounds.Height - h) * CDbl(Me.first) / Me.MaxFirst()))
            Return New Rectangle(trackBounds.X, y, trackBounds.Width, h)
        End Function
        Protected Overrides Sub OnPaintBackground(pevent As PaintEventArgs)
            ' OnPaint clears and renders the entire buffered surface in a single pass.
        End Sub
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            e.Graphics.Clear(Me.BackColor)
            Dim trackBounds As Rectangle = Me.Track()
            Dim pad As Integer = DarkTheme.Scale(Me, 6)
            For i As Integer = Me.first To Math.Min(Me.lines.Count - 1, Me.first + Me.PageLines() - 1)
                Dim bounds As New Rectangle(pad, pad + (i - Me.first) * Me.LineHeight(), Math.Max(0, trackBounds.Left - pad * 2), Me.LineHeight())
                If i = Me.selected OrElse Me.selectAllLines Then
                    Using brush As New SolidBrush(DarkTheme.Blend(DarkTheme.Surface, DarkTheme.Blue, 0.3))
                        e.Graphics.FillRectangle(brush, bounds)
                    End Using
                End If
                TextRenderer.DrawText(e.Graphics, Me.lines(i), Me.Font, bounds, Me.ForeColor, TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis Or TextFormatFlags.VerticalCenter)
            Next
            If Me.MaxFirst() > 0 Then
                Using brush As New SolidBrush(DarkTheme.Surface)
                    e.Graphics.FillRectangle(brush, trackBounds)
                End Using
                Using brush As New SolidBrush(If(Me.dragging, DarkTheme.HoverBorder, DarkTheme.Border))
                    e.Graphics.FillRectangle(brush, Rectangle.Inflate(Me.Thumb(trackBounds), -1, 0))
                End Using
            End If
            DarkTheme.Outline(e.Graphics, Me.ClientRectangle, If(Me.Focused, DarkTheme.Blue, DarkTheme.Border))
        End Sub
        Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
            MyBase.OnMouseWheel(e)
            Me.SetFirst(Me.first - Math.Sign(e.Delta) * Math.Max(1, SystemInformation.MouseWheelScrollLines))
        End Sub
        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            Me.Focus()
            Dim trackBounds As Rectangle = Me.Track()
            If e.Button = MouseButtons.Left AndAlso Me.MaxFirst() > 0 AndAlso trackBounds.Contains(e.Location) Then
                Dim thumbBounds As Rectangle = Me.Thumb(trackBounds)
                If thumbBounds.Contains(e.Location) Then
                    Me.dragging = True
                    Me.dragOffset = e.Y - thumbBounds.Top
                    Me.Capture = True
                Else
                    Me.SetFirst(Me.first + If(e.Y < thumbBounds.Top, -Me.PageLines(), Me.PageLines()))
                End If
            ElseIf e.Button = MouseButtons.Left OrElse e.Button = MouseButtons.Right Then
                Dim row As Integer = Me.first + Math.Max(0, e.Y - DarkTheme.Scale(Me, 6)) \ Me.LineHeight()
                Me.selected = If(row < Me.lines.Count, row, -1)
                Me.selectAllLines = False
            End If
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            If Not Me.dragging Then Return
            Dim trackBounds As Rectangle = Me.Track()
            Dim travel As Integer = trackBounds.Height - Me.Thumb(trackBounds).Height
            If travel > 0 Then Me.SetFirst(CInt(Math.Round((e.Y - Me.dragOffset - trackBounds.Top) * CDbl(Me.MaxFirst()) / travel)))
        End Sub
        Protected Overrides Sub OnMouseUp(e As MouseEventArgs)
            MyBase.OnMouseUp(e)
            If Me.dragging Then
                Me.dragging = False
                Me.Capture = False
                Me.Invalidate()
            End If
        End Sub
        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            MyBase.OnMouseCaptureChanged(e)
            If Not Me.Capture Then Me.dragging = False
            Me.Invalidate()
        End Sub
        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Select Case keyData And Keys.KeyCode
                Case Keys.Up, Keys.Down, Keys.PageUp, Keys.PageDown, Keys.Home, Keys.End
                    Return True
            End Select
            Return MyBase.IsInputKey(keyData)
        End Function
        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.Up
                    Me.SetFirst(Me.first - 1)
                Case Keys.Down
                    Me.SetFirst(Me.first + 1)
                Case Keys.PageUp
                    Me.SetFirst(Me.first - Me.PageLines())
                Case Keys.PageDown
                    Me.SetFirst(Me.first + Me.PageLines())
                Case Keys.Home
                    Me.SetFirst(0)
                Case Keys.End
                    Me.SetFirst(Me.MaxFirst())
                Case Keys.A
                    If Not e.Control Then Return
                    Me.selectAllLines = True
                    Me.Invalidate()
                Case Keys.C
                    If Not e.Control Then Return
                    If Me.selectAllLines Then
                        Me.CopyAll()
                    Else
                        Me.CopySelected()
                    End If
                Case Else
                    Return
            End Select
            e.SuppressKeyPress = True
        End Sub
        Private Sub CopySelected()
            If Me.selected < 0 OrElse Me.selected >= Me.lines.Count Then Return
            Dim line As String = Me.lines(Me.selected)
            If Not String.IsNullOrEmpty(line) Then CopyText(line)
        End Sub
        Private Sub CopyAll()
            Dim content As String = String.Join(Environment.NewLine, Me.lines)
            If Not String.IsNullOrEmpty(content) Then CopyText(content)
        End Sub
        Private Shared Sub CopyText(value As String)
            ArgumentException.ThrowIfNullOrEmpty(value)
            Try
                Clipboard.SetText(value)
            Catch ex As System.Runtime.InteropServices.ExternalException
                System.Media.SystemSounds.Beep.Play()
            End Try
        End Sub
        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If Me.lines IsNot Nothing Then Me.SetFirst(Me.first)
        End Sub
        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing AndAlso Me.ContextMenuStrip IsNot Nothing Then Me.ContextMenuStrip.Dispose()
            MyBase.Dispose(disposing)
        End Sub
    End Class
End Namespace
