Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports System.Threading
Imports ReverseImageMatcher.Core.Files
Imports ReverseImageMatcher.Core.Imaging
Imports ReverseImageMatcher.Core.Matching
Imports ReverseImageMatcher.Core.Models
Imports ReverseImageMatcher.Core.Storage
Imports SkiaSharp
Imports Xunit

''' <summary>Exercises the feature cache, matching engine and file journal.</summary>
Public NotInheritable Class MatcherTests
    ''' <summary>Initializes a test fixture.</summary>
    Public Sub New()
    End Sub

    Private Shared Function Fake(filePath As String, axis As Integer) As ImageFeatures
        Dim d As Integer = ImageFeatures.Dimensions, g As Integer = ImageFeatures.GridSize
        Dim vector(d - 1) As Single, regions(d * g * g - 1) As Single
        vector(axis) = 1
        For i As Integer = 0 To g * g - 1
            regions(i * d + axis) = 1
        Next
        Return New ImageFeatures With {.FilePath = filePath, .Width = 1920, .Height = 1080, .GlobalVector = vector, .MeanVector = DirectCast(vector.Clone(), Single()), .Regions = regions}
    End Function
    ''' <summary>Verifies that public APIs reject invalid arguments before processing.</summary>
    <Fact>
    Public Sub PublicApisRejectInvalidArguments()
        Dim query As ImageFeatures = Fake("query", 0)
        Dim originals As ImageFeatures() = {Fake("original", 0)}
        Assert.Throws(Of ArgumentNullException)(Sub() ImageMatcher.Find(Nothing, originals, 1, CancellationToken.None))
        Assert.Throws(Of ArgumentNullException)(Sub() ImageMatcher.Find(query, Nothing, 1, CancellationToken.None))
        Assert.Throws(Of ArgumentOutOfRangeException)(Sub() ImageMatcher.Find(query, originals, 0, CancellationToken.None))
        Assert.Throws(Of ArgumentNullException)(Sub() ImageFiles.Root(Nothing))
        Assert.Throws(Of ArgumentException)(Sub() ImageFiles.Enumerate(" ", True, CancellationToken.None))
        Assert.Throws(Of ArgumentNullException)(Sub() Dot(Nothing, New Single() {1.0F}))
        Assert.Throws(Of ArgumentException)(Sub() Dot(New Single() {1.0F}, New Single() {1.0F}, Integer.MaxValue, 0, 1))
    End Sub

    ''' <summary>Verifies that the correct visual candidate receives the highest score.</summary>
    <Fact>
    Public Sub SimilarityRanksCorrectCandidate()
        Dim query As ImageFeatures = Fake("query", 0), good As ImageFeatures = Fake("good", 0), bad As ImageFeatures = Fake("bad", 1)
        Dim result As List(Of MatchCandidate) = ImageMatcher.Find(query, New ImageFeatures() {bad, good}, ImageMatcher.DefaultCandidates, CancellationToken.None)
        Assert.Equal("good", result(0).Original.FilePath)
        Assert.InRange(result(0).Score, 0.999F, 1.001F)
        Assert.Equal(0.0F, result(1).Score)
    End Sub
    ''' <summary>Checks candidate-count limits and cancellation.</summary>
    <Fact>
    Public Sub TopKAndCancellation()
        Dim query As ImageFeatures = Fake("query", 0)
        Dim result As List(Of MatchCandidate) = ImageMatcher.Find(query, New ImageFeatures() {Fake("bad", 1), Fake("good", 0)}, 1, CancellationToken.None)
        Assert.Single(result)
        Assert.Equal("good", result(0).Original.FilePath)
        Using cts As New CancellationTokenSource()
            cts.Cancel()
            Assert.Throws(Of OperationCanceledException)(Sub() ImageMatcher.Find(query, New ImageFeatures() {Fake("good", 0)}, ImageMatcher.DefaultCandidates, cts.Token))
        End Using
    End Sub
    ''' <summary>Checks recursive and nonrecursive image enumeration and cancellation.</summary>
    <Fact>
    Public Sub EnumerationCanIncludeOrExcludeSubfolders()
        WithTemp(Sub(root As String)
                     Dim nested As String = Directory.CreateDirectory(Path.Combine(root, "nested", "deeper")).FullName
                     Dim top As String = Path.Combine(root, "top.PNG")
                     Dim child As String = Path.Combine(nested, "child.jpg")
                     File.WriteAllText(top, "placeholder")
                     File.WriteAllText(child, "placeholder")
                     File.WriteAllText(Path.Combine(nested, "ignored.txt"), "not an image")
                     Assert.Equal(New String() {top}, ImageFiles.Enumerate(root, False, CancellationToken.None))
                     Assert.Equal(New String() {child, top}, ImageFiles.Enumerate(root, True, CancellationToken.None))
                     Using cts As New CancellationTokenSource()
                         cts.Cancel()
                         Assert.Throws(Of OperationCanceledException)(Sub() ImageFiles.Enumerate(root, False, cts.Token))
                     End Using
                 End Sub)
    End Sub

    ''' <summary>Checks exact case-insensitive original stems and positive numeric suffixes.</summary>
    ''' <param name="original">Original image filename.</param>
    ''' <param name="generated">Generated image filename.</param>
    ''' <param name="expected">Expected naming-rule result.</param>
    <Theory>
    <InlineData("1389578.png", "1389578-1.jpg", True)>
    <InlineData("Fiora.jpg", "FIORA-23.webp", True)>
    <InlineData("a.b[2].png", "A.B[2]-007.jpg", True)>
    <InlineData("source-1.png", "source-1-2.png", True)>
    <InlineData("source.png", "source-1-2.png", False)>
    <InlineData("source.png", "source-other-1.png", False)>
    <InlineData("source.png", "source-0.png", False)>
    <InlineData("source.png", "source-1extra.png", False)>
    <InlineData("source.png", "source.png", False)>
    <InlineData("source.png", "source-.png", False)>
    Public Sub MatchingNameRequiresExactStemAndPositiveNumber(original As String, generated As String, expected As Boolean)
        Assert.Equal(expected, RenameService.HasMatchingName(generated, original))
    End Sub

    ''' <summary>Checks numeric suffix allocation across extensions and overflow handling.</summary>
    <Fact>
    Public Sub NextNameUsesExactCaseInsensitiveStemAndAllExtensions()
        WithTemp(Sub(root As String)
                     Dim original As String = Path.Combine(root, "a.b[2].png")
                     Dim source As String = Path.Combine(root, "fresh.jpg")
                     File.WriteAllText(original, "original")
                     File.WriteAllText(source, "generated")
                     File.WriteAllText(Path.Combine(root, "A.B[2]-007.webp"), "existing")
                     File.WriteAllText(Path.Combine(root, "a.b[2]-99-extra.png"), "unrelated")
                     File.WriteAllText(Path.Combine(root, "a.b[2]-1-100.png"), "unrelated")
                     Assert.Equal(Path.Combine(root, "a.b[2]-8.jpg"), RenameService.NextName(source, original))
                     File.WriteAllText(Path.Combine(root, "a.b[2]-9223372036854775807.png"), "limit")
                     Assert.Throws(Of IOException)(Sub() RenameService.NextName(source, original))
                 End Sub)
    End Sub

    ''' <summary>Checks idempotent naming and the distinction between confirmation and actual renaming.</summary>
    <Fact>
    Public Sub ExistingNumberedNameIsNeverRenamedAndManualConfirmationIsUndoable()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim original As String = Path.Combine(originals, "1389578.png")
                     Dim numbered As String = Path.Combine(generated, "1389578-1.jpg")
                     Dim fresh As String = Path.Combine(generated, "unrelated-name.png")
                     Dim db As String = Path.Combine(root, "index.sqlite3")
                     File.WriteAllText(original, "original")
                     File.WriteAllText(numbered, "previously renamed")
                     File.WriteAllText(fresh, "new generated image")
                     Assert.Equal(numbered, RenameService.NextName(numbered, original))
                     Using store As New FeatureStore(db)
                         Dim renamer As New RenameService(store, originals, generated)
                         Assert.False(renamer.AlreadyAccepted(numbered))
                         Dim verified As RenameRecord = renamer.AcceptRecord(Stamp(numbered), Stamp(original))
                         Assert.Equal("verified", verified.Status)
                         Assert.Equal(numbered, verified.Target)
                         Assert.Equal(numbered, verified.Source)
                         Assert.Equal("previously renamed", File.ReadAllText(numbered))
                         Assert.False(File.Exists(Path.Combine(generated, "1389578-2.jpg")))
                         Assert.True(renamer.AlreadyAccepted(numbered))
                         Assert.True(renamer.CanUndoLast())
                         Assert.True(renamer.CanUndoRecord(verified))
                         Assert.Empty(store.ReadRenames("completed"))
                         Assert.Empty(store.ReadRenames("pending"))
                         Assert.Empty(renamer.Recover())
                         Dim realRename As RenameRecord = renamer.AcceptRecord(Stamp(fresh), Stamp(original))
                         Assert.Equal("completed", realRename.Status)
                         Assert.Equal("1389578-2.png", Path.GetFileName(realRename.Target))
                         Assert.True(renamer.CanUndoRecord(realRename))
                         Assert.Equal(fresh, renamer.UndoRecord(realRename))
                         Assert.True(renamer.CanUndoRecord(verified))
                         Assert.Equal(numbered, renamer.UndoRecord(verified))
                         Assert.False(renamer.CanUndoRecord(verified))
                         Assert.Throws(Of IOException)(Sub() renamer.UndoRecord(verified))
                         Assert.False(renamer.AlreadyAccepted(numbered))
                         Assert.True(renamer.RequiresNameReview(numbered))
                         Assert.Equal("previously renamed", File.ReadAllText(numbered))
                         Assert.Empty(store.ReadRenames("verified"))
                         Assert.False(renamer.CanUndoLast())
                     End Using
                     Using store As New FeatureStore(db)
                         Dim renamer As New RenameService(store, originals, generated)
                         Assert.False(renamer.AlreadyAccepted(numbered))
                         Assert.True(renamer.RequiresNameReview(numbered))
                         Assert.False(renamer.CanUndoLast())
                         File.WriteAllText(numbered, "changed image")
                         Assert.False(renamer.AlreadyAccepted(numbered))
                         Assert.False(renamer.RequiresNameReview(numbered))
                     End Using
                 End Sub)
    End Sub

    ''' <summary>Checks that renaming preserves file format and undo restores the same file.</summary>
    <Fact>
    Public Sub RenamePreservesExtensionAndUndoRestoresBytes()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim a As String = Path.Combine(originals, "fiora.jpg"), b As String = Path.Combine(generated, "AI.png")
                     File.WriteAllText(a, "original")
                     File.WriteAllText(b, "generated")
                     File.WriteAllText(Path.Combine(generated, "fiora-1.jpg"), "existing")
                     File.WriteAllText(Path.Combine(generated, "FIORA-3.webp"), "existing")
                     Using store As New FeatureStore(Path.Combine(root, "db.sqlite"))
                         Dim renamer As New RenameService(store, originals, generated)
                         Assert.False(renamer.CanUndoLast())
                         Dim target As String = renamer.Accept(Stamp(b), Stamp(a))
                         Assert.True(renamer.CanUndoLast())
                         Assert.Equal("fiora-4.png", Path.GetFileName(target))
                         Assert.False(File.Exists(b))
                         Assert.Equal("original", File.ReadAllText(a))
                         Assert.Equal("generated", File.ReadAllText(target))
                         Assert.True(renamer.AlreadyAccepted(target))
                         File.WriteAllText(b, "occupied")
                         Assert.False(renamer.CanUndoLast())
                         File.Delete(b)
                         Assert.True(renamer.CanUndoLast())
                         Dim other As String = Directory.CreateDirectory(Path.Combine(root, "another-collection")).FullName
                         Assert.False(New RenameService(store, originals, other).CanUndoLast())
                         Assert.Equal(b, renamer.UndoLast())
                         Assert.False(renamer.CanUndoLast())
                         Assert.Equal("generated", File.ReadAllText(b))
                         Assert.False(File.Exists(target))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Checks that undo targets only the specified completed rename.</summary>
    <Fact>
    Public Sub ExactUndoDoesNotSelectOlderOrUnrelatedRenames()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim a As String = Path.Combine(originals, "source.jpg")
                     File.WriteAllText(a, "original")
                     Dim paths As String() = Enumerable.Range(1, 3).Select(Function(i As Integer) Path.Combine(generated, "ai" & i.ToString() & ".png")).ToArray()
                     For Each item As String In paths
                         File.WriteAllText(item, "generated " & item)
                     Next
                     Using store As New FeatureStore(Path.Combine(root, "db.sqlite"))
                         Dim renamer As New RenameService(store, originals, generated)
                         Dim old As RenameRecord = renamer.AcceptRecord(Stamp(paths(0)), Stamp(a))
                         Dim first As RenameRecord = renamer.AcceptRecord(Stamp(paths(1)), Stamp(a))
                         Dim second As RenameRecord = renamer.AcceptRecord(Stamp(paths(2)), Stamp(a))
                         Assert.True(renamer.CanUndoRecord(second))
                         Assert.Equal(paths(2), renamer.UndoRecord(second))
                         Assert.False(renamer.CanUndoRecord(second))
                         Assert.Throws(Of IOException)(Sub() renamer.UndoRecord(second))
                         Assert.True(renamer.CanUndoRecord(first))
                         Assert.Equal(paths(1), renamer.UndoRecord(first))
                         Assert.True(File.Exists(old.Target))
                         Assert.True(renamer.AlreadyAccepted(old.Target))
                         Assert.False(File.Exists(old.Source))
                         Assert.Single(store.ReadRenames("completed"))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Verifies that stale file metadata invalidates cached features.</summary>
    <Fact>
    Public Sub CacheInvalidatesWhenFileChanges()
        WithTemp(Sub(root As String)
                     Dim samplePath As String = Path.Combine(root, "sample.png")
                     File.WriteAllText(samplePath, "a")
                     Using store As New FeatureStore(Path.Combine(root, "cache.sqlite"))
                         Dim item As ImageFeatures = Stamp(samplePath)
                         store.Save(item, "model-v1")
                         Assert.NotNull(store.Read(samplePath, "model-v1"))
                         Assert.Null(store.Read(samplePath, "model-v2"))
                         File.AppendAllText(samplePath, "longer")
                         Assert.Null(store.Read(samplePath, "model-v1"))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Verifies recovery of a move completed before journal finalization.</summary>
    <Fact>
    Public Sub RecoveryRecognizesCompletedMove()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim a As String = Path.Combine(originals, "base.jpg"), b As String = Path.Combine(generated, "AI.png"), t As String = Path.Combine(generated, "base-1.png")
                     File.WriteAllText(a, "original")
                     File.WriteAllText(b, "generated")
                     Using store As New FeatureStore(Path.Combine(root, "db.sqlite"))
                         Dim renamer As New RenameService(store, originals, generated)
                         store.BeginRename(b, t, a, RenameService.Hash(b))
                         File.Move(b, t)
                         Assert.Empty(renamer.Recover())
                         Assert.True(renamer.AlreadyAccepted(t))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Verifies rejection of overlapping source and generated directories.</summary>
    <Fact>
    Public Sub OverlappingDirectoriesRejected()
        WithTemp(Sub(root As String)
                     Dim subdir As String = Directory.CreateDirectory(Path.Combine(root, "inside")).FullName
                     Assert.Throws(Of IOException)(Sub() ImageFiles.ValidateRoots(root, subdir))
                 End Sub)
    End Sub
    ''' <summary>Verifies that undo cannot overwrite an existing file.</summary>
    <Fact>
    Public Sub UndoRefusesToOverwriteOccupiedSource()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim a As String = Path.Combine(originals, "base.jpg"), b As String = Path.Combine(generated, "AI.png")
                     File.WriteAllText(a, "original")
                     File.WriteAllText(b, "generated")
                     Using store As New FeatureStore(Path.Combine(root, "db.sqlite"))
                         Dim renamer As New RenameService(store, originals, generated)
                         Dim target As String = renamer.Accept(Stamp(b), Stamp(a))
                         File.WriteAllText(b, "new file")
                         Assert.Throws(Of IOException)(Sub() renamer.UndoLast())
                         Assert.Equal("new file", File.ReadAllText(b))
                         Assert.Equal("generated", File.ReadAllText(target))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Checks that database reset saves a backup without altering image files.</summary>
    <Fact>
    Public Sub ResetDatabasePreservesFilesAndBacksUpHistory()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim a As String = Path.Combine(originals, "base.jpg"), b As String = Path.Combine(generated, "AI.png")
                     Dim databasePath As String = Path.Combine(root, "index.sqlite3")
                     File.WriteAllText(a, "original")
                     File.WriteAllText(b, "generated")
                     Dim target As String
                     Using store As New FeatureStore(databasePath)
                         store.Save(Stamp(a), "model-v1")
                         Dim renamer As New RenameService(store, originals, generated)
                         target = renamer.Accept(Stamp(b), Stamp(a))
                         Assert.True(renamer.AlreadyAccepted(target))
                     End Using
                     Dim backup As String = DatabaseResetService.Reset(databasePath)
                     Assert.True(File.Exists(backup))
                     Using store As New FeatureStore(databasePath)
                         Assert.Null(store.Read(a, "model-v1"))
                         Assert.Empty(store.ReadRenames("completed"))
                         Assert.False(New RenameService(store, originals, generated).AlreadyAccepted(target))
                     End Using
                     Using archived As New FeatureStore(backup)
                         Assert.NotNull(archived.Read(a, "model-v1"))
                         Assert.Single(archived.ReadRenames("completed"))
                     End Using
                     Assert.Equal("original", File.ReadAllText(a))
                     Assert.Equal("generated", File.ReadAllText(target))
                     Assert.False(File.Exists(b))
                 End Sub)
    End Sub
    ''' <summary>Verifies that reset rejects unresolved rename journal operations.</summary>
    <Fact>
    Public Sub ResetDatabaseRefusesUnfinishedRenames()
        WithTemp(Sub(root As String)
                     Dim databasePath As String = Path.Combine(root, "index.sqlite3")
                     Using store As New FeatureStore(databasePath)
                         store.BeginRename("source.png", "target.png", "original.jpg", "test-sha")
                     End Using
                     Assert.Throws(Of InvalidOperationException)(Sub() DatabaseResetService.Reset(databasePath))
                     Using store As New FeatureStore(databasePath)
                         Assert.Single(store.ReadRenames("pending"))
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Verifies that resetting an absent database has no effect.</summary>
    <Fact>
    Public Sub ResetMissingDatabaseIsNoOp()
        WithTemp(Sub(root As String)
                     Dim databasePath As String = Path.Combine(root, "index.sqlite3")
                     Assert.Null(DatabaseResetService.Reset(databasePath))
                     Assert.False(File.Exists(databasePath))
                 End Sub)
    End Sub
    ''' <summary>Exercises real model inference when a model path is configured.</summary>
    <Fact>
    Public Sub OptionalRealModelSmokeTest()
        Dim model As String = Environment.GetEnvironmentVariable("REVERSE_IMAGE_MATCHER_TEST_MODEL")
        If String.IsNullOrWhiteSpace(model) Then Return
        WithTemp(Sub(root As String)
                     Dim samplePath As String = Path.Combine(root, "test.png")
                     Using bitmap As New SKBitmap(320, 180)
                         Using canvas As New SKCanvas(bitmap), paint As New SKPaint With {.Color = SKColors.Coral}
                             canvas.Clear(SKColors.DarkBlue)
                             canvas.DrawCircle(100, 70, 50, paint)
                         End Using
                         Using data As SKData = bitmap.Encode(SKEncodedImageFormat.Png, 100)
                             File.WriteAllBytes(samplePath, data.ToArray())
                         End Using
                     End Using
                     Using extractor As New DinoFeatureExtractor(model, False)
                         Dim item As ImageFeatures = extractor.Extract(samplePath, CancellationToken.None)
                         Assert.Equal(384, item.GlobalVector.Length)
                         Assert.Equal(6144, item.Regions.Length)
                         Assert.InRange(Dot(item.GlobalVector, item.GlobalVector), 0.999F, 1.001F)
                     End Using
                 End Sub)
    End Sub
    ''' <summary>Verifies hash migration across file sizes and rejects modified content.</summary>
    ''' <param name="length">Fixture file length in bytes.</param>
    <Theory>
    <InlineData(0)>
    <InlineData(1)>
    <InlineData(65535)>
    <InlineData(65536)>
    <InlineData(65537)>
    <InlineData(70002)>
    <InlineData(131072)>
    Public Sub LegacyHashIsVerifiedAndUpgradedWithoutLosingAcceptance(length As Integer)
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim original As String = Path.Combine(originals, "source.png")
                     Dim source As String = Path.Combine(generated, "old.png")
                     Dim target As String = Path.Combine(generated, "source-1.png")
                     File.WriteAllText(original, "original")
                     Dim bytes(length - 1) As Byte
                     Dim generator As New Random(42)
                     generator.NextBytes(bytes)
                     File.WriteAllBytes(target, bytes)
                     Dim legacy As String = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))
                     Using store As New FeatureStore(Path.Combine(root, "index.sqlite3"))
                         Dim id As Long = store.BeginRename(source, target, original, legacy)
                         store.SetStatus(id, "completed")
                         Dim renamer As New RenameService(store, originals, generated)
                         Assert.True(renamer.AlreadyAccepted(target))
                         Dim record As RenameRecord = Assert.Single(store.ReadRenames("completed"))
                         Assert.StartsWith("xxh128:", record.Sha, StringComparison.Ordinal)
                         Assert.Equal(39, record.Sha.Length)
                         Assert.Equal(RenameService.Hash(target), record.Sha)
                         Assert.True(renamer.AlreadyAccepted(target))
                         If bytes.Length = 0 Then
                             bytes = New Byte() {1}
                         Else
                             bytes(0) = CByte(CInt(bytes(0)) Xor 1)
                         End If
                         File.WriteAllBytes(target, bytes)
                         Assert.False(renamer.AlreadyAccepted(target))
                         Assert.Throws(Of IOException)(Sub() renamer.UndoRecord(record))
                     End Using
                 End Sub)
    End Sub

    ''' <summary>Checks recovery and undo of a pending legacy-hash rename.</summary>
    <Fact>
    Public Sub LegacyPendingRenameCanBeRecovered()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     Dim original As String = Path.Combine(originals, "source.png")
                     Dim source As String = Path.Combine(generated, "old.png")
                     Dim target As String = Path.Combine(generated, "source-1.png")
                     File.WriteAllText(original, "original")
                     File.WriteAllText(target, "previously moved")
                     Dim legacy As String = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(target)))
                     Using store As New FeatureStore(Path.Combine(root, "index.sqlite3"))
                         store.BeginRename(source, target, original, legacy)
                         Dim renamer As New RenameService(store, originals, generated)
                         Assert.Empty(renamer.Recover())
                         Dim record As RenameRecord = Assert.Single(store.ReadRenames("completed"))
                         Assert.Equal(source, renamer.UndoRecord(record))
                         Assert.True(File.Exists(source))
                         Assert.False(File.Exists(target))
                     End Using
                 End Sub)
    End Sub

    ''' <summary>Checks per-file indexing progress and the expanded candidate limit.</summary>
    <Fact>
    Public Sub IndexReportsEveryFileAndSupports999Candidates()
        WithTemp(Sub(root As String)
                     Dim originals As String = Directory.CreateDirectory(Path.Combine(root, "originals")).FullName
                     Dim generated As String = Directory.CreateDirectory(Path.Combine(root, "generated")).FullName
                     For i As Integer = 1 To 12
                         File.WriteAllText(Path.Combine(originals, $"original{i}.png"), "fixture")
                     Next
                     Dim reports As New List(Of Integer)()
                     Using session As New ReviewSession(New FixtureExtractor(), New FeatureStore(Path.Combine(root, "index.sqlite3")), originals, generated)
                         session.Index(originals,
                             Sub(done As Integer, total As Integer, filePath As String)
                                 Assert.Equal(12, total)
                                 reports.Add(done)
                             End Sub,
                             Sub(message As String) Throw New InvalidOperationException(message), True, CancellationToken.None)
                         Assert.Equal(Enumerable.Range(0, 13).ToArray(), reports.ToArray())
                         Assert.Equal(12, session.Match(Fake("query", 0), 999, CancellationToken.None).Count)
                     End Using
                 End Sub)
    End Sub

    Private NotInheritable Class FixtureExtractor
        Implements IImageFeatureExtractor

        ''' <summary>Initializes the deterministic feature fixture.</summary>
        Public Sub New()
        End Sub

        ''' <inheritdoc/>
        Public ReadOnly Property CacheKey As String = "fixture-v1" Implements IImageFeatureExtractor.CacheKey
        ''' <inheritdoc/>
        Public ReadOnly Property Provider As String = "fixture" Implements IImageFeatureExtractor.Provider
        ''' <inheritdoc/>
        Public Function Extract(filePath As String, cancellation As CancellationToken) As ImageFeatures Implements IImageFeatureExtractor.Extract
            cancellation.ThrowIfCancellationRequested()
            Return Stamp(filePath)
        End Function
        ''' <inheritdoc/>
        Public Sub Dispose() Implements IDisposable.Dispose
        End Sub
    End Class

    Private Shared Function Stamp(file As String) As ImageFeatures
        Dim item As ImageFeatures = Fake(file, 0), info As New FileInfo(file)
        item.Length = info.Length
        item.ModifiedTicks = info.LastWriteTimeUtc.Ticks
        Return item
    End Function
    Private Shared Sub WithTemp(work As Action(Of String))
        Dim root As String = Path.Combine(Path.GetTempPath(), "ReverseImageMatcherTests-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(root)
        Try
            work(root)
        Finally
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools()
            Directory.Delete(root, True)
        End Try
    End Sub
End Class
