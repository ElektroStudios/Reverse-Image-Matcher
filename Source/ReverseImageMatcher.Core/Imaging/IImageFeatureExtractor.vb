Option Strict On
Option Explicit On
Option Infer Off

Imports System.Threading
Imports ReverseImageMatcher.Core.Models

Namespace Imaging
    ''' <summary>Defines a disposable visual feature extraction engine.</summary>
    Public Interface IImageFeatureExtractor
        Inherits IDisposable
        ''' <summary>Gets the model and preprocessing identifier used for caching.</summary>
        ReadOnly Property CacheKey As String
        ''' <summary>Gets the name of the inference provider.</summary>
        ReadOnly Property Provider As String
        ''' <summary>Extracts visual features from an image file.</summary>
        ''' <param name="filePath">Image path.</param>
        ''' <param name="cancellation">Token used to cancel extraction.</param>
        ''' <returns>Extracted visual features.</returns>
        Function Extract(filePath As String, cancellation As CancellationToken) As ImageFeatures
    End Interface
End Namespace
