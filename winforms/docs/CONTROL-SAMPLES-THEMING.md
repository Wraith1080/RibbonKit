# Theme standard WinForms controls with RibbonKit

The **Control Samples → Themed Controls** window shows two ways to use the same
palette. `ApplyChrome` styles the controls already in your form. The sample also
uses `RibbonContentFrame` for padding and a shared outline, and
`RibbonThemedScrollHost` for painted vertical scrollbars. The examples below
use VB.NET and the public `RibbonKit.WinForms` package.

The sample puts **Lists and trees** and **Fields and buttons** in two
tabs beneath a shared toolbar.

## Apply the ribbon palette

Call `ApplyChrome` on your form or the container that holds the controls you
want to theme. Reapply when the ribbon theme changes so light mode, dark mode,
and accent changes reach the controls. Replace `MainRibbon` and
`ContentPanel` with the names on your form. Use `Me` to theme the complete
form. An ordinary WinForms `Form` works for solid surfaces. Mica and Acrylic
use `RibbonForm`.

```vbnet
Imports RibbonKit.WinForms

Private Sub MainForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
    ApplyContentTheme()
End Sub

Private Sub MainRibbon_ThemeChanged(sender As Object, e As EventArgs) _
    Handles MainRibbon.ThemeChanged

    ApplyContentTheme()
End Sub

Private Sub ApplyContentTheme()
    Dim theme = MainRibbon.Theme
    Dim appearance = New RibbonContentAppearance(
        theme, RibbonContentSurface.OptionsDialog, New RibbonFill(theme.Surface))
    RibbonContentTheming.ApplyChrome(ContentPanel, appearance)
End Sub
```

Add any wrappers before the initial call. Call the same method again after
adding controls at runtime. Use `RibbonContentTheming.Apply` when you want
the palette alone.

## Lists, trees, and multiline editors

![The Lists and trees tab with Office 2024 Flat in light mode](images/control-samples-lists.png)

`ApplyChrome` gives a standard `ListBox`, `CheckedListBox`, `TreeView`, or
`ListView` the ribbon palette and outlines existing native borders. Their
item surfaces remain opaque over Mica and Acrylic. Windows still owns item
selection, checked states, node expansion, binding, list headers, and native
scrolling.

The sample puts each native control in a `RibbonThemedScrollHost` and gives
the entire host a `RibbonContentFrame`. The frame surrounds both the items and
the scrollbar. Use the corresponding settings for the control you are adding.

| Control | Sample settings |
| --- | --- |
| `ListBox` | Single-column list with `HorizontalScrollbar = False`. Populate `Items` or use `DataSource`. |
| `CheckedListBox` | Same layout as `ListBox`, with `CheckOnClick = True`. Use `SetItemChecked` or the checked items collection for check state. |
| `TreeView` | Populate `Nodes`. Set `RightToLeftLayout = True` if your RTL UI should mirror the tree. Keep node text within the viewport to use the custom vertical scrollbar. |
| `ListView` | Set `View = View.Details`, `ShowGroups = False`, and `FullRowSelect = True`. Add columns that fit its content width. Set `RightToLeftLayout = True` for mirrored RTL details. |
| Multiline `TextBox` | Set `Multiline = True`, `WordWrap = True`, and `ScrollBars = ScrollBars.Vertical`. Use the same frame and scroll host as the lists. |

Give the host an unparented control. This example moves a list from a
designer-authored panel that is reserved for the list and fills that panel with
the frame. Keep using `ListBox1` for items, events, and bindings.

```vbnet
Private Sub AddListFrame()
    ListWell.Controls.Remove(ListBox1)
    ListWell.Controls.Add(CreateScrollFrame(ListBox1))
End Sub

Private Shared Function CreateScrollFrame(content As Control) As RibbonContentFrame
    Dim frame As New RibbonContentFrame With {.Dock = DockStyle.Fill}
    Dim scrollHost As New RibbonThemedScrollHost(content) With {
        .Dock = DockStyle.Fill,
        .ScrollButtonVisibility = RibbonScrollButtonVisibility.ThemeDefault
    }
    frame.Controls.Add(scrollHost)
    Return frame
End Function
```

`RibbonThemedScrollHost` sets the inner border to `None`, owns the control's
layout, and disables integral-height sizing for list boxes. Keep using the
frame for the outer size, docking, or anchoring. Windows scrollbars are
available for horizontal scrolling and high contrast. The themed vertical
scrollbar uses the Office 2007 and 2010 arrow buttons by default. Set
`ScrollButtonVisibility` to `Visible` or `Hidden` to choose the arrows
explicitly. Try **Fewer items** in the sample to see how the scroll range
affects the thumb.

