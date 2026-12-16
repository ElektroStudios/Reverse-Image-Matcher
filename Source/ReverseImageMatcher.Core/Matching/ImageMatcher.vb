Option Strict On
Option Explicit On
Option Infer Off

Imports System.Threading
Imports ReverseImageMatcher.Core.Models

Namespace Matching
    ''' <summary>Ranks original images using global embeddings and spatial composition.</summary>
    Public NotInheritable Class ImageMatcher
        ''' <summary>Prevents instantiation of this static utility.</summary>
        Private Sub New()
        End Sub

        ''' <summary>Default number of original images shortlisted for spatial ranking.</summary>
        Public Const DefaultCandidates As Integer = 50
        ''' <summary>Shortlists and ranks original images for a query image.</summary>
        ''' <param name="query">Features of the image being matched.</param>
        ''' <param name="originals">Original image features to search.</param>
        ''' <param name="candidateLimit">Maximum number of shortlisted candidates.</param>
        ''' <param name="cancellation">Token used to cancel matching.</param>
        ''' <returns>Candidates sorted from highest to lowest combined score.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentOutOfRangeException">The requested candidate count is less than one.</exception>
        ''' <exception cref="OperationCanceledException">Matching was canceled.</exception>
        Public Shared Function Find(query As ImageFeatures, originals As IReadOnlyList(Of ImageFeatures), candidateLimit As Integer, cancellation As CancellationToken) As List(Of MatchCandidate)
            ArgumentNullException.ThrowIfNull(query)
            ArgumentNullException.ThrowIfNull(originals)
            ArgumentOutOfRangeException.ThrowIfLessThan(candidateLimit, 1)
            Dim queue As New PriorityQueue(Of MatchCandidate, Single)
            For Each original As ImageFeatures In originals
                cancellation.ThrowIfCancellationRequested()
                Dim score As Single = 0.65F * Dot(query.GlobalVector, original.GlobalVector) + 0.35F * Dot(query.MeanVector, original.MeanVector)
                Dim candidate As New MatchCandidate With {.Original = original, .GlobalScore = score}
                If queue.Count < candidateLimit Then
                    queue.Enqueue(candidate, score)
                Else
                    queue.EnqueueDequeue(candidate, score)
                End If
            Next
            Dim result As New List(Of MatchCandidate)
            While queue.Count > 0
                cancellation.ThrowIfCancellationRequested()
                Dim candidate As MatchCandidate = queue.Dequeue()
                candidate.SpatialScore = Spatial(query, candidate.Original)
                ' Small aspect-ratio tie-breaker, not a hard filter.
                Dim ratioPenalty As Single = CSng(Math.Min(1.0, Math.Abs(Math.Log((query.Width / CDbl(query.Height)) / (candidate.Original.Width / CDbl(candidate.Original.Height))))))
                candidate.Score = 0.55F * candidate.GlobalScore + 0.45F * candidate.SpatialScore - 0.015F * ratioPenalty
                result.Add(candidate)
            End While
            Return result.OrderByDescending(Function(c As MatchCandidate) c.Score).ThenBy(Function(c As MatchCandidate) c.Original.FilePath, StringComparer.OrdinalIgnoreCase).ToList()
        End Function
        ''' <summary>Computes spatial similarity while allowing modest grid offsets.</summary>
        ''' <param name="a">First image features.</param>
        ''' <param name="b">Second image features.</param>
        ''' <returns>Best overlap-penalized spatial score.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        Public Shared Function Spatial(a As ImageFeatures, b As ImageFeatures) As Single
            ArgumentNullException.ThrowIfNull(a)
            ArgumentNullException.ThrowIfNull(b)
            Dim best As Single = Single.NegativeInfinity
            ' Evaluate modest global shifts; penalize missing overlap. This is not full geometric registration.
            For dy As Integer = -1 To 1
                For dx As Integer = -1 To 1
                    best = Math.Max(best, SpatialOffset(a, b, dx, dy))
                Next
            Next
            Return best
        End Function

        ''' <summary>Scores the spatial overlap at one candidate grid displacement.</summary>
        ''' <param name="a">First image features.</param>
        ''' <param name="b">Second image features.</param>
        ''' <param name="dx">Horizontal grid displacement.</param>
        ''' <param name="dy">Vertical grid displacement.</param>
        ''' <returns>Spatial similarity including the missing-overlap penalty.</returns>
        Private Shared Function SpatialOffset(a As ImageFeatures, b As ImageFeatures, dx As Integer, dy As Integer) As Single
            Dim g As Integer = ImageFeatures.GridSize, d As Integer = ImageFeatures.Dimensions
            Dim score As Single = 0, count As Integer = 0
            For y As Integer = 0 To g - 1
                For x As Integer = 0 To g - 1
                    Dim xx As Integer = x + dx, yy As Integer = y + dy
                    If xx < 0 OrElse xx >= g OrElse yy < 0 OrElse yy >= g Then Continue For
                    score += Dot(a.Regions, b.Regions, (y * g + x) * d, (yy * g + xx) * d, d)
                    count += 1
                Next
            Next
            Return score / count - 0.18F * (1.0F - count / CSng(g * g))
        End Function
    End Class
End Namespace
