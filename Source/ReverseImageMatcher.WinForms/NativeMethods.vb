Option Strict On
Option Explicit On
Option Infer Off

Imports System.Runtime.InteropServices

''' <summary>Contains the application's centralized native Windows API declarations.</summary>
Friend NotInheritable Class NativeMethods
    ''' <summary>The normal window display command passed to ShellExecuteW.</summary>
    Private Const SwShownormal As Integer = 1

    ''' <summary>Prevents a default instance of the <see cref="NativeMethods"/> class from being created.</summary>
    Private Sub New()
    End Sub

    ''' <summary>Opens a file or directory using its registered Windows shell association.</summary>
    ''' <param name="path">The fully qualified file or directory path to open.</param>
    ''' <exception cref="ArgumentException">The path is null, empty or consists only of white-space characters.</exception>
    ''' <exception cref="InvalidOperationException">The Windows shell reports that the path could not be opened.</exception>
    Friend Shared Sub OpenPath(path As String)
        ArgumentException.ThrowIfNullOrWhiteSpace(path)
        Dim result As IntPtr = ShellExecuteW(IntPtr.Zero, "open", path, Nothing, Nothing, SwShownormal)
        If result.ToInt64() <= 32 Then
            Throw New InvalidOperationException("Windows could not open the requested path. ShellExecuteW returned error code " & result.ToInt64().ToString() & ".")
        End If
    End Sub

    ''' <summary>Invokes the Windows shell to open a file or directory.</summary>
    ''' <param name="windowHandle">The owner window handle, or zero when no owner is required.</param>
    ''' <param name="operation">The shell verb to execute.</param>
    ''' <param name="file">The file or directory path to open.</param>
    ''' <param name="parameters">Optional command-line parameters for the associated application.</param>
    ''' <param name="directory">Optional working directory for the operation.</param>
    ''' <param name="showCommand">The display command for the launched application.</param>
    ''' <returns>A value greater than 32 on success, or a shell error code of 32 or less.</returns>
    <DllImport("shell32.dll", CharSet:=CharSet.Unicode, ExactSpelling:=True)>
    Friend Shared Function ShellExecuteW(windowHandle As IntPtr, operation As String, file As String,
                                         parameters As String, directory As String, showCommand As Integer) As IntPtr
    End Function

    ''' <summary>Sets an attribute on a Desktop Window Manager window.</summary>
    ''' <param name="windowHandle">The native window handle.</param>
    ''' <param name="attribute">The DWM window attribute identifier.</param>
    ''' <param name="value">The value to assign to the attribute.</param>
    ''' <param name="valueSize">The size, in bytes, of the value.</param>
    ''' <returns>A zero HRESULT on success or a nonzero HRESULT on failure.</returns>
    <DllImport("dwmapi.dll", ExactSpelling:=True, PreserveSig:=True)>
    Friend Shared Function DwmSetWindowAttribute(windowHandle As IntPtr, attribute As Integer,
                                                  ByRef value As Integer, valueSize As Integer) As Integer
    End Function

    ''' <summary>Invalidates and optionally redraws a window and its child windows.</summary>
    ''' <param name="windowHandle">The window handle to redraw.</param>
    ''' <param name="updateRectangle">The update rectangle, or zero to use the entire client area.</param>
    ''' <param name="updateRegion">The update region, or zero when no region is supplied.</param>
    ''' <param name="flags">The redraw operation flags.</param>
    ''' <returns>Nonzero when the operation succeeds; otherwise, zero.</returns>
    <DllImport("user32.dll", ExactSpelling:=True)>
    Friend Shared Function RedrawWindow(windowHandle As IntPtr, updateRectangle As IntPtr,
                                        updateRegion As IntPtr, flags As UInteger) As Integer
    End Function
End Class
