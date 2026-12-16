Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.IO
Imports System.Reflection

''' <summary>Provides the embedded multi-resolution icon shared by the application windows.</summary>
Friend Module ApplicationIcon
    Friend ReadOnly SharedIcon As Icon = LoadIcon()

    Private Function LoadIcon() As Icon
        Dim appAssembly As Assembly = GetType(MainForm).Assembly
        Using resource As Stream = appAssembly.GetManifestResourceStream("ReverseImageMatcher.ApplicationIcon.ico")
            If resource Is Nothing Then Throw New InvalidOperationException("The embedded application icon is missing.")
            Using decoded As New Icon(resource)
                Return DirectCast(decoded.Clone(), Icon)
            End Using
        End Using
    End Function
End Module
