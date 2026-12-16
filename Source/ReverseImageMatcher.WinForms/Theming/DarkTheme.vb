Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace Theming
    Friend Module DarkTheme
        ''' <summary>Main window background.</summary>
        Public ReadOnly Window As Color = Color.FromArgb(37, 37, 40)
        ''' <summary>Secondary surface and neutral button background.</summary>
        Public ReadOnly Surface As Color = Color.FromArgb(45, 45, 48)
        ''' <summary>Background for editable fields and the log.</summary>
        Public ReadOnly Field As Color = Color.FromArgb(31, 31, 34)
        ''' <summary>Image preview background.</summary>
        Public ReadOnly Preview As Color = Color.FromArgb(32, 32, 35)
        ''' <summary>Normal control border.</summary>
        Public ReadOnly Border As Color = Color.FromArgb(70, 70, 75)
        ''' <summary>Highlighted control border.</summary>
        Public ReadOnly HoverBorder As Color = Color.FromArgb(104, 104, 112)
        ''' <summary>Primary foreground color.</summary>
        Public ReadOnly TextColor As Color = Color.FromArgb(231, 231, 234)
        ''' <summary>Secondary foreground color.</summary>
        Public ReadOnly Muted As Color = Color.FromArgb(175, 175, 183)
        ''' <summary>Foreground color of disabled controls.</summary>
        Public ReadOnly DisabledText As Color = Color.FromArgb(137, 137, 145)
        ''' <summary>Blue accent for scanning, focus and progress.</summary>
        Public ReadOnly Blue As Color = Color.FromArgb(94, 156, 211)
        ''' <summary>Green accent for accepting a match.</summary>
        Public ReadOnly Green As Color = Color.FromArgb(173, 207, 120)
        ''' <summary>Red accent for rejecting a match.</summary>
        Public ReadOnly Red As Color = Color.FromArgb(218, 135, 135)
        ''' <summary>Amber accent for skipping or confirming a reset.</summary>
        Public ReadOnly Amber As Color = Color.FromArgb(224, 180, 92)
        ''' <summary>Dark text color for light accent backgrounds.</summary>
        Public ReadOnly Ink As Color = Color.FromArgb(16, 16, 18)

        ''' <summary>Converts logical pixels at 96 DPI to the control display DPI.</summary>
        ''' <param name="control">The control whose current device DPI determines the scale.</param>
        ''' <param name="logicalPixels">The number of logical pixels at 96 DPI.</param>
        Public Function Scale(control As Control, logicalPixels As Integer) As Integer
            Return CInt(Math.Round(CDbl(logicalPixels) * control.DeviceDpi / 96.0))
        End Function

        ''' <summary>Interpolates RGB colors using a finite factor clamped to the interval zero to one.</summary>
        ''' <param name="a">The starting color.</param>
        ''' <param name="b">The ending color.</param>
        ''' <param name="amount">The interpolation factor, clamped to the range zero to one.</param>
        ''' <exception cref="ArgumentOutOfRangeException">The interpolation factor is not finite.</exception>
        Public Function Blend(a As Color, b As Color, amount As Double) As Color
            If Not Double.IsFinite(amount) Then Throw New ArgumentOutOfRangeException(NameOf(amount))
            Dim factor As Double = Math.Clamp(amount, 0.0, 1.0)
            Return Color.FromArgb(InterpolateChannel(a.R, b.R, factor),
                                  InterpolateChannel(a.G, b.G, factor),
                                  InterpolateChannel(a.B, b.B, factor))
        End Function

        Private Function InterpolateChannel(start As Byte, finish As Byte, factor As Double) As Integer
            ' Widen before subtracting: a descending Byte difference must not underflow.
            Dim value As Double = CDbl(start) + (CDbl(finish) - CDbl(start)) * factor
            Return Math.Clamp(CInt(Math.Round(value)), 0, 255)
        End Function

        ''' <summary>Draws a one-pixel border inside the supplied bounds.</summary>
        ''' <param name="g">The graphics surface on which the border is drawn.</param>
        ''' <param name="bounds">The rectangle containing the border, in device pixels.</param>
        ''' <param name="color">The border color.</param>
        Public Sub Outline(g As Graphics, bounds As Rectangle, color As Color)
            If bounds.Width <= 1 OrElse bounds.Height <= 1 Then Return
            Using p As New Pen(color)
                g.DrawRectangle(p, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)
            End Using
        End Sub

        ' DWMWA_USE_IMMERSIVE_DARK_MODE = 20; older Windows 10 builds used 19.
        <DllImport("dwmapi.dll", ExactSpelling:=True, PreserveSig:=True)>
        Private Function DwmSetWindowAttribute(hwnd As IntPtr, attribute As Integer, ByRef value As Integer, valueSize As Integer) As Integer
        End Function

        ''' <summary>Requests a dark non-client title bar and traces failures from DWM.</summary>
        ''' <param name="handle">The native window handle to pass to DWM.</param>
        Public Sub ApplyTitleBar(handle As IntPtr)
            If Not OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) Then Return
            Dim enabled As Integer = 1 ' Win32 BOOL is four bytes, not a VB Boolean.
            Try
                Dim result As Integer = DwmSetWindowAttribute(handle, 20, enabled, Marshal.SizeOf(Of Integer)())
                If result <> 0 Then
                    Dim legacyResult As Integer = DwmSetWindowAttribute(handle, 19, enabled, Marshal.SizeOf(Of Integer)())
                    If legacyResult <> 0 Then
                        System.Diagnostics.Trace.TraceWarning($"Dark title bar unavailable. DWM attribute 20: 0x{result:X8}; attribute 19: 0x{legacyResult:X8}.")
                    End If
                End If
            Catch ex As DllNotFoundException
                System.Diagnostics.Trace.TraceWarning(ex.Message)
            Catch ex As EntryPointNotFoundException
                System.Diagnostics.Trace.TraceWarning(ex.Message)
            End Try
        End Sub
    End Module
End Namespace
