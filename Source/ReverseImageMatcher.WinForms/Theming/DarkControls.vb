Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows.Forms

Namespace Theming
    Friend Class DarkTable
        Inherits TableLayoutPanel
        ''' <summary>Initializes a double-buffered table layout panel.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.BackColor = DarkTheme.Window
            Me.TabStop = False
            Me.Margin = System.Windows.Forms.Padding.Empty
        End Sub
    End Class

    Friend Class DarkFlow
        Inherits FlowLayoutPanel
        ''' <summary>Initializes a double-buffered, wrapping flow layout panel.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.BackColor = DarkTheme.Window
            Me.AutoSize = True
            Me.AutoSizeMode = AutoSizeMode.GrowAndShrink
            Me.WrapContents = True
            Me.TabStop = False
            Me.Margin = System.Windows.Forms.Padding.Empty
        End Sub
    End Class

    Friend Class DarkFrame
        Inherits Panel
        ''' <summary>Initializes a bordered dark container for editing controls.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.BackColor = DarkTheme.Field
            Me.ForeColor = DarkTheme.TextColor
            Me.TabStop = False
            Me.Padding = New Padding(8, 4, 8, 4)
            Me.Margin = New Padding(3)
        End Sub
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            DarkTheme.Outline(e.Graphics, Me.ClientRectangle, If(Me.ContainsFocus, DarkTheme.Blue, DarkTheme.Border))
        End Sub
        Protected Overrides Sub OnEnter(e As EventArgs)
            MyBase.OnEnter(e)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnLeave(e As EventArgs)
            MyBase.OnLeave(e)
            Me.Invalidate()
        End Sub
    End Class

    Friend Class DarkButton
        Inherits Button
        Private hovered As Boolean
        Private pressed As Boolean
        Private accent As Color = Color.Empty
        Private iconGlyph As ButtonGlyph
        Private Const CaptionMeasureFlags As TextFormatFlags = TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix
        Private Const CaptionPaintFlags As TextFormatFlags = CaptionMeasureFlags Or TextFormatFlags.VerticalCenter

        Private Function MeasureCaption() As Size
            ' Measure the complete caption without a width constraint or ellipsis.
            Return TextRenderer.MeasureText(Me.Text, Me.Font,
                                            New Size(Integer.MaxValue, Integer.MaxValue), CaptionMeasureFlags)
        End Function

        ''' <summary>Calculates the icon and caption rectangles in client pixels.</summary>
        ''' <param name="glyphBounds">Receives the rectangle for the optional vector icon.</param>
        Friend Function GetCaptionBounds(ByRef glyphBounds As Rectangle) As Rectangle
            glyphBounds = Rectangle.Empty
            If Me.iconGlyph = ButtonGlyph.None Then Return Me.ClientRectangle

            Dim iconSize As Integer = DarkTheme.Scale(Me, 16)
            Dim gap As Integer = If(String.IsNullOrEmpty(Me.Text), 0, DarkTheme.Scale(Me, 5))
            Dim inset As Integer = DarkTheme.Scale(Me, 5)
            Dim availableWidth As Integer = Math.Max(0, Me.ClientSize.Width - 2 * inset)
            If availableWidth < iconSize OrElse Me.ClientSize.Height < iconSize Then Return Rectangle.Empty

            Dim captionWidth As Integer = If(String.IsNullOrEmpty(Me.Text), 0, Me.MeasureCaption().Width + DarkTheme.Scale(Me, 2))
            Dim groupWidth As Integer = Math.Min(availableWidth, iconSize + gap + captionWidth)
            Dim x As Integer = inset + (availableWidth - groupWidth) \ 2
            glyphBounds = New Rectangle(x, (Me.ClientSize.Height - iconSize) \ 2, iconSize, iconSize)

            Dim captionLeft As Integer = glyphBounds.Right + gap
            ' Give the renderer the entire remaining client area, not the measured width.
            Return New Rectangle(captionLeft, 0, Math.Max(0, Me.ClientSize.Width - inset - captionLeft), Me.ClientSize.Height)
        End Function

        ''' <summary>Gets or sets the vector icon painted before the button caption.</summary>
        ''' <exception cref="ArgumentOutOfRangeException">The assigned value is not a defined button glyph.</exception>
        <DefaultValue(ButtonGlyph.None), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Glyph As ButtonGlyph
            Get
                Return Me.iconGlyph
            End Get
            Set(value As ButtonGlyph)
                If Not [Enum].IsDefined(Of ButtonGlyph)(value) Then
                    Throw New ArgumentOutOfRangeException(NameOf(value))
                End If
                If Me.iconGlyph <> value Then
                    Me.iconGlyph = value
                    If Me.Parent IsNot Nothing Then Me.Parent.PerformLayout()
                    Me.Invalidate()
                End If
            End Set
        End Property

        ''' <summary>Reserves room for the icon in automatically sized buttons.</summary>
        ''' <param name="proposedSize">The available layout size suggested by the parent control.</param>
        Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
            Dim preferred As Size = MyBase.GetPreferredSize(proposedSize)
            If Me.iconGlyph <> ButtonGlyph.None Then
                Dim measured As Size = Me.MeasureCaption()
                Dim iconSize As Integer = DarkTheme.Scale(Me, 16)
                Dim gap As Integer = If(String.IsNullOrEmpty(Me.Text), 0, DarkTheme.Scale(Me, 5))
                Dim horizontalSpace As Integer = Math.Max(Me.Padding.Horizontal, DarkTheme.Scale(Me, 10))
                Dim captionWidth As Integer = If(String.IsNullOrEmpty(Me.Text), 0, measured.Width + DarkTheme.Scale(Me, 2))
                preferred.Width = Math.Max(preferred.Width, iconSize + gap + captionWidth + horizontalSpace)
                preferred.Height = Math.Max(preferred.Height, Math.Max(iconSize, measured.Height) + Me.Padding.Vertical + DarkTheme.Scale(Me, 2))
            End If
            Return preferred
        End Function

        ''' <summary>Gets or sets the semantic accent color; an empty color uses the neutral palette.</summary>
        <DefaultValue(GetType(Color), ""), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property AccentColor As Color
            Get
                Return Me.accent
            End Get
            Set(value As Color)
                Me.accent = value
                Me.Invalidate()
            End Set
        End Property
        ''' <summary>Initializes a buffered button with custom dark rendering.</summary>
        Public Sub New()
            Me.FlatStyle = FlatStyle.Flat
            Me.FlatAppearance.BorderSize = 0
            Me.UseVisualStyleBackColor = False
            Me.UseMnemonic = False
            Me.BackColor = DarkTheme.Surface
            Me.ForeColor = DarkTheme.TextColor
            Me.AutoSize = True
            Me.AutoSizeMode = AutoSizeMode.GrowAndShrink
            Me.Padding = New Padding(12, 6, 12, 6)
            Me.Margin = New Padding(3, 3, 4, 3)
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        End Sub
        Protected Overrides Sub OnPaintBackground(pevent As PaintEventArgs)
            ' The entire surface is painted once into the buffered paint surface.
        End Sub
        Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
            Dim colored As Boolean = Not Me.accent.IsEmpty AndAlso Me.Enabled
            Dim fill As Color = If(colored, Me.accent, DarkTheme.Surface)
            Dim ink As Color = If(colored, DarkTheme.Ink, DarkTheme.TextColor)
            Dim stroke As Color = If(colored, DarkTheme.Blend(fill, DarkTheme.Ink, 0.25), DarkTheme.Border)
            If Not Me.Enabled Then
                fill = DarkTheme.Blend(DarkTheme.Surface, DarkTheme.Window, 0.55)
                ink = DarkTheme.DisabledText
            ElseIf Me.pressed Then
                fill = DarkTheme.Blend(fill, Color.Black, 0.13)
            ElseIf Me.hovered Then
                fill = DarkTheme.Blend(fill, Color.White, 0.09)
                stroke = If(colored, Me.accent, DarkTheme.HoverBorder)
            End If
            pevent.Graphics.Clear(fill)
            DarkTheme.Outline(pevent.Graphics, Me.ClientRectangle, stroke)
            Me.DrawCaption(pevent.Graphics, ink)
            If Me.Focused AndAlso Me.Enabled Then
                Dim focusBounds As Rectangle = Rectangle.Inflate(Me.ClientRectangle, -3, -3)
                DarkTheme.Outline(pevent.Graphics, focusBounds, If(colored, DarkTheme.Ink, DarkTheme.Blue))
            End If
        End Sub
        ''' <summary>Draws the button glyph and caption within their measured bounds.</summary>
        ''' <param name="canvas">Buffered drawing surface.</param>
        ''' <param name="ink">Resolved text and glyph color.</param>
        Private Sub DrawCaption(canvas As Graphics, ink As Color)
            Dim glyphBounds As Rectangle
            Dim captionBounds As Rectangle = Me.GetCaptionBounds(glyphBounds)
            If Not glyphBounds.IsEmpty Then
                ButtonGlyphs.Draw(canvas, glyphBounds, Me.iconGlyph, ink)
            End If
            If captionBounds.Width > 0 AndAlso captionBounds.Height > 0 AndAlso Not String.IsNullOrEmpty(Me.Text) Then
                Dim flags As TextFormatFlags = CaptionPaintFlags Or If(Me.iconGlyph = ButtonGlyph.None, TextFormatFlags.HorizontalCenter, TextFormatFlags.Left)
                If Me.MeasureCaption().Width > captionBounds.Width Then flags = flags Or TextFormatFlags.EndEllipsis
                TextRenderer.DrawText(canvas, Me.Text, Me.Font, captionBounds, ink, flags)
            End If
        End Sub
        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            Me.hovered = True
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            Me.hovered = False
            Me.pressed = False
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnMouseDown(mevent As MouseEventArgs)
            MyBase.OnMouseDown(mevent)
            If mevent.Button = MouseButtons.Left Then Me.pressed = True
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnMouseUp(mevent As MouseEventArgs)
            Me.pressed = False
            MyBase.OnMouseUp(mevent)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            MyBase.OnMouseCaptureChanged(e)
            If Not Me.Capture Then Me.pressed = False
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnKeyDown(kevent As KeyEventArgs)
            MyBase.OnKeyDown(kevent)
            If kevent.KeyCode = Keys.Space Then Me.pressed = True
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnKeyUp(kevent As KeyEventArgs)
            Me.pressed = False
            MyBase.OnKeyUp(kevent)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnLostFocus(e As EventArgs)
            Me.pressed = False
            MyBase.OnLostFocus(e)
            Me.Invalidate()
        End Sub
        Protected Overrides Sub OnEnabledChanged(e As EventArgs)
            MyBase.OnEnabledChanged(e)
            Me.hovered = False
            Me.pressed = False
            Me.Invalidate()
        End Sub
    End Class

    ' Numeric step button: one immediate step, then repeat on the UI thread.
    ' Ordinary DarkButton instances retain standard click behavior.
    Friend NotInheritable Class DarkRepeatButton
        Inherits DarkButton
        Private Const InitialDelay As Integer = 400
        Private Const RepeatInterval As Integer = 65
        Private Const WmLeftButtonUp As Integer = &H202
        Private ReadOnly repeatTimer As New System.Windows.Forms.Timer()
        Private suppressReleaseClick As Boolean
        Private holding As Boolean
        Private timerDisposed As Boolean

        ''' <summary>Initializes a mouse auto-repeat button for a numeric editor.</summary>
        Public Sub New()
            Me.TabStop = False
            AddHandler Me.repeatTimer.Tick, AddressOf Me.RepeatTick
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            If e.Button <> MouseButtons.Left OrElse Not Me.Enabled Then Return
            Me.holding = True
            Me.Capture = True
            MyBase.OnClick(EventArgs.Empty)
            If Me.holding AndAlso Me.Enabled AndAlso Me.Capture Then
                Me.repeatTimer.Interval = InitialDelay
                Me.repeatTimer.Start()
            End If
        End Sub

        Private Sub RepeatTick(sender As Object, e As EventArgs)
            If Not Me.holding OrElse Not Me.Enabled OrElse Not Me.Capture OrElse (Control.MouseButtons And MouseButtons.Left) = MouseButtons.None Then
                Me.StopRepeat()
                Return
            End If
            If Not Me.ClientRectangle.Contains(Me.PointToClient(Control.MousePosition)) Then Return
            Me.repeatTimer.Interval = RepeatInterval
            MyBase.OnClick(EventArgs.Empty)
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            If m.Msg <> WmLeftButtonUp Then
                MyBase.WndProc(m)
                Return
            End If
            ' ButtonBase may raise Click before MouseUp. The press already stepped once.
            Me.suppressReleaseClick = True
            Me.StopRepeat()
            Try
                MyBase.WndProc(m)
            Finally
                Me.suppressReleaseClick = False
            End Try
        End Sub

        Protected Overrides Sub OnClick(e As EventArgs)
            If Not Me.suppressReleaseClick Then MyBase.OnClick(e)
        End Sub

        Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
            If Not Me.Capture Then Me.StopRepeat()
            MyBase.OnMouseCaptureChanged(e)
        End Sub

        Protected Overrides Sub OnEnabledChanged(e As EventArgs)
            If Not Me.Enabled Then Me.StopRepeat()
            MyBase.OnEnabledChanged(e)
        End Sub

        Protected Overrides Sub OnHandleDestroyed(e As EventArgs)
            Me.StopRepeat()
            MyBase.OnHandleDestroyed(e)
        End Sub

        Private Sub StopRepeat()
            Me.holding = False
            If Not Me.timerDisposed Then Me.repeatTimer?.Stop()
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing AndAlso Not Me.timerDisposed Then
                Me.StopRepeat()
                Me.timerDisposed = True
                Me.repeatTimer.Dispose()
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Friend Class DarkCheckBox
        Inherits CheckBox
        ''' <summary>Initializes a buffered checkbox with custom dark rendering.</summary>
        Public Sub New()
            Me.AutoSize = True
            Me.FlatStyle = FlatStyle.Flat
            Me.UseVisualStyleBackColor = False
            Me.BackColor = DarkTheme.Surface
            Me.ForeColor = DarkTheme.TextColor
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        End Sub
        ''' <summary>Calculates the checkbox size for its current font and display DPI.</summary>
        ''' <param name="proposedSize">The available layout size suggested by the parent control.</param>
        Public Overrides Function GetPreferredSize(proposedSize As Size) As Size
            Dim measured As Size = TextRenderer.MeasureText(Me.Text, Me.Font, New Size(4096, 4096), TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix)
            Return New Size(measured.Width + DarkTheme.Scale(Me, 28), Math.Max(measured.Height + DarkTheme.Scale(Me, 6), DarkTheme.Scale(Me, 26)))
        End Function
        Protected Overrides Sub OnPaintBackground(pevent As PaintEventArgs)
            ' OnPaint clears and renders the entire buffered surface in a single pass.
        End Sub
        Protected Overrides Sub OnPaint(pevent As PaintEventArgs)
            pevent.Graphics.Clear(Me.BackColor)
            Dim markSize As Integer = DarkTheme.Scale(Me, 16)
            Dim mark As New Rectangle(1, (Me.Height - markSize) \ 2, markSize, markSize)
            Using brush As New SolidBrush(If(Me.Checked AndAlso Me.Enabled, DarkTheme.Blue, DarkTheme.Field))
                pevent.Graphics.FillRectangle(brush, mark)
            End Using
            DarkTheme.Outline(pevent.Graphics, mark, If(Me.Focused, DarkTheme.Blue, DarkTheme.HoverBorder))
            If Me.Checked Then
                Using pen As New Pen(If(Me.Enabled, DarkTheme.Ink, DarkTheme.DisabledText), Math.Max(1, DarkTheme.Scale(Me, 2)))
                    Dim points As Point() = {New Point(mark.X + markSize \ 4, mark.Y + markSize \ 2), New Point(mark.X + markSize * 2 \ 5, mark.Y + markSize * 3 \ 4), New Point(mark.X + markSize * 4 \ 5, mark.Y + markSize \ 4)}
                    pevent.Graphics.DrawLines(pen, points)
                End Using
            End If
            Dim textBounds As New Rectangle(markSize + DarkTheme.Scale(Me, 7), 0, Math.Max(0, Me.Width - markSize - DarkTheme.Scale(Me, 7)), Me.Height)
            TextRenderer.DrawText(pevent.Graphics, Me.Text, Me.Font, textBounds, If(Me.Enabled, Me.ForeColor, DarkTheme.DisabledText), TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis)
        End Sub
        Protected Overrides Sub OnCheckedChanged(e As EventArgs)
            MyBase.OnCheckedChanged(e)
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

    Friend Class DarkTextBox
        Inherits TextBox
        ''' <summary>Initializes a native text editor with dark colors and context menu.</summary>
        Public Sub New()
            Me.BorderStyle = BorderStyle.None
            Me.BackColor = DarkTheme.Field
            Me.ForeColor = DarkTheme.TextColor
            Me.Margin = System.Windows.Forms.Padding.Empty
            Dim menu As New ContextMenuStrip With {.Renderer = New DarkMenuRenderer(), .BackColor = DarkTheme.Surface, .ForeColor = DarkTheme.TextColor, .ShowImageMargin = False}
            Dim undoItem As ToolStripItem = menu.Items.Add("Undo", Nothing, Sub(sender As Object, e As EventArgs) Me.Undo())
            Dim cutItem As ToolStripItem = menu.Items.Add("Cut", Nothing, Sub(sender As Object, e As EventArgs) Me.Cut())
            Dim copyItem As ToolStripItem = menu.Items.Add("Copy", Nothing, Sub(sender As Object, e As EventArgs) Me.Copy())
            Dim pasteItem As ToolStripItem = menu.Items.Add("Paste", Nothing, Sub(sender As Object, e As EventArgs) Me.Paste())
            menu.Items.Add("Select all", Nothing, Sub(sender As Object, e As EventArgs) Me.SelectAll())
            AddHandler menu.Opening, Sub(sender As Object, e As System.ComponentModel.CancelEventArgs)
                                         undoItem.Enabled = Not Me.[ReadOnly] AndAlso Me.CanUndo
                                         cutItem.Enabled = Not Me.[ReadOnly] AndAlso Me.SelectionLength > 0
                                         copyItem.Enabled = Me.SelectionLength > 0
                                         pasteItem.Enabled = Not Me.[ReadOnly]
                                     End Sub
            Me.ContextMenuStrip = menu
            menu.Font = Me.Font
        End Sub
        Protected Overrides Sub OnFontChanged(e As EventArgs)
            MyBase.OnFontChanged(e)
            If Me.ContextMenuStrip IsNot Nothing Then Me.ContextMenuStrip.Font = Me.Font
        End Sub
        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing AndAlso Me.ContextMenuStrip IsNot Nothing Then Me.ContextMenuStrip.Dispose()
            MyBase.Dispose(disposing)
        End Sub
    End Class

    Friend Class DarkMenuRenderer
        Inherits ToolStripProfessionalRenderer
        ''' <summary>Initializes the renderer with the dark menu color table.</summary>
        Public Sub New()
            MyBase.New(New DarkMenuColors())
            Me.RoundedEdges = False
        End Sub
        Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
            e.TextColor = If(e.Item.Enabled, DarkTheme.TextColor, DarkTheme.DisabledText)
            MyBase.OnRenderItemText(e)
        End Sub
    End Class

    Friend Class DarkMenuColors
        Inherits ProfessionalColorTable
        ''' <summary>Initializes the color table without system color overrides.</summary>
        Public Sub New()
            MyBase.New()
            Me.UseSystemColors = False
        End Sub

        ''' <summary>Gets the background color of a menu drop-down.</summary>
        Public Overrides ReadOnly Property ToolStripDropDownBackground As Color
            Get
                Return DarkTheme.Surface
            End Get
        End Property
        ''' <summary>Gets the outer menu border color.</summary>
        Public Overrides ReadOnly Property MenuBorder As Color
            Get
                Return DarkTheme.Border
            End Get
        End Property
        ''' <summary>Gets the border color of a highlighted menu item.</summary>
        Public Overrides ReadOnly Property MenuItemBorder As Color
            Get
                Return DarkTheme.HoverBorder
            End Get
        End Property
        ''' <summary>Gets the background color of a highlighted menu item.</summary>
        Public Overrides ReadOnly Property MenuItemSelected As Color
            Get
                Return DarkTheme.Blend(DarkTheme.Surface, DarkTheme.Blue, 0.25)
            End Get
        End Property
        ''' <summary>Gets the starting color of the menu image margin.</summary>
        Public Overrides ReadOnly Property ImageMarginGradientBegin As Color
            Get
                Return DarkTheme.Surface
            End Get
        End Property
        ''' <summary>Gets the middle color of the menu image margin.</summary>
        Public Overrides ReadOnly Property ImageMarginGradientMiddle As Color
            Get
                Return DarkTheme.Surface
            End Get
        End Property
        ''' <summary>Gets the ending color of the menu image margin.</summary>
        Public Overrides ReadOnly Property ImageMarginGradientEnd As Color
            Get
                Return DarkTheme.Surface
            End Get
        End Property
    End Class

    ' An editable spinner with no native white up/down window or non-client border.
    Friend NotInheritable Class DarkNumericTextBox
        Inherits DarkTextBox

        ''' <summary>Initializes an editor whose up/down keys change the numeric value.</summary>
        Public Sub New()
        End Sub

        Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
            Dim keyCode As Keys = keyData And Keys.KeyCode
            If (keyData And Keys.Modifiers) = Keys.None AndAlso (keyCode = Keys.Up OrElse keyCode = Keys.Down) Then Return True
            Return MyBase.IsInputKey(keyData)
        End Function
    End Class

    Friend Class DarkNumberBox
        Inherits UserControl
        Private ReadOnly editor As DarkTextBox
        Private ReadOnly decrease As DarkRepeatButton
        Private ReadOnly increase As DarkRepeatButton
        Private lower As Integer
        Private upper As Integer = 100
        Private current As Integer
        Private locked As Boolean
        ''' <summary>Initializes the editable numeric control and its step buttons.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.BackColor = DarkTheme.Surface
            Me.Margin = New Padding(3)
            Me.Size = New Size(112, 32)
            Me.TabStop = False
            Dim row As New DarkTable With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1, .BackColor = DarkTheme.Surface}
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 28))
            row.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 28))
            row.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Me.editor = New DarkNumericTextBox With {.Dock = DockStyle.Fill, .TextAlign = HorizontalAlignment.Center, .Text = "0", .AccessibleName = "Numeric value", .TabIndex = 0, .TabStop = True}
            Dim frame As New DarkFrame With {
                .Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 2, 0), .Padding = New Padding(3, 5, 3, 2),
                .TabIndex = 0,
                .TabStop = False
            }
            row.TabIndex = 0
            row.TabStop = False
            frame.Controls.Add(Me.editor)
            Me.decrease = New DarkRepeatButton With {.TabIndex = 1, .TabStop = False, .Text = "−", .AutoSize = False, .Dock = DockStyle.Fill, .Padding = System.Windows.Forms.Padding.Empty, .Margin = New Padding(0, 0, 2, 0), .AccessibleName = "Decrease value"}
            Me.increase = New DarkRepeatButton With {.TabIndex = 2, .TabStop = False, .Text = "+", .AutoSize = False, .Dock = DockStyle.Fill, .Padding = System.Windows.Forms.Padding.Empty, .Margin = System.Windows.Forms.Padding.Empty, .AccessibleName = "Increase value"}
            row.Controls.Add(frame, 0, 0)
            row.Controls.Add(Me.decrease, 1, 0)
            row.Controls.Add(Me.increase, 2, 0)
            Me.Controls.Add(row)
            AddHandler Me.decrease.Click, Sub(sender As Object, e As EventArgs) Me.AdjustValue(-1)
            AddHandler Me.increase.Click, Sub(sender As Object, e As EventArgs) Me.AdjustValue(1)
            AddHandler Me.editor.Leave, Sub(sender As Object, e As EventArgs) Me.Commit()
            AddHandler Me.editor.KeyDown, AddressOf Me.EditorKeyDown
            AddHandler Me.editor.KeyPress, Sub(sender As Object, e As KeyPressEventArgs)
                                               If Not Char.IsControl(e.KeyChar) AndAlso Not Char.IsDigit(e.KeyChar) Then e.Handled = True
                                           End Sub
        End Sub
        ''' <summary>Gets or sets the lowest permitted numeric value.</summary>
        <DefaultValue(0), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Minimum As Integer
            Get
                Return Me.lower
            End Get
            Set(value As Integer)
                Me.lower = value
                If Me.upper < Me.lower Then Me.upper = Me.lower
                Me.Value = Math.Clamp(Me.current, Me.lower, Me.upper)
            End Set
        End Property
        ''' <summary>Gets or sets the highest permitted value.</summary>
        <DefaultValue(100), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Maximum As Integer
            Get
                Return Me.upper
            End Get
            Set(value As Integer)
                Me.upper = value
                If Me.lower > Me.upper Then Me.lower = Me.upper
                Me.Value = Math.Clamp(Me.current, Me.lower, Me.upper)
            End Set
        End Property
        ''' <summary>Gets or sets the current value, constrained to the permitted range.</summary>
        <DefaultValue(0), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Value As Integer
            Get
                Me.Commit()
                Return Me.current
            End Get
            Set(value As Integer)
                Me.current = Math.Clamp(value, Me.lower, Me.upper)
                Me.editor.Text = Me.current.ToString(CultureInfo.InvariantCulture)
            End Set
        End Property
        ''' <summary>Gets or sets whether the number can be edited by the user.</summary>
        <DefaultValue(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property IsReadOnly As Boolean
            Get
                Return Me.locked
            End Get
            Set(value As Boolean)
                If value Then Me.Commit()
                Me.locked = value
                Me.editor.[ReadOnly] = value
                Me.editor.TabStop = Not value
                Me.decrease.Enabled = Not value
                Me.increase.Enabled = Not value
            End Set
        End Property
        ''' <summary>Applies explanatory text and tooltips to the spinner and its child controls.</summary>
        ''' <param name="tips">The tooltip provider used by the form.</param>
        ''' <param name="description">The explanation of this numeric setting.</param>
        Public Sub SetHelp(tips As ToolTip, description As String)
            Me.AccessibleName = description
            Me.editor.AccessibleName = description
            tips.SetToolTip(Me, description)
            tips.SetToolTip(Me.editor, description)
            tips.SetToolTip(Me.decrease, "Decrease. " & description)
            tips.SetToolTip(Me.increase, "Increase. " & description)
        End Sub
        Private Sub AdjustValue(delta As Integer)
            If Me.locked Then Return
            Dim oldValue As Integer = Me.Value
            Dim proposed As Long = CLng(oldValue) + delta
            Dim nextValue As Integer = CInt(Math.Clamp(proposed, CLng(Me.lower), CLng(Me.upper)))
            If oldValue <> nextValue Then Me.Value = nextValue
        End Sub

        Private Sub Commit()
            Dim parsed As Integer
            If Integer.TryParse(Me.editor.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, parsed) Then Me.current = Math.Clamp(parsed, Me.lower, Me.upper)
            Dim normalized As String = Me.current.ToString(CultureInfo.InvariantCulture)
            If Me.editor.Text <> normalized Then Me.editor.Text = normalized
        End Sub
        Private Sub EditorKeyDown(sender As Object, e As KeyEventArgs)
            If Me.locked Then Return
            Select Case e.KeyCode
                Case Keys.Up
                    Me.AdjustValue(1)
                Case Keys.Down
                    Me.AdjustValue(-1)
                Case Keys.Enter
                    Me.Commit()
                Case Else
                    Return
            End Select
            e.SuppressKeyPress = True
        End Sub
    End Class

    Friend Class DarkPictureBox
        Inherits PictureBox
        ''' <summary>Initializes a buffered image preview with zoom and a dark border.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.SetStyle(ControlStyles.StandardClick Or ControlStyles.StandardDoubleClick, True)
            Me.BorderStyle = BorderStyle.None
            Me.BackColor = DarkTheme.Preview
            Me.BackgroundImageLayout = ImageLayout.Zoom
            Me.SizeMode = PictureBoxSizeMode.Zoom
        End Sub
        Protected Overrides Sub OnPaint(pe As PaintEventArgs)
            MyBase.OnPaint(pe)
            DarkTheme.Outline(pe.Graphics, Me.ClientRectangle, DarkTheme.Border)
        End Sub
    End Class

    Friend Class DarkProgressBar
        Inherits Control
        Private maxValue As Integer = 1
        Private progress As Integer
        ''' <summary>Initializes the custom buffered progress indicator.</summary>
        Public Sub New()
            Me.DoubleBuffered = True
            Me.SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.BackColor = DarkTheme.Field
            Me.TabStop = False
            Me.AccessibleRole = AccessibleRole.ProgressBar
        End Sub
        ''' <summary>Gets or sets the highest permitted value.</summary>
        <DefaultValue(1), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Maximum As Integer
            Get
                Return Me.maxValue
            End Get
            Set(value As Integer)
                Me.maxValue = Math.Max(1, value)
                Me.progress = Math.Min(Me.progress, Me.maxValue)
                Me.Invalidate()
            End Set
        End Property
        ''' <summary>Gets or sets the current value, constrained to the permitted range.</summary>
        <DefaultValue(0), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)>
        Public Property Value As Integer
            Get
                Return Me.progress
            End Get
            Set(value As Integer)
                Me.progress = Math.Clamp(value, 0, Me.maxValue)
                Me.Invalidate()
            End Set
        End Property
        Protected Overrides Sub OnPaintBackground(pevent As PaintEventArgs)
            ' OnPaint clears and renders the entire buffered surface in a single pass.
        End Sub
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            e.Graphics.Clear(Me.BackColor)
            Dim fillWidth As Integer = CInt(Math.Round(Math.Max(0, Me.ClientSize.Width - 2) * (Me.progress / CDbl(Me.maxValue))))
            If fillWidth > 0 AndAlso Me.Height > 2 Then
                Using brush As New SolidBrush(DarkTheme.Blue)
                    e.Graphics.FillRectangle(brush, 1, 1, fillWidth, Me.Height - 2)
                End Using
            End If
            DarkTheme.Outline(e.Graphics, Me.ClientRectangle, DarkTheme.Border)
        End Sub
    End Class
End Namespace
