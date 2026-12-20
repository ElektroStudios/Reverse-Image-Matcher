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
        ''' <summary>Displays a pencil for editing an image.</summary>
        Edit
        ''' <summary>Displays a wastebasket for clearing the visible activity log.</summary>
        ClearLog
        ''' <summary>Displays a folder with a selected-file marker.</summary>
        RevealFile
    End Enum

    ''' <summary>Draws consistent vector icons using the button's current foreground color.</summary>
    Friend Module ButtonGlyphs
        ''' <summary>Polyline vertices for the Folder glyph.</summary>
        Private ReadOnly FolderPoints As Point() = {New Point(1, 13), New Point(1, 3), New Point(6, 3), New Point(8, 5), New Point(14, 5), New Point(14, 13), New Point(1, 13)}

        ''' <summary>Polyline vertices for the Reset glyph.</summary>
        Private ReadOnly ResetPoints As Point() = {New Point(2, 2), New Point(2, 7), New Point(7, 7)}

        ''' <summary>Polyline vertices for the Collapse glyph.</summary>
        Private ReadOnly CollapsePoints As Point() = {New Point(3, 10), New Point(8, 5), New Point(13, 10)}

        ''' <summary>Polyline vertices for the Expand glyph.</summary>
        Private ReadOnly ExpandPoints As Point() = {New Point(3, 5), New Point(8, 10), New Point(13, 5)}

        ''' <summary>Polyline vertices for the HideLog glyph.</summary>
        Private ReadOnly HideLogPoints As Point() = {New Point(5, 6), New Point(8, 3), New Point(11, 6)}

        ''' <summary>Polyline vertices for the ShowLog glyph.</summary>
        Private ReadOnly ShowLogPoints As Point() = {New Point(5, 4), New Point(8, 7), New Point(11, 4)}

        ''' <summary>Polyline vertices for the Accept glyph.</summary>
        Private ReadOnly AcceptPoints As Point() = {New Point(2, 8), New Point(6, 12), New Point(14, 3)}

        ''' <summary>Polyline vertices for the Previous glyph.</summary>
        Private ReadOnly PreviousPoints As Point() = {New Point(10, 3), New Point(5, 8), New Point(10, 13)}

        ''' <summary>Polyline vertices for the PreviousImage glyph.</summary>
        Private ReadOnly PreviousImagePoints As Point() = {New Point(12, 3), New Point(6, 8), New Point(12, 13)}

        ''' <summary>Polyline vertices for the NextImage glyph.</summary>
        Private ReadOnly NextImagePoints As Point() = {New Point(4, 3), New Point(10, 8), New Point(4, 13)}

        ''' <summary>Polyline vertices for the Undo glyph.</summary>
        Private ReadOnly UndoPoints As Point() = {New Point(6, 2), New Point(2, 6), New Point(6, 10)}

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
                            canvas.DrawLines(pen, FolderPoints)
                            If glyph = ButtonGlyph.LogFolder Then canvas.DrawLine(pen, 4, 9, 11, 9)
                        Case ButtonGlyph.RevealFile
                            canvas.DrawLines(pen, FolderPoints)
                            canvas.DrawRectangle(pen, 5, 7, 5, 4)
                        Case ButtonGlyph.Edit
                            canvas.DrawPolygon(pen, {New Point(2, 14), New Point(3, 10), New Point(12, 1), New Point(15, 4), New Point(6, 13)})
                            canvas.DrawLine(pen, 10, 3, 13, 6)
                        Case ButtonGlyph.ClearLog
                            canvas.DrawLine(pen, 2, 4, 14, 4)
                            canvas.DrawLines(pen, {New Point(6, 4), New Point(6, 2), New Point(10, 2), New Point(10, 4)})
                            canvas.DrawLines(pen, {New Point(4, 6), New Point(5, 14), New Point(11, 14), New Point(12, 6)})
                            canvas.DrawLine(pen, 7, 7, 7, 11)
                            canvas.DrawLine(pen, 9, 7, 9, 11)
                        Case ButtonGlyph.Search
                            canvas.DrawEllipse(pen, 2, 2, 9, 9)
                            canvas.DrawLine(pen, 10, 10, 14, 14)
                        Case ButtonGlyph.StopSquare
                            canvas.DrawRectangle(pen, 3, 3, 10, 10)
                        Case ButtonGlyph.Reset
                            canvas.DrawArc(pen, 3, 3, 11, 11, -75, 285)
                            canvas.DrawLines(pen, ResetPoints)
                        Case ButtonGlyph.Collapse
                            canvas.DrawLines(pen, CollapsePoints)
                        Case ButtonGlyph.Expand
                            canvas.DrawLines(pen, ExpandPoints)
                        Case ButtonGlyph.HideLog, ButtonGlyph.ShowLog
                            canvas.DrawRectangle(pen, 2, 2, 12, 12)
                            canvas.DrawLine(pen, 3, 10, 13, 10)
                            If glyph = ButtonGlyph.HideLog Then
                                canvas.DrawLines(pen, HideLogPoints)
                            Else
                                canvas.DrawLines(pen, ShowLogPoints)
                            End If
                        Case ButtonGlyph.Accept
                            canvas.DrawLines(pen, AcceptPoints)
                        Case ButtonGlyph.Reject, ButtonGlyph.Close
                            canvas.DrawLine(pen, 3, 3, 13, 13)
                            canvas.DrawLine(pen, 13, 3, 3, 13)
                        Case ButtonGlyph.Previous
                            canvas.DrawLines(pen, PreviousPoints)
                        Case ButtonGlyph.PreviousImage
                            canvas.DrawLine(pen, 2, 3, 2, 13)
                            canvas.DrawLines(pen, PreviousImagePoints)
                        Case ButtonGlyph.NextImage
                            canvas.DrawLine(pen, 14, 3, 14, 13)
                            canvas.DrawLines(pen, NextImagePoints)
                        Case ButtonGlyph.Undo
                            canvas.DrawLines(pen, UndoPoints)
                            canvas.DrawArc(pen, 2, 6, 12, 8, 270, 180)
                    End Select
                End Using
            Finally
                canvas.Restore(saved)
            End Try
        End Sub

        ''' <summary>Creates a bitmap of the selected vector glyph for a themed menu item.</summary>
        ''' <param name="glyph">The glyph to render.</param>
        ''' <returns>A 20-by-20 bitmap owned by the caller.</returns>
        Friend Function CreateImage(glyph As ButtonGlyph) As Bitmap
            If Not [Enum].IsDefined(Of ButtonGlyph)(glyph) Then Throw New ArgumentOutOfRangeException(NameOf(glyph))
            Dim result As New Bitmap(20, 20, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)
            Using canvas As Graphics = Graphics.FromImage(result)
                ButtonGlyphs.Draw(canvas, New Rectangle(2, 2, 16, 16), glyph, DarkTheme.TextColor)
            End Using
            Return result
        End Function
    End Module
End Namespace
