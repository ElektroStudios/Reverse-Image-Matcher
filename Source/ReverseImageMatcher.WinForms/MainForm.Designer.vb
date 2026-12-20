Option Strict On
Option Explicit On
Option Infer Off

Imports System.Drawing
Imports System.Windows.Forms
Imports ReverseImageMatcher.WinForms.Theming

<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated>
Partial Public Class MainForm
    Inherits Form
    Private components As System.ComponentModel.IContainer
    Friend WithEvents txtOriginals As DarkTextBox
    Friend WithEvents txtGenerated As DarkTextBox
    Friend WithEvents txtModel As DarkTextBox
    Friend WithEvents btnOriginals As DarkButton
    Friend WithEvents btnGenerated As DarkButton
    Friend WithEvents btnModel As DarkButton
    Friend WithEvents chkGpu As DarkCheckBox
    Friend WithEvents chkSkipAlreadyNamed As DarkCheckBox
    Friend WithEvents chkOriginalSubfolders As DarkCheckBox
    Friend WithEvents chkGeneratedSubfolders As DarkCheckBox
    Friend WithEvents numDevice As DarkNumberBox
    Friend WithEvents numTopK As DarkNumberBox
    Friend WithEvents btnStart As DarkButton
    Friend WithEvents btnCancel As DarkButton
    Friend WithEvents btnAccept As DarkButton
    Friend WithEvents btnReject As DarkButton
    Friend WithEvents btnPrevious As DarkButton
    Friend WithEvents btnSkip As DarkButton
    Friend WithEvents btnPreviousImage As DarkButton
    Friend WithEvents btnUndo As DarkButton
    Friend WithEvents btnLog As DarkButton
    Friend WithEvents btnReset As DarkButton
    Friend WithEvents picOriginal As DarkPictureBox
    Friend WithEvents picGenerated As DarkPictureBox
    Friend WithEvents lblOriginal As Label
    Friend WithEvents lblGenerated As Label
    Friend WithEvents lblMatch As Label
    Friend WithEvents lblStatus As Label
    Friend WithEvents bar As DarkProgressBar
    Friend WithEvents txtLog As DarkLog
    Friend WithEvents chkLogAutoScroll As DarkCheckBox
    Friend WithEvents btnClearLog As DarkButton
    Private rootLayout As DarkReviewLayout
    Private config As DarkTable
    Private images As DarkTable
    Private actions As DarkFlow
    Friend optionsPanel As DarkTable
    Friend helpTips As ToolTip
    Friend btnToggleSetup As DarkButton
    Friend btnToggleLog As DarkButton
    Private logPanel As Panel
    Private logHeader As DarkTable
    Private logActions As DarkFlow
    Friend logSplitter As DarkLogSplitter
    Private preferredLogHeight As Integer = MinimumLogHeight
    Private logDragStartY As Integer
    Private logDragStartHeight As Integer
    Private logDragPendingHeight As Integer
    Private logDragPending As Boolean
    Private logDragTimer As System.Windows.Forms.Timer
    Private adjustingLog As Boolean
    Private setupCollapsed As Boolean
    Private logCollapsed As Boolean
    Private adjustingToolbars As Boolean

    ' All layout measurements are logical pixels at 96 DPI.
    ' The form's DPI autoscaling scales absolute row and column styles.
    Private Const PathRowHeight As Integer = 39
    Private Const PathsHeight As Integer = PathRowHeight * 3 + 4
    Private Const SettingsHeight As Integer = 96
    Private Const ToolbarHeight As Integer = 48
    Private Const MinimumLogHeight As Integer = 92
    Private Const MinimumPreviewRowHeight As Integer = 190
    Private Const LogSplitterHeight As Integer = 8
    Private Const LogSplitterRow As Integer = 7
    Private Const LogRow As Integer = 8

    <System.Diagnostics.DebuggerNonUserCode>
    Protected Overrides Sub Dispose(disposing As Boolean)
        Try
            If disposing Then
                Me.draggingLogSplitter = False
                Me.logDragPending = False
                Me.logDragTimer?.Stop()
                Me.previewTimer.Dispose()
                Me.indexProgressTimer.Dispose()
                If Me.picOriginal IsNot Nothing AndAlso Me.picOriginal.BackgroundImage IsNot Nothing Then
                    Dim image As Image = Me.picOriginal.BackgroundImage
                    Me.picOriginal.BackgroundImage = Nothing
                    image.Dispose()
                End If
                If Me.picGenerated IsNot Nothing AndAlso Me.picGenerated.BackgroundImage IsNot Nothing Then
                    Dim image As Image = Me.picGenerated.BackgroundImage
                    Me.picGenerated.BackgroundImage = Nothing
                    image.Dispose()
                End If
                If Me.components IsNot Nothing Then Me.components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    <System.Diagnostics.DebuggerStepThrough>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Me.SuspendLayout()
        Me.Font = New Font("Segoe UI", 10.75F, FontStyle.Regular, GraphicsUnit.Point)
        Me.BackColor = DarkTheme.Window
        Me.ForeColor = DarkTheme.TextColor
        Me.DoubleBuffered = True
        Me.SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        Me.ClientSize = New Size(1440, 900)
        Me.MinimumSize = New Size(1100, 760)
        Me.Text = ApplicationDataPaths.ProductName
        Me.Icon = ApplicationIcon.SharedIcon
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.WindowState = FormWindowState.Normal
        Me.KeyPreview = True

        ' Only the preview row expands vertically. Never measure a nested Fill panel
        ' to determine the height of the path fields or the settings section.
        Me.rootLayout = New DarkReviewLayout With {.Dock = DockStyle.Fill, .AutoSize = False, .Padding = New Padding(8), .ColumnCount = 1, .RowCount = 9}
        Me.rootLayout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, PathsHeight))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, SettingsHeight))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, ToolbarHeight))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 48))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, ToolbarHeight))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, 38))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, LogSplitterHeight))
        Me.rootLayout.RowStyles.Add(New RowStyle(SizeType.Absolute, MinimumLogHeight))
        Me.rootLayout.SuspendLayout()

        Me.config = New DarkTable With {.Dock = DockStyle.Fill, .AutoSize = False, .ColumnCount = 4, .RowCount = 3, .Margin = New Padding(0, 0, 0, 4)}
        Me.config.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Me.config.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Me.config.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 124))
        Me.config.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        For i As Integer = 0 To 2
            Me.config.RowStyles.Add(New RowStyle(SizeType.Absolute, PathRowHeight))
        Next
        Me.txtOriginals = New DarkTextBox()
        Me.txtGenerated = New DarkTextBox()
        Me.txtModel = New DarkTextBox()
        Me.btnOriginals = New DarkButton()
        Me.btnGenerated = New DarkButton()
        Me.btnModel = New DarkButton()
        Me.AddPathRow(0, "Original image folder", Me.txtOriginals, Me.btnOriginals)
        Me.AddPathRow(1, "Unidentified image folder", Me.txtGenerated, Me.btnGenerated)
        Me.AddPathRow(2, "Image recognition model (.onnx)", Me.txtModel, Me.btnModel)
        Me.chkOriginalSubfolders = New DarkCheckBox With {.Text = "Include subfolders", .Checked = True, .AccessibleName = "Include subfolders of the original image folder", .Anchor = AnchorStyles.Left, .BackColor = DarkTheme.Window, .Margin = New Padding(8, 2, 4, 2), .TabIndex = 3}
        Me.chkGeneratedSubfolders = New DarkCheckBox With {.Text = "Include subfolders", .Checked = True, .AccessibleName = "Include subfolders of the unidentified image folder", .Anchor = AnchorStyles.Left, .BackColor = DarkTheme.Window, .Margin = New Padding(8, 2, 4, 2), .TabIndex = 7}
        Me.config.Controls.Add(Me.chkOriginalSubfolders, 3, 0)
        Me.config.Controls.Add(Me.chkGeneratedSubfolders, 3, 1)

        Me.optionsPanel = New DarkTable With {.Dock = DockStyle.Fill, .AutoSize = False, .ColumnCount = 2, .RowCount = 1, .Margin = New Padding(0, 0, 0, 4)}
        Me.optionsPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        Me.optionsPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        Me.optionsPanel.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.chkGpu = New DarkCheckBox With {.Text = "Use graphics card (GPU)", .Checked = True, .Margin = New Padding(3, 2, 6, 2)}
        Me.numDevice = New DarkNumberBox With {.Minimum = 0, .Maximum = 16, .Value = 0, .Margin = New Padding(3, 1, 3, 1)}
        Me.numTopK = New DarkNumberBox With {.Minimum = 1, .Maximum = 999, .Value = 50, .Margin = New Padding(3, 1, 3, 1)}
        Dim gpuSettings As DarkTable = SettingGroup("Processing acceleration", New Control() {Me.chkGpu, InlineLabel("Graphics card index:"), Me.numDevice})
        Dim searchSettings As DarkTable = SettingGroup("Image matching", New Control() {InlineLabel("Maximum original matches per image:"), Me.numTopK})
        Me.chkSkipAlreadyNamed = New DarkCheckBox With {.Text = "Skip images with matching filenames", .Checked = True, .AutoSize = True, .Anchor = AnchorStyles.Left, .Margin = New Padding(3, 1, 3, 1), .TabIndex = 2}
        searchSettings.RowCount = 3
        searchSettings.RowStyles.Add(New RowStyle(SizeType.Absolute, 28))
        searchSettings.Controls.Add(Me.chkSkipAlreadyNamed, 0, 2)
        gpuSettings.Margin = New Padding(3, 0, 3, 0)
        searchSettings.Margin = New Padding(3, 0, 3, 0)
        Me.optionsPanel.Controls.Add(gpuSettings, 0, 0)
        Me.optionsPanel.Controls.Add(searchSettings, 1, 0)

        Dim scanCommands As New DarkFlow With {.Dock = DockStyle.Fill, .AutoSize = False, .WrapContents = True}
        Me.btnStart = New DarkButton With {.Text = "Scan images", .Glyph = ButtonGlyph.Search, .AccentColor = DarkTheme.Blue}
        Me.btnCancel = New DarkButton With {.Text = "Stop scan", .Glyph = ButtonGlyph.StopSquare, .AccentColor = DarkTheme.Red}
        Me.btnLog = New DarkButton With {.Text = "Open log folder", .Glyph = ButtonGlyph.LogFolder}
        Me.btnReset = New DarkButton With {.Text = "Reset database…", .Glyph = ButtonGlyph.Reset}
        Me.btnToggleSetup = New DarkButton With {.Text = "Hide setup", .Glyph = ButtonGlyph.Collapse}
        Me.btnToggleLog = New DarkButton With {.Text = "Hide log", .Glyph = ButtonGlyph.HideLog}
        AddToolbarButtons(scanCommands, New DarkButton() {Me.btnStart, Me.btnCancel, Me.btnLog, Me.btnReset, Me.btnToggleSetup, Me.btnToggleLog})
        AddHandler Me.btnToggleSetup.Click, AddressOf Me.ToggleSetup
        AddHandler Me.btnToggleLog.Click, AddressOf Me.ToggleLog

        Me.images = New DarkTable With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2, .Margin = New Padding(0, 3, 0, 0)}
        Me.images.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        Me.images.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
        Me.images.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))
        Me.images.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.picOriginal = New DarkPictureBox()
        Me.picGenerated = New DarkPictureBox()
        Me.lblOriginal = New Label()
        Me.lblGenerated = New Label()
        SetupPreview(Me.picOriginal, Me.lblOriginal, "Suggested original image — no image")
        SetupPreview(Me.picGenerated, Me.lblGenerated, "Unidentified image — no image")
        Me.images.Controls.Add(Me.lblOriginal, 0, 0)
        Me.images.Controls.Add(Me.lblGenerated, 1, 0)
        Me.images.Controls.Add(Me.picOriginal, 0, 1)
        Me.images.Controls.Add(Me.picGenerated, 1, 1)

        Me.lblMatch = New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Text = "Scan your image folders to review suggested matches.", .AutoEllipsis = True, .UseMnemonic = False, .ForeColor = DarkTheme.TextColor, .Margin = New Padding(3, 2, 3, 2)}
        Me.actions = New DarkFlow With {.Dock = DockStyle.Fill, .AutoSize = False, .WrapContents = True}
        Me.btnAccept = New DarkButton With {.Text = "Accept (rename unidentified image)", .Glyph = ButtonGlyph.Accept, .AccentColor = DarkTheme.Green}
        Me.btnReject = New DarkButton With {.Text = "Reject (next original)", .Glyph = ButtonGlyph.Reject, .AccentColor = DarkTheme.Red}
        Me.btnPrevious = New DarkButton With {.Text = "Previous original", .Glyph = ButtonGlyph.Previous}
        Me.btnSkip = New DarkButton With {.Text = "Skip unidentified image", .Glyph = ButtonGlyph.NextImage, .AccentColor = DarkTheme.Amber}
        Me.btnUndo = New DarkButton With {.Text = "Undo last acceptance", .Glyph = ButtonGlyph.Undo}
        Me.btnPreviousImage = New DarkButton With {.Text = "Previous unidentified image", .Glyph = ButtonGlyph.PreviousImage}
        AddToolbarButtons(Me.actions, New DarkButton() {Me.btnAccept, Me.btnReject, Me.btnPrevious, Me.btnSkip, Me.btnPreviousImage, Me.btnUndo})

        Dim statusPanel As New DarkTable With {.Dock = DockStyle.Fill, .AutoSize = False, .ColumnCount = 1, .RowCount = 2, .Margin = New Padding(0, 0, 0, 2)}
        statusPanel.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        statusPanel.RowStyles.Add(New RowStyle(SizeType.Absolute, 22))
        statusPanel.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.lblStatus = New Label With {.Dock = DockStyle.Fill, .AutoEllipsis = True, .Text = "Ready to scan", .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = DarkTheme.Muted, .UseMnemonic = False, .Margin = System.Windows.Forms.Padding.Empty}
        Me.bar = New DarkProgressBar With {.Dock = DockStyle.Fill, .Margin = System.Windows.Forms.Padding.Empty}
        statusPanel.Controls.Add(Me.lblStatus, 0, 0)
        statusPanel.Controls.Add(Me.bar, 0, 1)

        ' Coalesce mouse movements into at most one layout update per timer tick.
        Me.logDragTimer = New System.Windows.Forms.Timer(Me.components) With {.Interval = 25}
        AddHandler Me.logDragTimer.Tick, AddressOf Me.LogDragTimerTick
        Me.logSplitter = New DarkLogSplitter With {.Dock = DockStyle.Fill}
        AddHandler Me.logSplitter.MouseDown, AddressOf Me.LogSplitterMouseDown
        AddHandler Me.logSplitter.MouseMove, AddressOf Me.LogSplitterMouseMove
        AddHandler Me.logSplitter.MouseUp, AddressOf Me.LogSplitterMouseUp
        AddHandler Me.logSplitter.MouseCaptureChanged, AddressOf Me.LogSplitterCaptureChanged
        AddHandler Me.logSplitter.KeyDown, AddressOf Me.LogSplitterKeyDown
        ' A docked panel gives the log the remaining height directly, without a
        ' second table performing its own percentage-based vertical allocation.
        Me.logPanel = New Panel With {.Dock = DockStyle.Fill, .AutoSize = False, .BackColor = DarkTheme.Window, .Margin = System.Windows.Forms.Padding.Empty, .TabStop = False}
        Me.logHeader = New DarkTable With {.Dock = DockStyle.Top, .Height = 30, .AutoSize = False, .ColumnCount = 2, .RowCount = 1, .BackColor = DarkTheme.Surface, .Margin = System.Windows.Forms.Padding.Empty}
        Me.logHeader.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Me.logHeader.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Me.logHeader.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Me.logHeader.Controls.Add(New Label With {.Text = "Activity log", .Dock = DockStyle.Fill, .ForeColor = DarkTheme.Muted, .TextAlign = ContentAlignment.MiddleLeft, .Margin = System.Windows.Forms.Padding.Empty}, 0, 0)
        Me.logActions = New DarkFlow With {.Dock = DockStyle.Fill, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .WrapContents = False, .BackColor = DarkTheme.Surface, .Margin = System.Windows.Forms.Padding.Empty, .TabStop = False}
        Me.chkLogAutoScroll = New DarkCheckBox With {.Text = "Auto-scroll", .Checked = True, .Anchor = AnchorStyles.Left, .Margin = New Padding(3, 1, 8, 1), .TabIndex = 0}
        Me.btnClearLog = New DarkButton With {.Text = "Clear log", .Glyph = ButtonGlyph.ClearLog, .Padding = New Padding(8, 2, 8, 2), .Margin = New Padding(3, 1, 3, 1), .TabIndex = 1}
        Me.logActions.Controls.AddRange(New Control() {Me.chkLogAutoScroll, Me.btnClearLog})
        Me.logHeader.Controls.Add(Me.logActions, 1, 0)
        Me.txtLog = New DarkLog With {.Dock = DockStyle.Fill, .Margin = System.Windows.Forms.Padding.Empty}
        ' Docking is processed in reverse z-order: reserve the header first.
        Me.logPanel.Controls.Add(Me.txtLog)
        Me.logPanel.Controls.Add(Me.logHeader)
        Me.rootLayout.Controls.Add(Me.config, 0, 0)
        Me.rootLayout.Controls.Add(Me.optionsPanel, 0, 1)
        Me.rootLayout.Controls.Add(scanCommands, 0, 2)
        Me.rootLayout.Controls.Add(Me.images, 0, 3)
        Me.rootLayout.Controls.Add(Me.lblMatch, 0, 4)
        Me.rootLayout.Controls.Add(Me.actions, 0, 5)
        Me.rootLayout.Controls.Add(statusPanel, 0, 6)
        Me.rootLayout.Controls.Add(Me.logSplitter, 0, LogSplitterRow)
        Me.rootLayout.Controls.Add(Me.logPanel, 0, LogRow)
        Me.Controls.Add(Me.rootLayout)
        Me.rootLayout.TabIndex = 0
        Me.rootLayout.TabStop = False
        SetTabOrder(Me.config, Me.optionsPanel, scanCommands, Me.images, Me.lblMatch, Me.actions, statusPanel, Me.logSplitter, Me.logPanel)
        SetTabOrder(gpuSettings, searchSettings)
        SetTabOrder(Me.lblOriginal, Me.lblGenerated, Me.picOriginal, Me.picGenerated)
        SetTabOrder(Me.lblStatus, Me.bar)
        Me.logHeader.TabIndex = 0
        Me.txtLog.TabIndex = 1
        Me.InitializeHelp()
        Me.AutoScaleDimensions = New SizeF(96, 96)
        Me.AutoScaleMode = AutoScaleMode.Dpi
        Me.rootLayout.ResumeLayout(True)
        Me.ResumeLayout(True)
        AddHandler Me.rootLayout.SizeChanged, AddressOf Me.ToolbarLayoutChanged
        Me.AdjustToolbarRows()
    End Sub

    Private Sub ToolbarLayoutChanged(sender As Object, e As EventArgs)
        Me.AdjustToolbarRows()
    End Sub

    Private Sub AdjustToolbarRows()
        If Me.adjustingToolbars OrElse Me.rootLayout Is Nothing Then Return
        Me.adjustingToolbars = True
        Try
            Dim availableWidth As Integer = Me.rootLayout.ClientSize.Width - Me.rootLayout.Padding.Horizontal
            If availableWidth <= 0 Then Return
            For Each rowIndex As Integer In New Integer() {2, 5}
                Dim toolbar As DarkFlow = TryCast(Me.rootLayout.GetControlFromPosition(0, rowIndex), DarkFlow)
                If toolbar Is Nothing Then Continue For
                Dim widthLimit As Integer = Math.Max(1, availableWidth - toolbar.Margin.Horizontal - toolbar.Padding.Horizontal)
                Dim rowWidth As Integer = 0
                Dim lineHeight As Integer = 0
                Dim requiredHeight As Integer = toolbar.Padding.Vertical + toolbar.Margin.Vertical
                For Each child As Control In toolbar.Controls
                    Dim preferred As Size = child.GetPreferredSize(System.Drawing.Size.Empty)
                    Dim itemWidth As Integer = preferred.Width + child.Margin.Horizontal
                    Dim itemHeight As Integer = preferred.Height + child.Margin.Vertical
                    If rowWidth > 0 AndAlso rowWidth + itemWidth > widthLimit Then
                        requiredHeight += lineHeight
                        rowWidth = 0
                        lineHeight = 0
                    End If
                    rowWidth += itemWidth
                    lineHeight = Math.Max(lineHeight, itemHeight)
                Next
                requiredHeight += lineHeight + DarkTheme.Scale(Me, 4)
                Dim height As Integer = Math.Max(DarkTheme.Scale(Me, ToolbarHeight), requiredHeight)
                If Math.Abs(Me.rootLayout.RowStyles(rowIndex).Height - height) > 0.5F Then Me.rootLayout.RowStyles(rowIndex).Height = height
            Next
            ' Measure the actual toolbar controls at the current font and DPI.
            ' The log header must not take more than this required height.
            Dim headerHeight As Integer = 0
            For Each child As Control In Me.logActions.Controls
                headerHeight = Math.Max(headerHeight, child.GetPreferredSize(System.Drawing.Size.Empty).Height + child.Margin.Vertical)
            Next
            headerHeight += Me.logActions.Padding.Vertical + Me.logActions.Margin.Vertical
            headerHeight = Math.Max(DarkTheme.Scale(Me, 30), headerHeight)
            If Me.logHeader.Height <> headerHeight Then Me.logHeader.Height = headerHeight
        Finally
            Me.adjustingToolbars = False
        End Try
        Me.ApplyLogHeight()
    End Sub

    Private Sub AddPathRow(rowIndex As Integer, title As String, field As DarkTextBox, button As DarkButton)
        Me.config.Controls.Add(New Label With {.Text = title, .AutoSize = True, .Anchor = AnchorStyles.Left, .ForeColor = DarkTheme.Muted, .Margin = New Padding(3, 3, 12, 3), .TabIndex = rowIndex * 4, .TabStop = False}, 0, rowIndex)
        Dim frame As New DarkFrame With {.Dock = DockStyle.Fill, .AutoSize = False, .Padding = New Padding(8, 5, 8, 3), .Margin = New Padding(3, 2, 3, 2), .TabIndex = rowIndex * 4 + 1, .TabStop = False}
        field.Multiline = False
        field.AutoSize = True
        field.Dock = DockStyle.Top
        field.AccessibleName = title
        field.TabIndex = 0
        field.TabStop = True
        frame.Controls.Add(field)
        Me.config.Controls.Add(frame, 1, rowIndex)
        button.Text = "Browse…"
        button.Glyph = ButtonGlyph.Folder
        button.AutoSize = False
        button.Padding = New Padding(6, 2, 6, 2)
        button.Margin = New Padding(3, 2, 3, 2)
        button.Dock = DockStyle.Fill
        button.AccessibleName = "Browse for " & title.ToLowerInvariant()
        button.TabIndex = rowIndex * 4 + 2
        button.TabStop = True
        Me.config.Controls.Add(button, 2, rowIndex)
    End Sub

    Private Shared Function InlineLabel(caption As String) As Label
        Return New Label With {.Text = caption, .AutoSize = True, .ForeColor = DarkTheme.TextColor, .Margin = New Padding(3, 6, 2, 2)}
    End Function

    Private Shared Function SettingGroup(title As String, fields As Control()) As DarkTable
        Dim group As New DarkTable With {.Dock = DockStyle.Fill, .BackColor = DarkTheme.Surface, .AutoSize = False, .ColumnCount = 1, .RowCount = 2, .Padding = New Padding(8, 3, 8, 3)}
        group.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        group.RowStyles.Add(New RowStyle(SizeType.Absolute, 23))
        group.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        group.Controls.Add(New Label With {.Text = title, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .ForeColor = DarkTheme.Muted, .Margin = New Padding(3, 0, 3, 0)}, 0, 0)
        Dim row As New DarkFlow With {.Dock = DockStyle.Fill, .AutoSize = False, .WrapContents = False, .BackColor = DarkTheme.Surface, .TabIndex = 1, .TabStop = False}
        row.Controls.AddRange(fields)
        SetTabOrder(fields)
        group.Controls.Add(row, 0, 1)
        Return group
    End Function

    Private Shared Sub AddToolbarButtons(container As DarkFlow, buttons As DarkButton())
        For Each button As DarkButton In buttons
            button.TabIndex = container.Controls.Count
            button.TabStop = True
            button.Padding = New Padding(8, 4, 8, 4)
            button.Margin = New Padding(3, 3, 4, 3)
            container.Controls.Add(button)
        Next
    End Sub

    Private Shared Sub SetTabOrder(ParamArray controls As Control())
        For i As Integer = 0 To controls.Length - 1
            controls(i).TabIndex = i
            If TypeOf controls(i) Is Label OrElse TypeOf controls(i) Is Panel OrElse TypeOf controls(i) Is PictureBox Then controls(i).TabStop = False
        Next
    End Sub

    Private Sub ToggleSetup(sender As Object, e As EventArgs)
        Me.setupCollapsed = Not Me.setupCollapsed
        Me.rootLayout.SuspendLayout()
        Try
            Me.config.Visible = Not Me.setupCollapsed
            Me.optionsPanel.Visible = Not Me.setupCollapsed
            Me.rootLayout.RowStyles(0).Height = If(Me.setupCollapsed, 0, DarkTheme.Scale(Me, PathsHeight))
            Me.rootLayout.RowStyles(1).Height = If(Me.setupCollapsed, 0, DarkTheme.Scale(Me, SettingsHeight))
            Me.btnToggleSetup.Text = If(Me.setupCollapsed, "Show setup", "Hide setup")
            Me.btnToggleSetup.Glyph = If(Me.setupCollapsed, ButtonGlyph.Expand, ButtonGlyph.Collapse)
            Me.AdjustToolbarRows()
        Finally
            Me.rootLayout.ResumeLayout(True)
        End Try
    End Sub

    Private Sub ToggleLog(sender As Object, e As EventArgs)
        Me.logCollapsed = Not Me.logCollapsed
        Me.rootLayout.SuspendLayout()
        Try
            If Me.logSplitter.Capture Then Me.logSplitter.Capture = False
            Me.logSplitter.Visible = Not Me.logCollapsed
            Me.logPanel.Visible = Not Me.logCollapsed
            Me.ApplyLogHeight()
            Me.btnToggleLog.Text = If(Me.logCollapsed, "Show log", "Hide log")
            Me.btnToggleLog.Glyph = If(Me.logCollapsed, ButtonGlyph.ShowLog, ButtonGlyph.HideLog)
            Me.AdjustToolbarRows()
        Finally
            Me.rootLayout.ResumeLayout(True)
        End Try
    End Sub

    ' Only the log row is resized; the percentage-based image row receives the rest.
    Private Sub ApplyLogHeight()
        If Me.adjustingLog OrElse Me.rootLayout Is Nothing OrElse Me.rootLayout.RowStyles.Count <= LogRow Then Return
        Me.adjustingLog = True
        Try
            Dim splitterHeight As Integer = If(Me.logCollapsed, 0, DarkTheme.Scale(Me, LogSplitterHeight))
            Dim fixedHeight As Integer = Me.rootLayout.Padding.Vertical + splitterHeight
            For i As Integer = 0 To LogSplitterRow - 1
                Dim style As RowStyle = Me.rootLayout.RowStyles(i)
                If style.SizeType = SizeType.Absolute Then fixedHeight += CInt(style.Height)
            Next
            Dim maximum As Integer = Math.Max(0, Me.rootLayout.ClientSize.Height - fixedHeight - DarkTheme.Scale(Me, MinimumPreviewRowHeight))
            Dim minimum As Integer = Math.Min(maximum, DarkTheme.Scale(Me, MinimumLogHeight))
            Dim desired As Integer = If(Me.logCollapsed, 0, Math.Clamp(DarkTheme.Scale(Me, Me.preferredLogHeight), minimum, maximum))
            If Me.rootLayout.RowStyles(LogSplitterRow).Height <> splitterHeight Then Me.rootLayout.RowStyles(LogSplitterRow).Height = splitterHeight
            If Me.rootLayout.RowStyles(LogRow).Height <> desired Then Me.rootLayout.RowStyles(LogRow).Height = desired
        Finally
            Me.adjustingLog = False
        End Try
    End Sub

    ' The desired height is kept in logical pixels so it survives DPI changes and hiding the log.
    Friend Sub ResizeActivityLog(height As Integer)
        Dim previousHeight As Single = Me.rootLayout.RowStyles(LogRow).Height
        Me.preferredLogHeight = Math.Max(MinimumLogHeight, CInt(Math.Round(CDbl(height) * 96.0 / Me.DeviceDpi)))
        ' Changing RowStyle.Height already requests layout. Batch the changes rather
        ' than performing a second explicit layout after the automatic one.
        Me.rootLayout.SuspendLayout()
        Try
            Me.ApplyLogHeight()
        Finally
            Me.rootLayout.ResumeLayout(True)
        End Try
        Dim actualHeight As Single = Me.rootLayout.RowStyles(LogRow).Height
        ' Store the actual clamped height, not an unattainable drag position.
        Me.preferredLogHeight = Math.Max(MinimumLogHeight, CInt(Math.Round(CDbl(actualHeight) * 96.0 / Me.DeviceDpi)))
        If previousHeight <> actualHeight Then Me.rootLayout.RepaintChildren()
    End Sub

    Private Sub LogSplitterMouseDown(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left OrElse Me.logCollapsed Then Return
        Me.logSplitter.Focus()
        Me.logDragStartY = Me.logSplitter.PointToScreen(e.Location).Y
        Me.logDragStartHeight = CInt(Me.rootLayout.RowStyles(LogRow).Height)
        Me.logDragTimer.Stop()
        Me.logDragPending = False
        Me.draggingLogSplitter = True
        Me.previewTimer.Stop()
        Me.logSplitter.Capture = True
    End Sub

    Private Sub LogSplitterMouseMove(sender As Object, e As MouseEventArgs)
        If Not Me.draggingLogSplitter OrElse Not Me.logSplitter.Capture Then Return
        Me.QueueLogDrag(System.Windows.Forms.Cursor.Position.Y)
        ' Do not restart an enabled timer: continuous motion must still repaint live.
        If Not Me.logDragTimer.Enabled Then Me.logDragTimer.Start()
    End Sub

    Private Sub QueueLogDrag(screenY As Integer)
        Me.logDragPendingHeight = Me.logDragStartHeight + Me.logDragStartY - screenY
        Me.logDragPending = True
    End Sub

    Private Sub FlushLogDrag()
        Me.logDragTimer.Stop()
        If Not Me.logDragPending Then Return
        Me.logDragPending = False
        If Me.logCollapsed OrElse Me.IsDisposed OrElse Me.Disposing Then Return
        Me.ResizeActivityLog(Me.logDragPendingHeight)
    End Sub

    Private Sub LogDragTimerTick(sender As Object, e As EventArgs)
        If Not Me.draggingLogSplitter OrElse Not Me.logSplitter.Capture Then
            Me.logDragTimer.Stop()
            Return
        End If
        Me.FlushLogDrag()
    End Sub

    Private Sub LogSplitterMouseUp(sender As Object, e As MouseEventArgs)
        If e.Button <> MouseButtons.Left OrElse Not Me.draggingLogSplitter Then Return
        ' Commit the final cursor position even when the last timer tick is pending.
        Me.QueueLogDrag(System.Windows.Forms.Cursor.Position.Y)
        Me.FlushLogDrag()
        Me.logSplitter.Capture = False
    End Sub

    Private Sub LogSplitterCaptureChanged(sender As Object, e As EventArgs)
        If Not Me.draggingLogSplitter OrElse Me.logSplitter.Capture Then Return
        Me.FlushLogDrag()
        Me.draggingLogSplitter = False
        Me.SchedulePreviewRefresh()
    End Sub

    Private Sub LogSplitterKeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Up AndAlso e.KeyCode <> Keys.Down Then Return
        Dim delta As Integer = DarkTheme.Scale(Me, If(e.KeyCode = Keys.Up, 16, -16))
        Me.ResizeActivityLog(CInt(Me.rootLayout.RowStyles(LogRow).Height) + delta)
        e.Handled = True
        e.SuppressKeyPress = True
    End Sub

    Private Shared Sub SetupPreview(picture As DarkPictureBox, label As Label, caption As String)
        picture.Dock = DockStyle.Fill
        picture.Margin = New Padding(3, 0, 3, 3)
        picture.AccessibleName = caption
        picture.TabStop = False
        label.Dock = DockStyle.Fill
        label.TextAlign = ContentAlignment.MiddleCenter
        label.Text = caption
        label.BackColor = DarkTheme.Surface
        label.ForeColor = DarkTheme.TextColor
        label.AutoEllipsis = True
        label.UseMnemonic = False
        label.Margin = New Padding(3, 0, 3, 0)
    End Sub

    ''' <summary>Associates concise usage guidance with the form controls.</summary>
    Private Sub InitializeHelp()
        Me.helpTips = New ToolTip(Me.components) With {.OwnerDraw = True, .ShowAlways = True, .InitialDelay = 450, .ReshowDelay = 100, .AutoPopDelay = 16000}
        AddHandler Me.helpTips.Popup, Sub(sender As Object, e As PopupEventArgs)
                                       Dim picture As PictureBox = TryCast(e.AssociatedControl, PictureBox)
                                       If picture IsNot Nothing AndAlso picture.BackgroundImage IsNot Nothing Then
                                           e.Cancel = True
                                           Return
                                       End If
                                       Dim message As String = Me.helpTips.GetToolTip(e.AssociatedControl)
                                       Dim measuredSize As Size = TextRenderer.MeasureText(message, Me.Font, New Size(DarkTheme.Scale(Me, 480), 4096), TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
                                       e.ToolTipSize = New Size(measuredSize.Width + DarkTheme.Scale(Me, 16), measuredSize.Height + DarkTheme.Scale(Me, 12))
                                   End Sub
        AddHandler Me.helpTips.Draw, Sub(sender As Object, e As DrawToolTipEventArgs)
                                      e.Graphics.Clear(DarkTheme.Surface)
                                      DarkTheme.Outline(e.Graphics, e.Bounds, DarkTheme.HoverBorder)
                                      Dim bounds As Rectangle = Rectangle.Inflate(e.Bounds, -DarkTheme.Scale(Me, 8), -DarkTheme.Scale(Me, 6))
                                      TextRenderer.DrawText(e.Graphics, e.ToolTipText, Me.Font, bounds, DarkTheme.TextColor, TextFormatFlags.WordBreak Or TextFormatFlags.NoPrefix)
                                  End Sub
        Me.Help(Me.txtOriginals, "Folder containing the original reference images. Enable Include subfolders to search recursively. These files are never renamed or deleted.")
        Me.Help(Me.btnOriginals, "Choose the folder containing the original reference images.")
        Me.Help(Me.txtGenerated, "Folder containing unidentified images to identify and rename. Enable Include subfolders to search recursively. Only accepted unidentified files are renamed.")
        Me.Help(Me.btnGenerated, "Choose the folder containing the unidentified images.")
        Me.Help(Me.chkOriginalSubfolders, "Search the original image folder and all of its subfolders. When unchecked, only images directly inside the selected folder are indexed. Junctions and symbolic links are excluded.")
        Me.Help(Me.chkGeneratedSubfolders, "Search the unidentified image folder and all of its subfolders. When unchecked, only images directly inside the selected folder are reviewed. Renamed files stay in their own folders. Junctions and symbolic links are excluded.")
        Me.Help(Me.txtModel, "Local DINOv2 image recognition model. Download-ModelAndBuild.ps1 downloads the compatible ONNX model. No online image processing is required.")
        Me.Help(Me.btnModel, "Choose the local ONNX image recognition model file.")
        Me.Help(Me.chkGpu, "Use a DirectX 12 graphics card via DirectML to speed up recognition. If GPU initialization fails, the application uses the CPU and logs the reason.")
        Me.numDevice.SetHelp(Me.helpTips, "Zero-based graphics card index used by DirectML (0 is the first DXGI graphics adapter). Leave at 0 for a typical single-GPU PC. Not a network adapter.")
        Me.numTopK.SetHelp(Me.helpTips, "Maximum number of original images shortlisted and ranked for each unidentified image. Rejecting a match shows the next one. Higher values may help difficult matches but require more processing. Range: 1–999. Default: 50. With 1, rejecting the only match moves to the next unidentified image.")
        Me.Help(Me.chkSkipAlreadyNamed, "Automatically skip an unidentified image when the highest-ranked original has the same base filename followed by a positive numeric suffix. Uncheck to review those matches manually. Existing filenames are protected in both modes. An undone confirmation is always eligible for review.")
        Me.Help(Me.btnStart, "Find unidentified images that have not yet been accepted, then index the selected originals and start reviewing matches. Each folder follows its own Include subfolders setting. Existing image features are reused.")
        Me.Help(Me.btnCancel, "Stop the current scan or review without deleting cached image features or undoing completed renames. A running inference may need to finish first.")
        Me.Help(Me.btnLog, "Open the local data folder containing activity.log, the matching database and reset backups.")
        Me.Help(Me.btnToggleSetup, "Show or hide the folder and recognition settings to give the two image previews more room. This does not change settings or stop a scan.")
        Me.Help(Me.btnToggleLog, "Show or hide the activity log to give the image previews more room. Logging continues while hidden.")
        Me.Help(Me.btnReset, "Stop processing, clear previews and reset the recognition cache and accepted/undo history. A database backup is saved first. Previously renamed files keep their current names.")
        Me.UpdatePreviewHelp(Me.picOriginal)
        Me.UpdatePreviewHelp(Me.picGenerated)
        Me.Help(Me.logSplitter, "Drag up to show more of the activity log or down to give the images more room. When focused, use the Up and Down arrow keys.")
        Me.Help(Me.lblMatch, "Suggested match rank, visual similarity scores and proposed new filename. Scores measure similarity, not probability of a correct match.")
        Me.Help(Me.btnAccept, "Confirm that the left image is the source of the right image. Keep the existing filename if it already follows the original name and numeric suffix; otherwise rename the unidentified image and continue.")
        Me.Help(Me.btnReject, "Reject this suggested original. Keep the current unidentified image on the right and show the next ranked original on the left. If none remain, continue to the next unidentified image.")
        Me.Help(Me.btnPrevious, "Return to the previous suggested original for this same unidentified image.")
        Me.Help(Me.btnSkip, "Leave this unidentified image unchanged and continue to the next file. During the review, you can revisit it using Previous unidentified image. Navigation between unidentified images always starts at the highest-ranked original. After completion, start a new review.")
        Me.Help(Me.btnPreviousImage, "Return to the previous unaccepted unidentified image, starting with its highest-ranked original. Accepted images are excluded until you undo their acceptance.")
        Me.Help(Me.btnUndo, "Undo the most recent accepted match in this running application. Restore its previous filename if it was renamed, or withdraw its confirmation if the filename was kept. Both images are shown before you confirm.")
        Me.Help(Me.bar, "Progress through the current indexing or review stage.")
        Me.Help(Me.txtLog, "Scroll with the mouse wheel or drag the scrollbar. Click a line and press Ctrl+C to copy it; Ctrl+A then Ctrl+C copies the retained log. The complete log is in activity.log.")
        Me.Help(Me.chkLogAutoScroll, "Follow the newest activity messages automatically. Turn this off to read older messages without losing your current position.")
        Me.Help(Me.btnClearLog, "Clear the messages currently displayed in the activity log. The saved activity.log history is not deleted.")
    End Sub

    Private Sub Help(control As Control, message As String)
        Me.helpTips.SetToolTip(control, message)
        control.AccessibleDescription = message
    End Sub
End Class