## Fields and buttons

![The Fields and buttons tab with Office 2024 Flat in light mode](images/control-samples-fields.png)

The sample's single-line editors sit in their own 34-logical-pixel-high
`RibbonContentFrame`. Combo boxes use `Padding(3)` on all sides. Text and
numeric fields use `Padding(8, 3, 8, 3)`. The smaller toolbar combo
frames are 30 logical pixels high. The child stretches to the frame's inner
width and stays vertically centered at its native preferred height. The
frame paints the outer border, hover, and focus states.

| Control | Sample settings |
| --- | --- |
| Single-line `TextBox` | Set `BorderStyle = None` inside the frame. Leave it bordered to use the standalone themed outline. |
| `ComboBox` | Use `DropDownList` for the sample's selection-only behavior. Use `DropDown` if users should be able to type. The helper styles both modes. |
| `NumericUpDown` | Leave it bordered for a standalone themed outline. Use `BorderStyle = None` inside a `RibbonContentFrame`. Set the range with `Minimum` and `Maximum` and center the field using `PreferredHeight`. |
| `Button` | The Apply button uses `FlatStyle.Flat`, `AutoSize = True`, and a minimum height of 34 logical pixels. |
| `CheckBox` and `RadioButton` | Use their standard appearance, left-aligned indicators, and `AutoSize = True`. Put related radio buttons in the same containing control. |
| `Label` | Use `AutoSize = True`, `TextAlign = MiddleLeft`, and a minimum height matching the neighboring field frame. |
| `LinkLabel` | Use its native `Links` and `LinkClicked` members. `ApplyChrome` applies the ribbon palette to normal, active, visited, and disabled links. |
| `GroupBox` | Add it around related fields or list frames. The sample uses an 8-logical-pixel padding. The themed border and caption sit over the parent background in Solid, Mica, and Acrylic. |
| `Panel`, `UserControl`, `TableLayoutPanel`, and `FlowLayoutPanel` | Arrange each group or editor with normal WinForms docking and autosizing. Use `RibbonBackdropPanel` where you want an opaque surface over Mica or Acrylic. |

For forms with a `TabControl`, `ApplyChrome` styles top-aligned tabs with
normal appearance and draw mode, a single header row, and no image list.
Luna Blue raises the active tab above adjacent headers and joins it to the
page under a narrow orange top edge. Windows still handles tab selection.
On Mica and Acrylic, the surrounding area exposes the backdrop while the tabs
and page keep their themed fill. Labels over the material use compatible text
rendering to keep the text and transparent background visible.

Use this helper when constructing framed fields in code. Add the returned
frame to your layout rather than adding the editor separately.

```vbnet
Private Shared Function CreateFieldFrame(field As Control) As RibbonContentFrame
    Dim side = If(TypeOf field Is ComboBox, 3, 8)
    Dim frame As New RibbonContentFrame With {
        .Size = New Size(field.Width + 2 * side, 34),
        .Padding = New Padding(side, 3, side, 3)
    }
    frame.Controls.Add(field)
    AddHandler frame.Layout, Sub(sender, e)
        Dim area = frame.DisplayRectangle
        Dim preferredHeight = field.PreferredSize.Height
        Dim spinner = TryCast(field, NumericUpDown)
        If spinner IsNot Nothing Then preferredHeight = spinner.PreferredHeight

        Dim height = Math.Min(area.Height, preferredHeight)
        Dim bounds = New Rectangle(area.Left, area.Top + (area.Height - height) \ 2,
                                    Math.Max(0, area.Width), height)
        If field.Bounds <> bounds Then field.Bounds = bounds
    End Sub
    frame.PerformLayout()
    Return frame
End Function
```

## Open the sample in Visual Studio

In the Designer Sample project, choose **View Designer** on
**Appearance → ControlSamplesWindow.cs**. If a click on a tab heading selects
`_tabs` in the Properties window, click the heading again to open that page.
Run the sample and open
**Control Samples → Themed Controls** for the scrollbar, live palette switches,
and hover and focus behavior. The main sample window is
`DesignerForm.cs`.

For a newly cloned project, run `winforms/eng/Update-DesignerSample.ps1`
from the repository root before opening the solution. That script builds and
pins the local package used by the sample.
