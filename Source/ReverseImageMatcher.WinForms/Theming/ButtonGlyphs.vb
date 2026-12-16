Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Drawing.Drawing2D

Namespace Theming
    Friend Enum ButtonGlyph
        None
        Folder
        LogFolder
        Search
        StopSquare
        Reset
        Collapse
        Expand
        HideLog
        ShowLog
        Accept
        Reject
        Previous
        PreviousImage
        NextImage
        Undo
        Close
    End Enum

    ''' <summary>Draws consistent vector icons using the button's current foreground color.</summary>
    Friend Module ButtonGlyphs
        Friend Sub Draw(canvas As Graphics, bounds As Rectangle, glyph As ButtonGlyph, ink As Color)
            If glyph = ButtonGlyph.None OrElse bounds.Width <= 0 OrElse bounds.Height <= 0 Then Return
            Dim saved As GraphicsState = canvas.Save()
            Try
                canvas.TranslateTransform(bounds.Left, bounds.Top)
                canvas.ScaleTransform(bounds.Width / 16.0F, bounds.Height / 16.0F)
                canvas.SmoothingMode = SmoothingMode.AntiAlias
                Using pen As New Pen(ink, 1.6F) With {.StartCap = LineCap.Round, .EndCap = LineCap.Round, .LineJoin = LineJoin.Round}
                    Select Case glyph
                        Case ButtonGlyph.Folder, ButtonGlyph.LogFolder
                            canvas.DrawLines(pen, {New Point(1, 13), New Point(1, 3), New Point(6, 3), New Point(8, 5), New Point(14, 5), New Point(14, 13), New Point(1, 13)})
                            If glyph = ButtonGlyph.LogFolder Then canvas.DrawLine(pen, 4, 9, 11, 9)
                        Case ButtonGlyph.Search
                            canvas.DrawEllipse(pen, 2, 2, 9, 9)
                            canvas.DrawLine(pen, 10, 10, 14, 14)
                        Case ButtonGlyph.StopSquare
                            canvas.DrawRectangle(pen, 3, 3, 10, 10)
                        Case ButtonGlyph.Reset
                            canvas.DrawArc(pen, 3, 3, 11, 11, -75, 285)
                            canvas.DrawLines(pen, {New Point(2, 2), New Point(2, 7), New Point(7, 7)})
                        Case ButtonGlyph.Collapse
                            canvas.DrawLines(pen, {New Point(3, 10), New Point(8, 5), New Point(13, 10)})
                        Case ButtonGlyph.Expand
                            canvas.DrawLines(pen, {New Point(3, 5), New Point(8, 10), New Point(13, 5)})
                        Case ButtonGlyph.HideLog, ButtonGlyph.ShowLog
                            canvas.DrawRectangle(pen, 2, 2, 12, 12)
                            canvas.DrawLine(pen, 3, 10, 13, 10)
                            If glyph = ButtonGlyph.HideLog Then
                                canvas.DrawLines(pen, {New Point(5, 6), New Point(8, 3), New Point(11, 6)})
                            Else
                                canvas.DrawLines(pen, {New Point(5, 4), New Point(8, 7), New Point(11, 4)})
                            End If
                        Case ButtonGlyph.Accept
                            canvas.DrawLines(pen, {New Point(2, 8), New Point(6, 12), New Point(14, 3)})
                        Case ButtonGlyph.Reject, ButtonGlyph.Close
                            canvas.DrawLine(pen, 3, 3, 13, 13)
                            canvas.DrawLine(pen, 13, 3, 3, 13)
                        Case ButtonGlyph.Previous
                            canvas.DrawLines(pen, {New Point(10, 3), New Point(5, 8), New Point(10, 13)})
                        Case ButtonGlyph.PreviousImage
                            canvas.DrawLine(pen, 2, 3, 2, 13)
                            canvas.DrawLines(pen, {New Point(12, 3), New Point(6, 8), New Point(12, 13)})
                        Case ButtonGlyph.NextImage
                            canvas.DrawLine(pen, 14, 3, 14, 13)
                            canvas.DrawLines(pen, {New Point(4, 3), New Point(10, 8), New Point(4, 13)})
                        Case ButtonGlyph.Undo
                            canvas.DrawLines(pen, {New Point(6, 2), New Point(2, 6), New Point(6, 10)})
                            canvas.DrawArc(pen, 2, 6, 12, 8, 270, 180)
                    End Select
                End Using
            Finally
                canvas.Restore(saved)
            End Try
        End Sub
    End Module
End Namespace
