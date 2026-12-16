Option Strict On
Option Explicit On
Option Infer Off

Imports System.Threading
Imports ReverseImageMatcher.Core.Files
Imports ReverseImageMatcher.Core.Imaging
Imports ReverseImageMatcher.Core.Models
Imports ReverseImageMatcher.Core.Storage

Namespace Matching
    ''' <summary>Coordinates feature extraction, persistent caching and original-image matching for a review.</summary>
    Public NotInheritable Class ReviewSession
        Implements IDisposable
        Private ReadOnly extractor As IImageFeatureExtractor
        Private ReadOnly store As FeatureStore
        Private ReadOnly originals As New List(Of ImageFeatures)
        ''' <summary>Gets the collection-specific rename service.</summary>
        Public ReadOnly Property Renamer As RenameService
        ''' <summary>Gets the number of successfully indexed originals.</summary>
        Public ReadOnly Property OriginalCount As Integer
            Get
                Return Me.originals.Count
            End Get
        End Property
        ''' <summary>Initializes a review session that owns its feature extractor and store.</summary>
        ''' <param name="extractor">Feature extractor used by this session.</param>
        ''' <param name="store">Persistent feature and rename journal store.</param>
        ''' <param name="originalsRoot">Original collection directory.</param>
        ''' <param name="generatedRoot">Generated collection directory.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        Public Sub New(extractor As IImageFeatureExtractor, store As FeatureStore, originalsRoot As String, generatedRoot As String)
            ArgumentNullException.ThrowIfNull(extractor)
            ArgumentNullException.ThrowIfNull(store)
            ArgumentException.ThrowIfNullOrWhiteSpace(originalsRoot)
            ArgumentException.ThrowIfNullOrWhiteSpace(generatedRoot)
            Me.extractor = extractor
            Me.store = store
            Me.Renamer = New RenameService(store, originalsRoot, generatedRoot)
        End Sub
        ''' <summary>Reads current cached features or extracts and stores them when absent.</summary>
        ''' <param name="filePath">Image path to analyze.</param>
        ''' <param name="token">Token used to cancel extraction.</param>
        ''' <returns>Cached or newly extracted features.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="OperationCanceledException">The operation was canceled.</exception>
        Public Function Features(filePath As String, token As CancellationToken) As ImageFeatures
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath)
            token.ThrowIfCancellationRequested()
            Dim item As ImageFeatures = Me.store.Read(filePath, Me.extractor.CacheKey)
            If item Is Nothing Then
                item = Me.extractor.Extract(filePath, token)
                Me.store.Save(item, Me.extractor.CacheKey)
            End If
            Return item
        End Function
        ''' <summary>Builds the in-memory collection index and reports progress after every file. Run on a worker thread.</summary>
        ''' <param name="directory">Original image collection root.</param>
        ''' <param name="progress">Callback receiving completed count, total count and current path.</param>
        ''' <param name="log">Callback receiving a diagnostic for unreadable images.</param>
        ''' <param name="includeSubfolders">Whether to index nested directories.</param>
        ''' <param name="token">Token used to cancel indexing.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A required string argument is empty or whitespace.</exception>
        ''' <exception cref="InvalidOperationException">No readable original images were indexed.</exception>
        ''' <exception cref="OperationCanceledException">Indexing was canceled.</exception>
        Public Sub Index(directory As String, progress As Action(Of Integer, Integer, String), log As Action(Of String), includeSubfolders As Boolean, token As CancellationToken)
            ArgumentException.ThrowIfNullOrWhiteSpace(directory)
            ArgumentNullException.ThrowIfNull(progress)
            ArgumentNullException.ThrowIfNull(log)
            Me.originals.Clear()
            Dim files As String() = ImageFiles.Enumerate(directory, includeSubfolders, token)
            progress(0, files.Length, String.Empty)
            For i As Integer = 0 To files.Length - 1
                token.ThrowIfCancellationRequested()
                Try
                    Me.originals.Add(Me.Features(files(i), token))
                Catch ex As OperationCanceledException
                    Throw
                Catch ex As Exception
                    log("Original skipped: " & files(i) & " — " & ex.Message)
                End Try
                progress(i + 1, files.Length, files(i))
            Next
            If Me.originals.Count = 0 Then Throw New InvalidOperationException("No readable original images were indexed.")
        End Sub
        ''' <summary>Returns the highest-ranked candidates from the current original index.</summary>
        ''' <param name="query">Query image features.</param>
        ''' <param name="candidateLimit">Maximum number of candidates.</param>
        ''' <param name="token">Token used to cancel matching.</param>
        ''' <returns>Ranked list of original matches.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        Public Function Match(query As ImageFeatures, candidateLimit As Integer, token As CancellationToken) As List(Of MatchCandidate)
            ArgumentNullException.ThrowIfNull(query)
            Return ImageMatcher.Find(query, Me.originals, candidateLimit, token)
        End Function
        ''' <summary>Disposes the owned feature extractor and persistent store.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            Try
                Me.extractor.Dispose()
            Finally
                Me.store.Dispose()
            End Try
        End Sub
    End Class
End Namespace
