Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO

''' <summary>Finds the next reviewable file without changing the order or the review state.</summary>
Friend Module ReviewNavigation
    Friend Function FindReviewable(files As String(), start As Integer, direction As Integer,
                                   accepted As HashSet(Of String), unreadable As HashSet(Of String),
                                   Optional alreadyNamed As HashSet(Of String) = Nothing) As Integer
        If direction <> -1 AndAlso direction <> 1 Then Throw New ArgumentOutOfRangeException(NameOf(direction))
        Dim index As Integer = start + direction
        While index >= 0 AndAlso index < files.Length
            If Not accepted.Contains(files(index)) AndAlso Not unreadable.Contains(files(index)) AndAlso (alreadyNamed Is Nothing OrElse Not alreadyNamed.Contains(files(index))) AndAlso File.Exists(files(index)) Then Return index
            index += direction
        End While
        Return -1
    End Function
End Module
