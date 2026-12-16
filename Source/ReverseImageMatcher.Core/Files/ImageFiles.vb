Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports System.Threading

Namespace Files
    ''' <summary>Provides normalized paths, collection validation and image-file enumeration.</summary>
    Public Module ImageFiles
        Private ReadOnly Extensions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif"}
        ''' <summary>Normalizes a directory path without a trailing separator.</summary>
        ''' <param name="value">Directory path to normalize.</param>
        ''' <returns>Absolute directory path.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function Root(value As String) As String
            ArgumentException.ThrowIfNullOrWhiteSpace(value)
            Return Path.TrimEndingDirectorySeparator(Path.GetFullPath(value.Trim()))
        End Function
        ''' <summary>Tests whether a path is a descendant of a directory.</summary>
        ''' <param name="filePath">Path to test.</param>
        ''' <param name="directory">Directory defining the boundary.</param>
        ''' <returns>True if the path is strictly within the directory.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function Inside(filePath As String, directory As String) As Boolean
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            ArgumentException.ThrowIfNullOrWhiteSpace(directory)
            Dim prefix As String = Root(directory)
            If Not Path.EndsInDirectorySeparator(prefix) Then prefix &= Path.DirectorySeparatorChar
            Return Path.GetFullPath(filePath).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
        End Function
        ''' <summary>Verifies that both collection directories exist, do not overlap and contain no reparse-point ancestors.</summary>
        ''' <param name="originals">Original image collection root.</param>
        ''' <param name="generated">Unidentified image collection root.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="DirectoryNotFoundException">One or both directories do not exist.</exception>
        ''' <exception cref="IOException">The directories overlap or use unsupported reparse points.</exception>
        Public Sub ValidateRoots(originals As String, generated As String)
            ArgumentException.ThrowIfNullOrWhiteSpace(originals)
            ArgumentException.ThrowIfNullOrWhiteSpace(generated)
            If Not Directory.Exists(originals) OrElse Not Directory.Exists(generated) Then Throw New DirectoryNotFoundException("Both directories must exist.")
            If String.Equals(Root(originals), Root(generated), StringComparison.OrdinalIgnoreCase) OrElse Inside(originals, generated) OrElse Inside(generated, originals) Then Throw New IOException("The original and unidentified directories must not overlap.")
            CheckNoReparse(originals)
            CheckNoReparse(generated)
        End Sub
        ''' <summary>Rejects paths with existing reparse-point components.</summary>
        ''' <param name="filePath">Path whose ancestors are checked.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="IOException">A path component is a reparse point.</exception>
        Public Sub CheckNoReparse(filePath As String)
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            Dim current As String = Path.GetFullPath(filePath)
            While current IsNot Nothing
                If (File.Exists(current) OrElse Directory.Exists(current)) AndAlso (File.GetAttributes(current) And FileAttributes.ReparsePoint) <> 0 Then Throw New IOException("Reparse points are not supported: " & current)
                current = Path.GetDirectoryName(current)
            End While
        End Sub
        ''' <summary>Enumerates supported image files, excluding reparse points. Call from a worker thread for large collections.</summary>
        ''' <param name="directory">Collection root.</param>
        ''' <param name="includeSubfolders">Whether to search subdirectories.</param>
        ''' <param name="cancellation">Token used to cancel enumeration.</param>
        ''' <returns>Case-insensitively sorted absolute paths when an absolute root is provided.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="OperationCanceledException">Enumeration was canceled.</exception>
        Public Function Enumerate(directory As String, includeSubfolders As Boolean, cancellation As CancellationToken) As String()
            ArgumentException.ThrowIfNullOrWhiteSpace(directory)
            cancellation.ThrowIfCancellationRequested()
            Dim options As New EnumerationOptions With {.RecurseSubdirectories = includeSubfolders, .IgnoreInaccessible = False, .AttributesToSkip = FileAttributes.ReparsePoint, .ReturnSpecialDirectories = False}
            Dim result As New List(Of String)
            ' MainForm invokes enumeration inside Task.Run; do not pump UI messages here.
            For Each item As String In System.IO.Directory.EnumerateFiles(directory, "*", options)
#If DEBUG Then
                Thread.CurrentThread.Join(0) ' Pumps pending messages to prevent ContextSwitchDeadlock during long-running file system enumerations.
#End If
                cancellation.ThrowIfCancellationRequested()
                If Extensions.Contains(Path.GetExtension(item)) Then result.Add(item)
            Next
            result.Sort(StringComparer.OrdinalIgnoreCase)
            Return result.ToArray()
        End Function
    End Module
End Namespace
