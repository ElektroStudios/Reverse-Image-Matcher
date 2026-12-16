Option Strict On
Option Explicit On
Option Infer Off

Namespace Models
    ''' <summary>Stores visual descriptors and source file metadata for an indexed image.</summary>
    Public NotInheritable Class ImageFeatures
        ''' <summary>Initializes an empty ImageFeatures instance.</summary>
        Public Sub New()
        End Sub

        ''' <summary>Number of floating-point elements in a DINO descriptor.</summary>
        Public Const Dimensions As Integer = 384
        ''' <summary>Number of spatial regions per side.</summary>
        Public Const GridSize As Integer = 4
        ''' <summary>Gets or sets the source image path.</summary>
        Public Property FilePath As String = ""
        ''' <summary>Gets or sets the source file length in bytes.</summary>
        Public Property Length As Long
        ''' <summary>Gets or sets the source last-write timestamp in UTC ticks.</summary>
        Public Property ModifiedTicks As Long
        ''' <summary>Gets or sets the decoded image width in pixels.</summary>
        Public Property Width As Integer
        ''' <summary>Gets or sets the decoded image height in pixels.</summary>
        Public Property Height As Integer
        ''' <summary>Gets or sets the normalized class-token descriptor.</summary>
        Public Property GlobalVector As Single() = Array.Empty(Of Single)()
        ''' <summary>Gets or sets the normalized mean patch descriptor.</summary>
        Public Property MeanVector As Single() = Array.Empty(Of Single)()
        ''' <summary>Gets or sets normalized spatial descriptors in row-major order.</summary>
        Public Property Regions As Single() = Array.Empty(Of Single)()
    End Class

    ''' <summary>Associates an original image with its visual similarity scores.</summary>
    Public NotInheritable Class MatchCandidate
        ''' <summary>Initializes an empty MatchCandidate instance.</summary>
        Public Sub New()
        End Sub

        ''' <summary>Gets or sets the original image associated with the candidate.</summary>
        Public Property Original As ImageFeatures
        ''' <summary>Gets or sets the combined global-descriptor similarity.</summary>
        Public Property GlobalScore As Single
        ''' <summary>Gets or sets the spatial composition similarity.</summary>
        Public Property SpatialScore As Single
        ''' <summary>Gets or sets the final ranking score.</summary>
        Public Property Score As Single
    End Class
End Namespace
