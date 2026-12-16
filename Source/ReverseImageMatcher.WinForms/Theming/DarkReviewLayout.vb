Option Strict On
Option Explicit On
Option Infer Off

Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace Theming
    ''' <summary>Composites the review layout and its child windows as a single buffered subtree.</summary>
    Friend NotInheritable Class DarkReviewLayout
        Inherits DarkTable

        Private Const WsExComposited As Integer = &H2000000
        Private Const RdwInvalidate As UInteger = &H1UI
        Private Const RdwErase As UInteger = &H4UI
        Private Const RdwAllChildren As UInteger = &H80UI
        Private Const RdwUpdateNow As UInteger = &H100UI

        ''' <summary>Initializes the review layout using the existing buffered table implementation.</summary>
        Public Sub New()
            MyBase.New()
        End Sub

        ' Control-level buffering alone does not compose moving sibling HWNDs.
        ' Scope this native style to the review container, not every custom control.
        Protected Overrides ReadOnly Property CreateParams As CreateParams
            Get
                Dim parameters As CreateParams = MyBase.CreateParams
                parameters.ExStyle = parameters.ExStyle Or WsExComposited
                Return parameters
            End Get
        End Property

        <DllImport("user32.dll", ExactSpelling:=True)>
        Private Shared Function RedrawWindow(hwnd As IntPtr, updateRect As IntPtr, updateRegion As IntPtr, flags As UInteger) As Integer
        End Function

        ''' <summary>Repaints all child windows after a completed layout change.</summary>
        Public Sub RepaintChildren()
            If Not Me.IsHandleCreated OrElse Not Me.Visible OrElse Me.IsDisposed OrElse Me.Disposing Then Return
            Dim flags As UInteger = RdwInvalidate Or RdwErase Or RdwAllChildren Or RdwUpdateNow
            If RedrawWindow(Me.Handle, IntPtr.Zero, IntPtr.Zero, flags) = 0 Then
                Trace.TraceWarning("Could not repaint the review layout through RedrawWindow.")
                Me.Invalidate(True)
                Me.Update()
            End If
        End Sub
    End Class
End Namespace
