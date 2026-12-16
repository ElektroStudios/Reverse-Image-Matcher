Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports System.Threading
Imports SkiaSharp
Imports ReverseImageMatcher.Core.Imaging

''' <summary>Produces display-sized, independently owned GDI+ bitmaps without PNG re-encoding.</summary>
Friend NotInheritable Class PreviewRenderer
    Private Sub New()
    End Sub

    Friend Shared Function Fit(source As Size, bounds As Size) As Size
        If source.Width <= 0 OrElse source.Height <= 0 OrElse bounds.Width <= 0 OrElse bounds.Height <= 0 Then
            Throw New ArgumentOutOfRangeException(NameOf(bounds))
        End If
        Dim scale As Double = Math.Min(1.0, Math.Min(bounds.Width / CDbl(source.Width), bounds.Height / CDbl(source.Height)))
        Return New Size(Math.Max(1, CInt(Math.Floor(source.Width * scale))), Math.Max(1, CInt(Math.Floor(source.Height * scale))))
    End Function

    Friend Shared Function Load(filePath As String, bounds As Size, token As CancellationToken) As Bitmap
        token.ThrowIfCancellationRequested()
        Using source As SKBitmap = ImageLoader.Load(filePath)
            Dim size As Size = Fit(New Size(source.Width, source.Height), bounds)
            token.ThrowIfCancellationRequested()
            Using resized As SKBitmap = ImageLoader.Resize(source, size.Width, size.Height)
                Dim output As New Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb)
                Try
                    Dim data As BitmapData = output.LockBits(New Rectangle(Point.Empty, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb)
                    Try
                        Dim row(size.Width * 4 - 1) As Byte
                        Dim pixels As IntPtr = resized.GetPixels()
                        For y As Integer = 0 To size.Height - 1
                            token.ThrowIfCancellationRequested()
                            Marshal.Copy(IntPtr.Add(pixels, y * resized.RowBytes), row, 0, row.Length)
                            Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), row.Length)
                        Next
                    Finally
                        output.UnlockBits(data)
                    End Try
                    Return output
                Catch
                    output.Dispose()
                    Throw
                End Try
            End Using
        End Using
    End Function
End Class
