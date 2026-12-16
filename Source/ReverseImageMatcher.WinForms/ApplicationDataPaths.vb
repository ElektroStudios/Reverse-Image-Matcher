Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO

''' <summary>Locates local application data and safely migrates older product folders.</summary>
Friend Module ApplicationDataPaths
    Friend Const ProductName As String = "Reverse Image Matcher"

    Friend ReadOnly Property CurrentFolder As String
        Get
            Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName)
        End Get
    End Property

    Friend Sub MigrateLegacyFolder(localRoot As String)
        Dim newFolder As String = Path.Combine(localRoot, ProductName)
        Dim legacyFolders As String() = {Path.Combine(localRoot, "WallpaperMatcher"), Path.Combine(localRoot, "AI Wallpaper Source Matcher"), Path.Combine(localRoot, "AI Image Source Matcher")}
        Dim populated As New List(Of String)()
        For Each folder As String In legacyFolders.Append(newFolder)
            If Directory.Exists(folder) AndAlso Directory.EnumerateFileSystemEntries(folder).Any() Then populated.Add(folder)
        Next
        ' Check all locations before moving anything; never merge independent journals.
        If populated.Count > 1 Then
            Throw New IOException("Multiple local data folders contain data. Close the application and back up these folders before resolving the conflict manually:" & Environment.NewLine & String.Join(Environment.NewLine, populated))
        End If
        If populated.Count = 0 OrElse String.Equals(populated(0), newFolder, StringComparison.OrdinalIgnoreCase) Then Return
        If Directory.Exists(newFolder) Then Directory.Delete(newFolder)
        ' A same-volume directory move keeps the SQLite database, WAL, logs and backups together.
        Directory.Move(populated(0), newFolder)
    End Sub
End Module
