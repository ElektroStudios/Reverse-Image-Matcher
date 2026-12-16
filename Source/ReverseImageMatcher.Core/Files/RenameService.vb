Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports System.IO.Hashing
Imports System.Security.Cryptography
Imports System.Globalization
Imports ReverseImageMatcher.Core.Models
Imports ReverseImageMatcher.Core.Storage

Namespace Files
    ''' <summary>Plans, journals, verifies and reverses image filename changes within a collection.</summary>
    Public NotInheritable Class RenameService
        ''' <summary>Persisted status for a filename-preserving confirmation.</summary>
        Private Const StatusVerified As String = "verified"
        ''' <summary>Persisted status for a completed rename.</summary>
        Private Const StatusCompleted As String = "completed"
        ''' <summary>Persisted status for a withdrawn acceptance.</summary>
        Private Const StatusUndone As String = "undone"
        Private ReadOnly store As FeatureStore
        Private ReadOnly originalsRoot As String
        Private ReadOnly generatedRoot As String
        ''' <summary>Initializes a rename service for two non-overlapping image directories.</summary>
        ''' <param name="store">Persistent feature and rename journal store.</param>
        ''' <param name="originalsRoot">Root directory of original images.</param>
        ''' <param name="generatedRoot">Root directory of unidentified images.</param>
        ''' <exception cref="ArgumentNullException">A required argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A directory argument is empty or whitespace.</exception>
        Public Sub New(store As FeatureStore, originalsRoot As String, generatedRoot As String)
            ArgumentNullException.ThrowIfNull(store)
            ArgumentException.ThrowIfNullOrWhiteSpace(originalsRoot)
            ArgumentException.ThrowIfNullOrWhiteSpace(generatedRoot)
            ImageFiles.ValidateRoots(originalsRoot, generatedRoot)
            Me.store = store
            Me.originalsRoot = ImageFiles.Root(originalsRoot)
            Me.generatedRoot = ImageFiles.Root(generatedRoot)
        End Sub
        ''' <summary>Determines whether the unidentified filename already uses the exact original stem and a positive numeric suffix.</summary>
        ''' <param name="source">Unidentified image path.</param>
        ''' <param name="original">Original reference image path.</param>
        ''' <returns>True when the filename already follows the numbered naming convention.</returns>
        ''' <exception cref="ArgumentNullException">A path is Nothing.</exception>
        ''' <exception cref="ArgumentException">A path is empty or whitespace.</exception>
        Public Shared Function HasMatchingName(source As String, original As String) As Boolean
            ArgumentException.ThrowIfNullOrWhiteSpace(source)
            ArgumentException.ThrowIfNullOrWhiteSpace(original)
            Dim stem As String = Path.GetFileNameWithoutExtension(source)
            Dim prefix As String = Path.GetFileNameWithoutExtension(original) & "-"
            Return HasPositiveNumericSuffix(stem, prefix)
        End Function

        Private Shared Function HasPositiveNumericSuffix(stem As String, prefix As String) As Boolean
            If Not stem.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) OrElse stem.Length = prefix.Length Then Return False
            Dim hasNonZeroDigit As Boolean = False
            For i As Integer = prefix.Length To stem.Length - 1
                Dim digit As Char = stem(i)
                If digit < "0"c OrElse digit > "9"c Then Return False
                If digit <> "0"c Then hasNonZeroDigit = True
            Next
            Return hasNonZeroDigit
        End Function

        ''' <summary>Returns the existing compliant filename or the next available numbered path.</summary>
        ''' <param name="source">Unidentified image path.</param>
        ''' <param name="original">Original reference image path.</param>
        ''' <returns>A proposed path; the filesystem is not modified.</returns>
        ''' <exception cref="ArgumentNullException">A path is Nothing.</exception>
        ''' <exception cref="ArgumentException">A path is empty or whitespace.</exception>
        ''' <exception cref="IOException">The numeric suffix exceeds the supported range.</exception>
        Public Shared Function NextName(source As String, original As String) As String
            ArgumentException.ThrowIfNullOrWhiteSpace(source)
            ArgumentException.ThrowIfNullOrWhiteSpace(original)
            If HasMatchingName(source, original) Then Return source
            Dim folder As String = Path.GetDirectoryName(Path.GetFullPath(source))
            Dim stem As String = Path.GetFileNameWithoutExtension(original)
            Dim extension As String = Path.GetExtension(source)
            Dim prefix As String = stem & "-"
            Dim max As Long = 0
            ' UI callers run this filesystem enumeration on a worker thread.
            Dim entries As IEnumerable(Of String) = Directory.EnumerateFileSystemEntries(folder)
            For Each entry As String In entries
