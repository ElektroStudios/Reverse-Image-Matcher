Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports Microsoft.Data.Sqlite

Namespace Storage
    ''' <summary>Backs up and clears the active index and rename journal after all review work has stopped.</summary>
    Public NotInheritable Class DatabaseResetService
        Private Sub New()
        End Sub

        ''' <summary>Creates a consistent backup and clears the active index and rename journal.</summary>
        ''' <param name="databasePath">Path to the active SQLite database.</param>
        ''' <returns>Backup path, or Nothing when no active database exists.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="InvalidOperationException">The journal contains unfinished rename operations.</exception>
        Public Shared Function Reset(databasePath As String) As String
            ArgumentException.ThrowIfNullOrWhiteSpace(databasePath)
            Dim fullPath As String = Path.GetFullPath(databasePath)
            If Not File.Exists(fullPath) Then Return Nothing
            Dim backupFolder As String = Path.Combine(Path.GetDirectoryName(fullPath), "backups")
            Dim backupPath As String = Path.Combine(backupFolder, $"index-{Date.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.sqlite3")
            ' No pooled connections belonging to this operation. The review session must already be disposed.
            Using source As New SqliteConnection(New SqliteConnectionStringBuilder With {.DataSource = fullPath, .Mode = SqliteOpenMode.ReadWrite, .Pooling = False}.ToString())
                source.Open()
                Using check As SqliteCommand = source.CreateCommand()
                    check.CommandText = "PRAGMA busy_timeout=5000; PRAGMA synchronous=FULL;"
                    check.ExecuteNonQuery()
                    check.CommandText = "SELECT COUNT(*) FROM renames WHERE status IN ('pending','undo_pending')"
                    If Convert.ToInt64(check.ExecuteScalar()) > 0 Then Throw New InvalidOperationException("The database contains unfinished file rename operations. Resolve them by scanning the affected collection before resetting the database.")
                End Using
                Directory.CreateDirectory(backupFolder)
                Try
                    Using backup As New SqliteConnection(New SqliteConnectionStringBuilder With {.DataSource = backupPath, .Pooling = False}.ToString())
                        backup.Open()
                        ' SQLite's online backup includes committed WAL data, unlike File.Copy of the main file.
                        source.BackupDatabase(backup)
                    End Using
                Catch
                    Try
                        File.Delete(backupPath)
                    Catch ex As IOException
                        System.Diagnostics.Trace.TraceWarning("Could not remove the incomplete database backup: " & ex.Message)
                    Catch ex As UnauthorizedAccessException
                        System.Diagnostics.Trace.TraceWarning("Could not access the incomplete database backup: " & ex.Message)
                    End Try
                    Throw
                End Try
                Using transaction As SqliteTransaction = source.BeginTransaction()
                    Using clear As SqliteCommand = source.CreateCommand()
                        clear.Transaction = transaction
                        clear.CommandText = "DELETE FROM features; DELETE FROM renames; DELETE FROM sqlite_sequence WHERE name='renames';"
                        clear.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                End Using
            End Using
            Return backupPath
        End Function
    End Class
End Namespace
