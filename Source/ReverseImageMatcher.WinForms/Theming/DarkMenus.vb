Option Strict On
Option Explicit On
Option Infer Off

Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms

Namespace Theming
    ''' <summary>Provides a dark context menu with the shared vector-icon margin.</summary>
    Friend Class DarkContextMenu
        Inherits ContextMenuStrip

        ''' <summary>Initializes a dark context menu.</summary>
        Public Sub New()
            Me.Configure()
        End Sub

        ''' <summary>Initializes a dark context menu owned by the supplied component container.</summary>
        ''' <param name="container">The component container that owns this menu.</param>
        Public Sub New(container As IContainer)
            Me.New()
            If container IsNot Nothing Then container.Add(Me)
        End Sub

        ''' <summary>Applies the shared renderer, palette and menu-icon dimensions.</summary>
        Private Sub Configure()
            Me.DoubleBuffered = True
            Me.Renderer = New DarkMenuRenderer()
            Me.BackColor = DarkTheme.Surface
            Me.ForeColor = DarkTheme.TextColor
            Me.ShowImageMargin = True
            Me.ImageScalingSize = New Size(20, 20)
        End Sub
    End Class

    ''' <summary>Provides a dark menu item with an owned vector glyph.</summary>
    Friend Class DarkMenuItem
        Inherits ToolStripMenuItem

        ''' <summary>The glyph currently displayed by this item.</summary>
        Private currentGlyph As ButtonGlyph

        ''' <summary>The bitmap owned by this item for its current glyph.</summary>
        Private ownedImage As Bitmap

        ''' <summary>Gets or sets the vector glyph displayed beside the menu caption.</summary>
        ''' <exception cref="ArgumentOutOfRangeException">The assigned value is not a defined glyph.</exception>
        <DefaultValue(ButtonGlyph.None)>
        Public Property Glyph As ButtonGlyph
            Get
                Return Me.currentGlyph
            End Get
            Set(value As ButtonGlyph)
                If Not [Enum].IsDefined(Of ButtonGlyph)(value) Then Throw New ArgumentOutOfRangeException(NameOf(value))
                If value = Me.currentGlyph Then Return
                Dim replacement As Bitmap = Nothing
                If value <> ButtonGlyph.None Then replacement = ButtonGlyphs.CreateImage(value)
                Dim previous As Bitmap = Me.ownedImage
                Me.currentGlyph = value
                Me.ownedImage = replacement
                Me.Image = replacement
                If previous IsNot Nothing Then previous.Dispose()
            End Set
        End Property

        ''' <summary>Initializes a themed menu item.</summary>
        Public Sub New()
            Me.ForeColor = DarkTheme.TextColor
            Me.BackColor = DarkTheme.Surface
        End Sub

        ''' <summary>Releases the bitmap owned by this item before disposing the base menu item.</summary>
        ''' <param name="disposing">True when managed resources should be released.</param>
        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing AndAlso Me.ownedImage IsNot Nothing Then
                Me.Image = Nothing
                Me.ownedImage.Dispose()
                Me.ownedImage = Nothing
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class
End Namespace
