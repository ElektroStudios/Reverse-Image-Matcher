Option Strict On
Option Explicit On
Option Infer Off

Imports System.Threading
Imports System.Windows.Forms

Friend Module Program
    ''' <summary>Starts the Windows Forms application in a single STA instance.</summary>
    <STAThread>
    Public Sub Main()
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetColorMode(SystemColorMode.Dark)
        ' One instance per Windows user/session prevents concurrent rename plans.
        Using gate As New Mutex(False, "Local\ReverseImageMatcher-Review-v1"),
              legacyGate As New Mutex(False, "Local\WallpaperMatcher-Review-v1")
            Dim acquired As Boolean = False
            Dim legacyAcquired As Boolean = False
            Try
                Try
                    acquired = gate.WaitOne(0)
                Catch ex As AbandonedMutexException
                    acquired = True
                End Try
                If Not acquired Then
                    MessageBox.Show(ApplicationDataPaths.ProductName & " is already running.")
                    Return
                End If
                Try
                    legacyAcquired = legacyGate.WaitOne(0)
                Catch ex As AbandonedMutexException
                    legacyAcquired = True
                End Try
                If Not legacyAcquired Then
                    MessageBox.Show("An earlier version of Reverse Image Matcher is already running. Close it before continuing.")
                    Return
                End If
                Try
                    ApplicationDataPaths.MigrateLegacyFolder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
                Catch ex As Exception
                    MessageBox.Show(ex.Message, "Local data migration failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return
                End Try
                Application.Run(New MainForm())
            Finally
                If legacyAcquired Then legacyGate.ReleaseMutex()
                If acquired Then gate.ReleaseMutex()
            End Try
        End Using
    End Sub
End Module