#If DEBUG Then
                Threading.Thread.CurrentThread.Join(0) ' Pumps pending messages to prevent ContextSwitchDeadlock during long-running file system enumerations.
#End If
                Dim name As String = Path.GetFileNameWithoutExtension(entry)
                If Not HasPositiveNumericSuffix(name, prefix) Then Continue For
                Dim number As Long
                If Not Long.TryParse(name.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, number) Then
                    Throw New IOException("An existing filename has a numeric suffix outside the supported range: " & entry)
                End If
                max = Math.Max(max, number)
            Next
            Dim target As String
            Do
                If max = Long.MaxValue Then Throw New IOException("No further numeric suffix is available for: " & stem)
                max += 1
                target = Path.Combine(folder, prefix & max.ToString(CultureInfo.InvariantCulture) & extension)
            Loop While File.Exists(target) OrElse Directory.Exists(target)
            Return target
        End Function

        ''' <summary>Computes the prefixed XXH3-128 fingerprint of a file.</summary>
        ''' <param name="filePath">File to read.</param>
        ''' <returns>Algorithm prefix followed by 32 hexadecimal characters.</returns>
        ''' <exception cref="ArgumentNullException">The path is Nothing.</exception>
        ''' <exception cref="ArgumentException">The path is empty or whitespace.</exception>
        Public Shared Function Hash(filePath As String) As String
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            Dim algorithm As New XxHash128()
            Using stream As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan)
                algorithm.Append(stream)
            End Using
            Return "xxh128:" & Convert.ToHexString(algorithm.GetCurrentHash())
        End Function

        ' Legacy journal entries contain an unprefixed 64-digit SHA-256 hash.
        ' Verify their original digest before trusting or upgrading them.
        Private Shared Function IsLegacyHash(expected As String) As Boolean
            If expected Is Nothing OrElse expected.Length <> 64 Then Return False
            For Each digit As Char In expected
                If Not Uri.IsHexDigit(digit) Then Return False
            Next
            Return True
        End Function

        Private Shared Function LegacyHash(filePath As String) As String
            Using stream As FileStream = File.OpenRead(filePath)
                Return Convert.ToHexString(SHA256.HashData(stream))
            End Using
        End Function

        Private Shared Function ReadLegacyAndCurrent(filePath As String, ByRef currentHash As String) As String
            Dim algorithm As New XxHash128()
            Using stream As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan),
                  legacyAlgorithm As IncrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256)
                Dim readBuffer(65535) As Byte
                Dim count As Integer = stream.Read(readBuffer, 0, readBuffer.Length)
                While count > 0
                    legacyAlgorithm.AppendData(readBuffer, 0, count)
                    If count = readBuffer.Length Then
                        algorithm.Append(readBuffer)
                    Else
                        Dim tail(count - 1) As Byte
                        Global.System.Buffer.BlockCopy(readBuffer, 0, tail, 0, count)
                        algorithm.Append(tail)
                    End If
                    count = stream.Read(readBuffer, 0, readBuffer.Length)
                End While
                currentHash = "xxh128:" & Convert.ToHexString(algorithm.GetCurrentHash())
                Return Convert.ToHexString(legacyAlgorithm.GetHashAndReset())
            End Using
        End Function

        Private Shared Function MatchesHash(filePath As String, expected As String) As Boolean
            If IsLegacyHash(expected) Then Return String.Equals(LegacyHash(filePath), expected, StringComparison.OrdinalIgnoreCase)
            Return String.Equals(Hash(filePath), expected, StringComparison.Ordinal)
        End Function
        Private Sub CheckGenerated(filePath As String)
            If Not ImageFiles.Inside(filePath, Me.generatedRoot) OrElse ImageFiles.Inside(filePath, Me.originalsRoot) Then Throw New IOException("Unsafe rename path.")
            ImageFiles.CheckNoReparse(filePath)
        End Sub
        Private Shared Sub CheckStamp(item As ImageFeatures)
            Dim info As New FileInfo(item.FilePath)
            If Not info.Exists OrElse info.Length <> item.Length OrElse info.LastWriteTimeUtc.Ticks <> item.ModifiedTicks Then Throw New IOException("File changed since matching: " & item.FilePath)
        End Sub
        ''' <summary>Accepts a match and returns the resulting unidentified image path.</summary>
        ''' <param name="query">Unidentified image features and file stamp.</param>
        ''' <param name="original">Original reference image features and file stamp.</param>
        ''' <returns>The resulting file path.</returns>
        Public Function Accept(query As ImageFeatures, original As ImageFeatures) As String
            Return Me.AcceptRecord(query, original).Target
        End Function

        ''' <summary>Renames the image or confirms its existing name, returning the completed or verified journal entry.</summary>
        ''' <param name="query">Unidentified image features and file stamp.</param>
        ''' <param name="original">Original reference image features and file stamp.</param>
        ''' <returns>The completed or verified journal entry.</returns>
        ''' <exception cref="ArgumentNullException">Either feature record is Nothing.</exception>
        ''' <exception cref="IOException">An image path is unsafe, a file changed, or a rename failed.</exception>
        Public Function AcceptRecord(query As ImageFeatures, original As ImageFeatures) As RenameRecord
            ArgumentNullException.ThrowIfNull(query)
            ArgumentNullException.ThrowIfNull(original)
            Me.CheckGenerated(query.FilePath)
            If Not ImageFiles.Inside(original.FilePath, Me.originalsRoot) Then Throw New IOException("Invalid original path.")
            ImageFiles.CheckNoReparse(original.FilePath)
            CheckStamp(query)
            CheckStamp(original)
            Dim sha As String = Hash(query.FilePath)
            Dim target As String = NextName(query.FilePath, original.FilePath)
            If HasMatchingName(query.FilePath, original.FilePath) Then
                ' A manual confirmation is persistent and reversible without a filesystem move.
                Dim verifiedId As Long = Me.store.RecordVerifiedName(query.FilePath, original.FilePath, sha)
                Return New RenameRecord With {.Id = verifiedId, .Source = query.FilePath, .Target = query.FilePath, .Original = original.FilePath, .Sha = sha, .Status = StatusVerified}
            End If
            Me.CheckGenerated(target)
            Dim id As Long = Me.store.BeginRename(query.FilePath, target, original.FilePath, sha)
            ' No overwrite. Pending journal survives a crash between Move and SetStatus.
            Try
                File.Move(query.FilePath, target, False)
            Catch
                If File.Exists(query.FilePath) AndAlso Hash(query.FilePath) = sha Then Me.store.SetStatus(id, "aborted")
                Throw
            End Try
            Me.store.SetStatus(id, StatusCompleted)
            Return New RenameRecord With {.Id = id, .Source = query.FilePath, .Target = target, .Original = original.FilePath, .Sha = sha, .Status = StatusCompleted}
        End Function
        ''' <summary>Checks the persisted acceptance records and upgrades a verified legacy hash when necessary.</summary>
        ''' <param name="filePath">Unidentified image path.</param>
        ''' <returns>True when a recorded acceptance matches the current file content.</returns>
        ''' <exception cref="ArgumentNullException">The path is Nothing.</exception>
        ''' <exception cref="ArgumentException">The path is empty or whitespace.</exception>
        Public Function AlreadyAccepted(filePath As String) As Boolean
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            Dim currentHash As String = Nothing
            Dim legacy As String = Nothing
            Dim statuses As String() = {StatusCompleted, StatusVerified}
            For Each status As String In statuses
                For Each record As RenameRecord In Me.store.ReadRenames(status, filePath)
                    If Me.MatchesAcceptance(record, filePath, currentHash, legacy) Then Return True
                Next
            Next
            Return False
        End Function

        ''' <summary>Compares a journal entry to the file, reusing digests and upgrading legacy hashes when verified.</summary>
        ''' <param name="record">Persisted acceptance.</param>
        ''' <param name="filePath">File whose identity is being checked.</param>
        ''' <param name="currentHash">Cached XXH3-128 digest, computed if needed.</param>
        ''' <param name="legacy">Cached SHA-256 digest, computed only for legacy entries.</param>
        ''' <returns>Whether the journal entry matches the file content.</returns>
        Private Function MatchesAcceptance(record As RenameRecord, filePath As String, ByRef currentHash As String, ByRef legacy As String) As Boolean
            If IsLegacyHash(record.Sha) Then
                If legacy Is Nothing Then legacy = ReadLegacyAndCurrent(filePath, currentHash)
                If Not String.Equals(record.Sha, legacy, StringComparison.OrdinalIgnoreCase) Then Return False
                Me.store.UpgradeHash(record.Id, record.Sha, currentHash)
                Return True
            End If
            If currentHash Is Nothing Then currentHash = Hash(filePath)
            Return String.Equals(record.Sha, currentHash, StringComparison.Ordinal)
        End Function
        ''' <summary>Reconciles incomplete journal entries against the current filesystem state.</summary>
        ''' <returns>Warnings for operations which cannot be reconciled safely.</returns>
        Public Function Recover() As List(Of String)
            Dim warnings As New List(Of String)
            Dim states As String() = {"pending", "undo_pending"}
            For Each state As String In states
                For Each record As RenameRecord In Me.store.ReadRenames(state)
                    If Not ImageFiles.Inside(record.Source, Me.generatedRoot) OrElse Not ImageFiles.Inside(record.Target, Me.generatedRoot) Then Continue For
                    Try
                        Me.RecoverRecord(record, state, warnings)
                    Catch ex As Exception
                        warnings.Add(ex.Message)
                    End Try
                Next
            Next
            Return warnings
        End Function
        ''' <summary>Reconciles one incomplete journal entry with the filesystem.</summary>
        ''' <param name="record">Incomplete journal entry.</param>
        ''' <param name="state">Status under recovery.</param>
        ''' <param name="warnings">Collection receiving unresolved-entry diagnostics.</param>
        Private Sub RecoverRecord(record As RenameRecord, state As String, warnings As List(Of String))
            Me.CheckGenerated(record.Source)
            Me.CheckGenerated(record.Target)
            Dim sourceExists As Boolean = File.Exists(record.Source)
            Dim targetExists As Boolean = File.Exists(record.Target)
            If sourceExists AndAlso Not targetExists AndAlso MatchesHash(record.Source, record.Sha) Then
                Me.store.SetStatus(record.Id, If(state = "pending", "aborted", StatusUndone))
            ElseIf targetExists AndAlso Not sourceExists AndAlso MatchesHash(record.Target, record.Sha) Then
                Me.store.SetStatus(record.Id, StatusCompleted)
            Else
                warnings.Add("Unresolved journal entry " & record.Id.ToString() & ": " & record.Source & " -> " & record.Target)
            End If
        End Sub

        Private Function FindLastAcceptance() As RenameRecord
            Dim renamed As RenameRecord = Me.store.ReadRenames(StatusCompleted).Find(AddressOf Me.IsCollectionRename)
            Dim verified As RenameRecord = Me.store.ReadRenames(StatusVerified).Find(AddressOf Me.IsCollectionRename)
            If renamed Is Nothing Then Return verified
            If verified Is Nothing Then Return renamed
            Return If(verified.Id > renamed.Id, verified, renamed)
        End Function

        ''' <summary>Indicates whether an explicitly withdrawn confirmation must be reviewed despite its matching filename.</summary>
        ''' <param name="filePath">Path of the unidentified image.</param>
        ''' <returns>True when a withdrawn confirmation still refers to the same image content.</returns>
        ''' <exception cref="ArgumentNullException">The path is Nothing.</exception>
        ''' <exception cref="ArgumentException">The path is empty or whitespace.</exception>
        Public Function RequiresNameReview(filePath As String) As Boolean
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            For Each record As RenameRecord In Me.store.ReadRenames(StatusUndone, filePath)
                If String.Equals(record.Source, record.Target, StringComparison.OrdinalIgnoreCase) AndAlso
                    Me.IsCollectionRename(record) Then
                    Me.CheckGenerated(filePath)
                    If MatchesHash(filePath, record.Sha) Then Return True
                End If
            Next
            Return False
        End Function

        Private Function IsCollectionRename(record As RenameRecord) As Boolean
            Return ImageFiles.Inside(record.Target, Me.generatedRoot) AndAlso ImageFiles.Inside(record.Source, Me.generatedRoot) AndAlso
                Not ImageFiles.Inside(record.Source, Me.originalsRoot) AndAlso Not ImageFiles.Inside(record.Target, Me.originalsRoot)
        End Function

        Private Function HasPendingRename() As Boolean
            Return Me.store.ReadRenames("pending").Exists(AddressOf Me.IsCollectionRename) OrElse
                Me.store.ReadRenames("undo_pending").Exists(AddressOf Me.IsCollectionRename)
        End Function

        ''' <summary>Indicates whether the most recent accepted match in this collection is eligible for undo. The actual operation also verifies the file hash.</summary>
        Public Function CanUndoLast() As Boolean
            If Me.HasPendingRename() Then Return False
            Dim record As RenameRecord = Me.FindLastAcceptance()
            If record Is Nothing Then Return False
            Return Me.CanUndoRecord(record)
        End Function

        ''' <summary>Checks whether the supplied session-owned rename is still eligible for undo.</summary>
        ''' <param name="record">Session-owned rename entry, or Nothing.</param>
        ''' <returns>True when the exact journal entry remains eligible for undo.</returns>
        Public Function CanUndoRecord(record As RenameRecord) As Boolean
            If record Is Nothing OrElse Not Me.IsCollectionRename(record) OrElse Me.HasPendingRename() Then Return False
            Dim current As RenameRecord = Me.FindExactAcceptance(record)
            If current Is Nothing OrElse Not File.Exists(current.Target) Then Return False
            Return If(String.Equals(current.Status, StatusVerified, StringComparison.Ordinal),
                String.Equals(current.Source, current.Target, StringComparison.OrdinalIgnoreCase),
                Not File.Exists(current.Source) AndAlso Not Directory.Exists(current.Source))
        End Function

        Private Function FindExactAcceptance(expected As RenameRecord) As RenameRecord
            If Not String.Equals(expected.Status, StatusCompleted, StringComparison.Ordinal) AndAlso Not String.Equals(expected.Status, StatusVerified, StringComparison.Ordinal) Then Return Nothing
            Return Me.store.ReadRenames(expected.Status, expected.Target).Find(
                Function(row As RenameRecord) row.Id = expected.Id AndAlso String.Equals(row.Source, expected.Source, StringComparison.OrdinalIgnoreCase) AndAlso
                    String.Equals(row.Target, expected.Target, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(row.Sha, expected.Sha, StringComparison.Ordinal))
        End Function

        ''' <summary>Undoes the last accepted match in this collection.</summary>
        ''' <returns>The restored path, or Nothing if no rename exists.</returns>
        ''' <exception cref="IOException">An unresolved journal entry prevents undo.</exception>
        Public Function UndoLast() As String
            If Me.HasPendingRename() Then Throw New IOException("Unresolved rename journal entries. Scan the collection to recover them before undoing a rename.")
            Dim record As RenameRecord = Me.FindLastAcceptance()
            If record Is Nothing Then Return Nothing
            Return Me.UndoRecord(record)
        End Function

        ''' <summary>Undoes the exact supplied acceptance after validating its journal entry, paths and hash.</summary>
        ''' <param name="expected">Exact accepted match to undo.</param>
        ''' <returns>The restored unidentified image path.</returns>
        ''' <exception cref="ArgumentNullException">The record is Nothing.</exception>
        ''' <exception cref="IOException">The operation is unsafe, unavailable, or the file changed.</exception>
        Public Function UndoRecord(expected As RenameRecord) As String
            ArgumentNullException.ThrowIfNull(expected)
            If Me.HasPendingRename() Then Throw New IOException("Unresolved rename journal entries. Recover them before undoing a rename.")
            If Not Me.IsCollectionRename(expected) Then Throw New IOException("Unsafe undo paths.")
            Dim record As RenameRecord = Me.FindExactAcceptance(expected)
            If record Is Nothing Then Throw New IOException("The selected acceptance is no longer available for undo.")
            Me.CheckGenerated(record.Source)
            Me.CheckGenerated(record.Target)
            If String.Equals(record.Status, StatusVerified, StringComparison.Ordinal) Then Return Me.UndoVerification(record)
            If File.Exists(record.Source) OrElse Directory.Exists(record.Source) Then Throw New IOException("Previous filename is occupied; cannot undo.")
            If Not File.Exists(record.Target) OrElse Not MatchesHash(record.Target, record.Sha) Then Throw New IOException("Renamed file is missing or changed; cannot undo.")
            Me.store.SetStatus(record.Id, "undo_pending")
            Try
                File.Move(record.Target, record.Source, False)
            Catch
                If File.Exists(record.Target) AndAlso MatchesHash(record.Target, record.Sha) Then Me.store.SetStatus(record.Id, StatusCompleted)
                Throw
            End Try
            Me.store.SetStatus(record.Id, StatusUndone)
            Return record.Source
        End Function
        ''' <summary>Withdraws an exact verified acceptance without moving the file.</summary>
        ''' <param name="record">Previously verified journal entry.</param>
        ''' <returns>The unchanged file path.</returns>
        ''' <exception cref="IOException">The confirmation paths or file contents are no longer valid.</exception>
        Private Function UndoVerification(record As RenameRecord) As String
            If Not String.Equals(record.Source, record.Target, StringComparison.OrdinalIgnoreCase) Then Throw New IOException("Invalid confirmation paths.")
            If Not File.Exists(record.Target) OrElse Not MatchesHash(record.Target, record.Sha) Then Throw New IOException("Confirmed file is missing or changed; cannot undo.")
            Me.store.SetStatus(record.Id, StatusUndone)
            Return record.Source
        End Function
    End Class
End Namespace
