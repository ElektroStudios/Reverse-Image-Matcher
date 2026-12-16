Option Strict On
Option Explicit On
Option Infer Off

Imports System.IO
Imports System.Numerics

Namespace Matching
    ''' <summary>Provides vectorized dot products and L2 normalization.</summary>
    Public Module VectorMath
        ''' <summary>Calculates a dot product over two vector ranges using SIMD where available.</summary>
        ''' <param name="a">First vector.</param>
        ''' <param name="b">Second vector.</param>
        ''' <param name="aOffset">Starting index in the first vector.</param>
        ''' <param name="bOffset">Starting index in the second vector.</param>
        ''' <param name="count">Number of elements, or a negative value to use the first vector length.</param>
        ''' <returns>Dot product of the selected ranges.</returns>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentException">A requested vector range is invalid.</exception>
        Public Function Dot(a As Single(), b As Single(), Optional aOffset As Integer = 0, Optional bOffset As Integer = 0, Optional count As Integer = -1) As Single
            ArgumentNullException.ThrowIfNull(a)
            ArgumentNullException.ThrowIfNull(b)
            If count < 0 Then count = a.Length
            If count < 0 OrElse aOffset < 0 OrElse bOffset < 0 OrElse count > a.Length - aOffset OrElse count > b.Length - bOffset Then Throw New ArgumentException("Invalid vector range.")
            Dim sum As New Vector(Of Single)(0.0F)
            Dim i As Integer = 0, lanes As Integer = Vector(Of Single).Count
            While i <= count - lanes
                sum += New Vector(Of Single)(a, aOffset + i) * New Vector(Of Single)(b, bOffset + i)
                i += lanes
            End While
            Dim result As Single = Vector.Dot(sum, New Vector(Of Single)(1.0F))
            While i < count
                result += a(aOffset + i) * b(bOffset + i)
                i += 1
            End While
            Return result
        End Function

        ''' <summary>Normalizes a selected vector range to unit L2 length in place.</summary>
        ''' <param name="values">Vector to normalize.</param>
        ''' <param name="offset">First element in the range.</param>
        ''' <param name="count">Number of elements, or a negative value to use the remaining vector.</param>
        ''' <exception cref="ArgumentNullException">A required reference argument is Nothing.</exception>
        ''' <exception cref="ArgumentOutOfRangeException">The starting offset is outside the vector.</exception>
        ''' <exception cref="InvalidDataException">The vector norm is non-finite or too small.</exception>
        Public Sub Normalize(values As Single(), Optional offset As Integer = 0, Optional count As Integer = -1)
            ArgumentNullException.ThrowIfNull(values)
            ArgumentOutOfRangeException.ThrowIfNegative(offset)
            ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, values.Length)
            If count < 0 Then count = values.Length - offset
            Dim norm As Single = CSng(Math.Sqrt(Dot(values, values, offset, offset, count)))
            If Not Single.IsFinite(norm) OrElse norm <= 0.0000001F Then Throw New InvalidDataException("Invalid embedding norm.")
            For i As Integer = offset To offset + count - 1
                values(i) /= norm
            Next
        End Sub
    End Module
End Namespace
