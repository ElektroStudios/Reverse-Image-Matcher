Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports Microsoft.Data.Sqlite
Imports ReverseImageMatcher.Core.Models

Namespace Storage
    ''' <summary>Persists visual features and filesystem rename journal entries in SQLite.</summary>
    Public NotInheritable Class FeatureStore
        Implements IDisposable
        Private ReadOnly db As SqliteConnection
        ''' <summary>Opens the database and initializes its schema if necessary.</summary>
        ''' <param name="databasePath">Path to the SQLite database.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Sub New(databasePath As String)
            ArgumentException.ThrowIfNullOrWhiteSpace(databasePath)
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath)))
            Me.db = New SqliteConnection(New SqliteConnectionStringBuilder With {.DataSource = databasePath}.ToString())
            Me.db.Open()
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL; PRAGMA busy_timeout=5000; CREATE TABLE IF NOT EXISTS features(path TEXT COLLATE NOCASE NOT NULL, model TEXT NOT NULL, bytes INTEGER NOT NULL, ticks INTEGER NOT NULL, width INTEGER NOT NULL, height INTEGER NOT NULL, cls BLOB NOT NULL, mean BLOB NOT NULL, regions BLOB NOT NULL, PRIMARY KEY(path,model)); CREATE TABLE IF NOT EXISTS renames(id INTEGER PRIMARY KEY AUTOINCREMENT, source TEXT NOT NULL, target TEXT NOT NULL, original TEXT NOT NULL, sha TEXT NOT NULL, status TEXT NOT NULL, utc TEXT NOT NULL); CREATE INDEX IF NOT EXISTS ix_renames_target ON renames(target COLLATE NOCASE,status);"
                cmd.ExecuteNonQuery()
            End Using
        End Sub
        Private Shared Function Pack(values As Single()) As Byte()
            Dim bytes(values.Length * 4 - 1) As Byte
            Global.System.Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length)
            Return bytes
        End Function
        Private Shared Function Unpack(bytes As Byte(), count As Integer) As Single()
            If bytes.Length <> count * 4 Then Throw New InvalidDataException("Invalid cached vector.")
            Dim values(count - 1) As Single
            Global.System.Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length)
            Return values
        End Function
        ''' <summary>Returns cached features only when the model and current file metadata match.</summary>
        ''' <param name="filePath">Image path.</param>
        ''' <param name="model">Feature extraction cache identifier.</param>
        ''' <returns>Cached features, or Nothing if the entry is missing or stale.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function Read(filePath As String, model As String) As ImageFeatures
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            ArgumentException.ThrowIfNullOrWhiteSpace(model)
            Dim info As New FileInfo(filePath)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "SELECT bytes,ticks,width,height,cls,mean,regions FROM features WHERE path=$p AND model=$m AND bytes=$b AND ticks=$t"
                cmd.Parameters.AddWithValue("$p", filePath)
                cmd.Parameters.AddWithValue("$m", model)
                cmd.Parameters.AddWithValue("$b", info.Length)
                cmd.Parameters.AddWithValue("$t", info.LastWriteTimeUtc.Ticks)
                Using reader As SqliteDataReader = cmd.ExecuteReader()
                    If Not reader.Read() Then Return Nothing
                    Dim d As Integer = ImageFeatures.Dimensions, g As Integer = ImageFeatures.GridSize
                    Return New ImageFeatures With {.FilePath = filePath, .Length = reader.GetInt64(0), .ModifiedTicks = reader.GetInt64(1), .Width = reader.GetInt32(2), .Height = reader.GetInt32(3), .GlobalVector = Unpack(DirectCast(reader(4), Byte()), d), .MeanVector = Unpack(DirectCast(reader(5), Byte()), d), .Regions = Unpack(DirectCast(reader(6), Byte()), g * g * d)}
                End Using
            End Using
        End Function
        ''' <summary>Inserts or replaces the cached features of an image.</summary>
        ''' <param name="item">Image features and metadata.</param>
        ''' <param name="model">Feature extraction cache identifier.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Sub Save(item As ImageFeatures, model As String)
            ArgumentNullException.ThrowIfNull(item)
            ArgumentException.ThrowIfNullOrWhiteSpace(model)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "INSERT OR REPLACE INTO features VALUES($p,$m,$b,$t,$w,$h,$c,$a,$r)"
                With cmd.Parameters
                    .AddWithValue("$p", item.FilePath)
                    .AddWithValue("$m", model)
                    .AddWithValue("$b", item.Length)
                    .AddWithValue("$t", item.ModifiedTicks)
                    .AddWithValue("$w", item.Width)
                    .AddWithValue("$h", item.Height)
                    .AddWithValue("$c", Pack(item.GlobalVector))
                    .AddWithValue("$a", Pack(item.MeanVector))
                    .AddWithValue("$r", Pack(item.Regions))
                End With
                cmd.ExecuteNonQuery()
            End Using
        End Sub
        ''' <summary>Records a pending rename before the filesystem operation starts.</summary>
        ''' <param name="source">Current unidentified image path.</param>
        ''' <param name="target">Proposed unidentified image path.</param>
        ''' <param name="original">Associated original image path.</param>
        ''' <param name="sha">Versioned file hash retained in the legacy sha column.</param>
        ''' <returns>Identifier of the pending journal entry.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function BeginRename(source As String, target As String, original As String, sha As String) As Long
            ArgumentException.ThrowIfNullOrWhiteSpace(source)
            ArgumentException.ThrowIfNullOrWhiteSpace(target)
            ArgumentException.ThrowIfNullOrWhiteSpace(original)
            ArgumentException.ThrowIfNullOrWhiteSpace(sha)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "INSERT INTO renames(source,target,original,sha,status,utc) VALUES($s,$t,$o,$h,'pending',$u); SELECT last_insert_rowid();"
                cmd.Parameters.AddWithValue("$s", source)
                cmd.Parameters.AddWithValue("$t", target)
                cmd.Parameters.AddWithValue("$o", original)
                cmd.Parameters.AddWithValue("$h", sha)
                cmd.Parameters.AddWithValue("$u", Date.UtcNow.ToString("O"))
                Return Convert.ToInt64(cmd.ExecuteScalar())
            End Using
        End Function
        ''' <summary>Records a manually confirmed filename without creating a pending filesystem operation.</summary>
        ''' <param name="filePath">Unidentified image path that will be kept.</param>
        ''' <param name="original">Associated original image path.</param>
        ''' <param name="sha">Versioned file hash.</param>
        ''' <returns>Identifier of the verified journal entry.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function RecordVerifiedName(filePath As String, original As String, sha As String) As Long
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            ArgumentException.ThrowIfNullOrWhiteSpace(original)
            ArgumentException.ThrowIfNullOrWhiteSpace(sha)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "INSERT INTO renames(source,target,original,sha,status,utc) VALUES($p,$p,$o,$h,'verified',$u); SELECT last_insert_rowid();"
                cmd.Parameters.AddWithValue("$p", filePath)
                cmd.Parameters.AddWithValue("$o", original)
                cmd.Parameters.AddWithValue("$h", sha)
                cmd.Parameters.AddWithValue("$u", Date.UtcNow.ToString("O"))
                Return Convert.ToInt64(cmd.ExecuteScalar())
            End Using
        End Function

        ' Keep the original SQLite column name for existing databases.
        ''' <summary>Replaces a verified legacy hash without changing the rename status.</summary>
        ''' <param name="id">Journal entry identifier.</param>
        ''' <param name="previousHash">Expected old hash.</param>
        ''' <param name="currentHash">Verified replacement hash.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Friend Sub UpgradeHash(id As Long, previousHash As String, currentHash As String)
            ArgumentException.ThrowIfNullOrWhiteSpace(previousHash)
            ArgumentException.ThrowIfNullOrWhiteSpace(currentHash)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "UPDATE renames SET sha=$new WHERE id=$i AND sha=$old AND status IN ('completed','verified')"
                cmd.Parameters.AddWithValue("$new", currentHash)
                cmd.Parameters.AddWithValue("$i", id)
                cmd.Parameters.AddWithValue("$old", previousHash)
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        ''' <summary>Updates the status of an existing rename journal entry.</summary>
        ''' <param name="id">Journal entry identifier.</param>
        ''' <param name="status">New journal status.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Sub SetStatus(id As Long, status As String)
            ArgumentException.ThrowIfNullOrWhiteSpace(status)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                cmd.CommandText = "UPDATE renames SET status=$s WHERE id=$i"
                cmd.Parameters.AddWithValue("$s", status)
                cmd.Parameters.AddWithValue("$i", id)
                cmd.ExecuteNonQuery()
            End Using
        End Sub
        ''' <summary>Reads journal entries with the requested status, newest first.</summary>
        ''' <param name="status">Journal status to filter.</param>
        ''' <param name="target">Optional target path; Nothing selects all targets.</param>
        ''' <returns>Matching rename records.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Function ReadRenames(status As String, Optional target As String = Nothing) As List(Of RenameRecord)
            ArgumentException.ThrowIfNullOrWhiteSpace(status)
            Dim result As New List(Of RenameRecord)
            Using cmd As SqliteCommand = Me.db.CreateCommand()
                If target Is Nothing Then
                    cmd.CommandText = "SELECT id,source,target,original,sha,status FROM renames WHERE status=$s ORDER BY id DESC"
                Else
                    cmd.CommandText = "SELECT id,source,target,original,sha,status FROM renames WHERE status=$s AND target=$t COLLATE NOCASE ORDER BY id DESC"
                    cmd.Parameters.AddWithValue("$t", target)
                End If
                cmd.Parameters.AddWithValue("$s", status)
                Using reader As SqliteDataReader = cmd.ExecuteReader()
                    While reader.Read()
                        result.Add(New RenameRecord With {.Id = reader.GetInt64(0), .Source = reader.GetString(1), .Target = reader.GetString(2), .Original = reader.GetString(3), .Sha = reader.GetString(4), .Status = reader.GetString(5)})
                    End While
                End Using
            End Using
            Return result
        End Function
        ''' <summary>Closes and disposes the owned SQLite connection.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            Me.db.Dispose()
        End Sub
    End Class
    ''' <summary>Represents the persisted paths, content hash and status of a rename operation.</summary>
    Public NotInheritable Class RenameRecord
        ''' <summary>Initializes an empty RenameRecord instance.</summary>
        Public Sub New()
        End Sub

        ''' <summary>Gets or sets the unique journal entry identifier.</summary>
        Public Property Id As Long
        ''' <summary>Gets or sets the filename before renaming.</summary>
        Public Property Source As String = ""
        ''' <summary>Gets or sets the filename after renaming.</summary>
        Public Property Target As String = ""
        ''' <summary>Gets or sets the associated original image path.</summary>
        Public Property Original As String = ""
        ''' <summary>Gets or sets the stored versioned content hash; the name is retained for compatibility.</summary>
        Public Property Sha As String = ""
        ''' <summary>Gets or sets the journal operation status.</summary>
        Public Property Status As String = ""
    End Class
End Namespace
