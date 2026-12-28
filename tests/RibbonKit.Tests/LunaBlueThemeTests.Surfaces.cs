using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Layout;
using RibbonKit.Theming;
using Xunit;
using Shapes = System.Windows.Shapes;

namespace RibbonKit.Tests;

public partial class LunaBlueThemeTests
{
    [Fact]
    public void Luna_selected_crown_joins_the_group_band_and_moves_with_selection() => WithLuna(app =>
    {
        var group = new RibbonGroup
        {
            Header = "Font", ShowDialogLauncher = true, Items = { new RibbonButton { Header = "Copy" } },
        };
        var home = new RibbonTab { Header = "Home", Groups = { group } };
        var tools = new RibbonTab { Header = "Tools", IsContextual = true, ContextualColor = Brushes.LemonChiffon };
        var preview = new RibbonTab { Header = "Print preview", IsModal = true };
        var ribbon = new Ribbon
        {
            Tabs = { home, tools, preview },
            Backstage = new Backstage { Design = RibbonBackstageDesign.Classic2010 },
        };
        DockPanel.SetDock(ribbon, Dock.Top);
        var window = Host(new DockPanel { Children = { ribbon, new Border() } });
        window.Show();
        Layout(window);
        var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
        var notch = Part<Border>(tabs, "PART_ConnectNotch");
        var box = Part<Border>(group, "GroupBox");
        Assert.Equal(new CornerRadius(3), box.CornerRadius);
        Assert.Equal(new Thickness(1), box.BorderThickness);
        var launcher = Part<Button>(group, "PART_DialogLauncher");
        var caption = Part<TextBlock>(group, "GroupCaption");
        foreach (double scale in new[] { 1d, 1.25, 1.5, 2d })
        {
            SetLayoutDpi(window, scale);
            Assert.InRange(Math.Abs(Middle(launcher) - Middle(caption)), 0, 1);
            var header = Part<Border>(home, "HeaderChrome");
            var stops = Assert.IsType<LinearGradientBrush>(header.Background).GradientStops;
            Assert.Equal(Color.FromRgb(255, 155, 24), stops[0].Color);
            Assert.Equal(stops[^1].Color, ColorOf(Part<Border>(home, "ConnectFoot").Background));
            Assert.Equal(stops[^1].Color, ColorOf(notch.Background));
            Assert.True(notch.IsVisible);
            Assert.InRange(OrangeRows(header, scale), 1, 5);
            Assert.Equal(0, OrangeRows(Part<Border>(tools, "HeaderChrome"), scale));
        }
        SetLayoutDpi(window, 1.25);
        ribbon.SelectedTab = tools;
        Layout(window);
        var text = Part<ContentPresenter>(tools, "ContextualHeaderText");
        Assert.True(ColorOf(TextElement.GetForeground(text)).ScG < .25);
        Assert.Equal(0, OrangeRows(Part<Border>(home, "HeaderChrome"), 1.25));
        Assert.True(OrangeRows(Part<Border>(tools, "HeaderChrome"), 1.25) > 0);
        tools.Foreground = Brushes.Purple;
        Layout(window);
        Assert.Equal(Colors.Purple, ColorOf(TextElement.GetForeground(text)));
        ribbon.IsMinimized = true;
        Layout(window);
        Assert.False(notch.IsVisible);
        ribbon.IsMinimized = false;
        ribbon.IsBackstageOpen = true;
        Layout(window);
        ribbon.IsBackstageOpen = false;
        Layout(window);
        Assert.True(notch.IsVisible);
        Assert.True(ribbon.EnterModal(preview));
        Layout(window);
        Assert.True(OrangeRows(Part<Border>(preview, "HeaderChrome"), 1.25) > 0);
        Assert.False(home.IsVisible);
        Assert.True(ribbon.ExitModal());
        Layout(window);
        Assert.Same(tools, ribbon.SelectedTab);

        ribbon.SelectedTab = home;
        for (int i = 0; i < 12; i++) ribbon.Tabs.Add(new RibbonTab { Header = $"Extra tab {i}" });
        Layout(window);
        var scroll = Part<RibbonScrollContentHost>(tabs, "PART_TabScroll");
        Assert.True(scroll.CanScrollRight);
        scroll.Offset = scroll.ExtentWidth;
        Layout(window);
        Assert.Equal(0, notch.Width);
        scroll.Offset = 0;
        Layout(window);
        Assert.True(notch.Width > 0);

        double Middle(FrameworkElement element) => element.TranslatePoint(new Point(0, element.ActualHeight / 2), group).Y;
    });

    private static int OrangeRows(Border header, double scale)
    {
        var image = new RenderTargetBitmap((int)(header.ActualWidth * scale), 10, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        image.Render(header);
        var pixels = new byte[40];
        image.CopyPixels(new Int32Rect(image.PixelWidth / 2, 0, 1, 10), pixels, 4, 0);
        return Enumerable.Range(0, 10).Count(i => pixels[i * 4] < 60 && pixels[i * 4 + 1] is > 120 and < 200
            && pixels[i * 4 + 2] > 240);
    }

    [Fact]
    public void Luna_scroll_and_combo_faces_lighten_on_hover_and_darken_on_press() => WithLuna(app =>
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Background = (Brush)app.FindResource(BrushesKey + "OptionsDialog.RailBackground"),
        };
        var window = Host(row);
        window.Width = 516;
        window.Height = 268;
        window.Title = "Luna Blue";
        window.Show();
        var faces = new List<FrameworkElement[]>();
        foreach (var state in new[] { "Normal", "Hover", "Pressed" })
        {
            var combo = new RibbonComboBox { InputWidth = 144, Items = { "Calibri" }, SelectedIndex = 0 };
            var horizontal = new RibbonScrollBar { Orientation = Orientation.Horizontal, Width = 144 };
            var vertical = new RibbonScrollBar { Orientation = Orientation.Vertical, Height = 110 };
            var column = new StackPanel { Margin = new Thickness(14, 10, 14, 0) };
            row.Children.Add(column);
            column.Children.Add(new TextBlock { Text = state, Margin = new Thickness(0, 0, 0, 6) });
            column.Children.Add(combo);
            column.Children.Add(horizontal);
            column.Children.Add(vertical);
            foreach (var bar in new[] { horizontal, vertical })
            {
                bar.Margin = new Thickness(0, 12, 0, 0);
                bar.Maximum = 100;
                bar.ViewportSize = 100;
                bar.Value = 50;
            }
            Layout(window);
            var toggle = Part<ToggleButton>(combo, "DropToggle");
            ApplyState(toggle);
            foreach (var bar in new[] { horizontal, vertical })
            {
                ApplyState(Part<RepeatButton>(bar, "DecreaseButton"));
                ApplyState(Part<RepeatButton>(bar, "IncreaseButton"));
                ApplyState(Part<Thumb>(bar, "Thumb"));
            }
            faces.Add([
                Part<Border>(toggle, "ArrowFace"),
                Part<RepeatButton>(horizontal, "IncreaseButton"), Part<Thumb>(horizontal, "Thumb"),
                Part<RepeatButton>(vertical, "DecreaseButton"), Part<Thumb>(vertical, "Thumb"),
            ]);

            void ApplyState(Control control)
            {
                if (state != "Normal") SetState(control, typeof(UIElement), "IsMouseOver", true);
                if (state == "Pressed")
                {
                    if (control is Thumb) SetState(control, typeof(Thumb), "IsDragging", true);
                    else SetState(control, typeof(ButtonBase), "IsPressed", true);
                }
            }
        }
        SetLayoutDpi(window, 1.25);
        Preview(window, "Luna-ScrollStates", dpi: 120);
        var bitmap = new RenderTargetBitmap((int)(window.Width * 1.25), (int)(window.Height * 1.25), 120, 120, PixelFormats.Pbgra32);
        bitmap.Render(window);
        for (int i = 0; i < faces[0].Length; i++)
        {
            var normal = Sample(faces[0][i]);
            var hover = Sample(faces[1][i]);
            var pressed = Sample(faces[2][i]);
            Assert.True(hover.G > normal.G + 8 && normal.G > pressed.G + 8,
                $"Expected distinct blue states, got {normal}, {hover}, {pressed}.");
        }

        Color Sample(FrameworkElement face)
        {
            // Stay clear of the outline, the chevron and the centered grip.
            var point = face.TranslatePoint(new Point(4, 4), window);
            var pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect((int)(point.X * 1.25), (int)(point.Y * 1.25), 1, 1), pixel, 4, 0);
            Assert.True(pixel[0] > pixel[2]);
            return Color.FromRgb(pixel[2], pixel[1], pixel[0]);
        }
    });

    [Fact]
    public void Luna_inputs_keep_light_wells_green_marks_and_room_for_touch_values() => WithLuna(app =>
    {
        var check = new RibbonCheckBox { Header = "Checked", IsChecked = true };
        var radio = new RibbonRadioButton { Header = "Selected", IsChecked = true };
        var combo = new RibbonComboBox { InputWidth = 48, Items = { "11", "12" }, SelectedIndex = 0 };
        var edit = new RibbonComboBox { IsEditable = true, InputWidth = 116, Text = "Calibri" };
        var input = new RibbonTextBox { InputWidth = 92, Text = "Search" };
        var panel = new WrapPanel { Children = { check, radio, combo, edit, input } };
        var window = Host(panel);
        window.Show();
        Layout(window);
        ThemeManager.SetAccent(app, Colors.LemonChiffon);
        Layout(window);
        var mark = Part<Shapes.Path>(check, "CheckMark");
        var dot = Part<Shapes.Ellipse>(radio, "SelectionMark");
        Assert.True(mark.IsVisible && dot.IsVisible);
        var green = ColorOf(mark.Stroke);
        Assert.True(green.G > green.B && green.G > green.R);
        Assert.Equal(green, ColorOf(dot.Fill));
        var well = Assert.IsType<LinearGradientBrush>(Part<Border>(check, "Indicator").Background);
        Assert.Equal(Colors.White, well.GradientStops[^1].Color);
        Assert.Same(well, Part<Shapes.Ellipse>(radio, "Indicator").Fill);
        check.IsChecked = null;
        var mixed = Part<Shapes.Rectangle>(check, "IndeterminateMark");
        Assert.True(mixed.IsVisible && !mark.IsVisible);
        Assert.Equal(green, ColorOf(mixed.Fill));
        SetState(check, typeof(UIElement), "IsKeyboardFocused", true);
        Assert.Equal(1, Part<Border>(check, "FocusRing").Opacity);
        SetState(check, typeof(UIElement), "IsKeyboardFocused", false);
        radio.IsEnabled = false;
        Assert.True(radio.Opacity < 1);

        var focus = ColorOf((Brush)app.FindResource(BrushesKey + "Input.FocusBorder"));
        Assert.True(focus.ScG < .25);
        foreach (var control in new Control[] { edit, input })
        {
            SetState(control, typeof(UIElement), "IsKeyboardFocusWithin", true);
            Assert.Equal(focus, ColorOf(Part<Border>(control, "Chrome").BorderBrush));
            SetState(control, typeof(UIElement), "IsKeyboardFocusWithin", false);
        }
        var toggle = Part<ToggleButton>(combo, "DropToggle");
        var face = Part<Border>(toggle, "ArrowFace");
        Assert.True(face.IsVisible);
        Assert.Equal(Colors.White, ColorOf(face.BorderBrush));
        CheckGradientAxis(face, toggle, vertical: false);
        CheckInnerBevel(toggle);
        SetState(toggle, typeof(UIElement), "IsMouseOver", true);
        Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbHover"), face.Background);
        SetState(toggle, typeof(UIElement), "IsMouseOver", false);
        combo.IsDropDownOpen = true;
        Layout(window);
        Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbPressed"), face.Background);
        CheckInnerBevel(toggle, recessed: true);
        CheckPopup(Part<Border>(combo, "PART_PopupRoot"));
        combo.IsDropDownOpen = false;
        Layout(window);
        Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ButtonBackground"), face.Background);
        foreach (var density in new[] { RibbonDensity.Compact, RibbonDensity.Touch })
        {
            Ribbon.SetDensity(panel, density);
            Layout(window);
            var value = Part<ContentPresenter>(combo, "ContentSite");
            Assert.True(value.ActualWidth >= 14);
            Assert.True(value.TranslatePoint(new Point(value.ActualWidth, 0), face).X <= 1);
            Assert.True(Part<TextBox>(edit, "PART_EditableTextBox").IsVisible);
            Assert.Equal(density == RibbonDensity.Touch ? 44 : 22, Part<Grid>(toggle, "ArrowHost").ActualWidth);
        }
    });

    [Theory]
    [InlineData(false, FlowDirection.LeftToRight)]
    [InlineData(false, FlowDirection.RightToLeft)]
    [InlineData(true, FlowDirection.LeftToRight)]
    [InlineData(true, FlowDirection.RightToLeft)]
    public void Luna_overflows_stay_white_and_dismiss_with_escape(bool simplified, FlowDirection direction) => WithLuna(app =>
    {
        var command = new RibbonSplitButton { Header = "Guides", Icon = new DrawingImage(), CheckOnClick = true };
        command.Items.Add(new RibbonMenuItem { Header = "Guide options" });
        var view = new RibbonTab { Header = "View", Groups = { new RibbonGroup { Header = "Show", Items = { command } } } };
        var ribbon = new Ribbon { Tabs = { view }, QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon };
        if (simplified)
        {
            Ribbon.SetSimplifiedPlacement(command, RibbonSimplifiedPlacement.Inline);
            ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        }
        else
        {
            for (int i = 0; i < 3; i++)
                ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save", Icon = new DrawingImage() });
            Assert.True(ribbon.AddToQuickAccess(command));
        }
        var window = Host(ribbon);
        window.FlowDirection = direction;
        window.Show();
        Layout(window);
        var toolbar = simplified ? ((RibbonGroupsHost)view.Content).SimplifiedToolBar! : ribbon.ActiveQuickAccessToolBar!;
        toolbar.Width = 40;
        Layout(window);
        Assert.True(toolbar.HasOverflow);
        toolbar.OpenOverflow();
        Layout(window);
        var popup = Part<Popup>(toolbar, "PART_OverflowPopup");
        Assert.True(popup.IsOpen);
        CheckPopup(Part<Border>(toolbar, "PART_OverflowPopupHost"));
        var entry = Assert.Single(toolbar.OverflowEntries.OfType<RibbonSplitButton>());
        ButtonCommandInvocation.RaiseClickAndExecute(entry.PrimaryPart!);
        Layout(window);
        Assert.True(command.IsChecked);
        Assert.True(popup.IsOpen);
        LunaKey(window, Key.Escape);
        Assert.False(popup.IsOpen);
        Assert.False(toolbar.OverflowButton!.IsChecked);
        Assert.True(toolbar.OverflowButton.IsVisible && toolbar.OverflowButton.Focusable);
    });

    [Fact]
    public void Luna_tips_use_info_paper_and_leave_no_badges_after_escape() => WithLuna(app =>
    {
        var tab = new RibbonTab { Header = "Home" };
        RibbonKit.Controls.KeyTip.SetKeys(tab, "H");
        var menu = new RibbonApplicationMenu { Items = { new RibbonApplicationMenuItem { Header = "Save" } } };
        var ribbon = new Ribbon { Tabs = { tab }, ApplicationButtonShape = RibbonApplicationButtonShape.Orb, ApplicationMenu = menu };
        var window = Host(ribbon);
        window.Show();
        Layout(window);
        var orb = FindFile(ribbon);
        Assert.True(orb.IsVisible);
        ribbon.IsBackstageOpen = true;
        Layout(window);
        Assert.True(menu.IsVisible);
        LunaKey(window, Key.Escape);
        Assert.False(ribbon.IsBackstageOpen);
        Assert.Same(orb, FindFile(ribbon));
        var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
        var strip = Part<Grid>(tabs, "PART_TabHeaderHost");
        var header = Part<Border>(tab, "HeaderChrome");
        var bottom = header.TranslatePoint(new Point(0, header.ActualHeight), strip).Y;
        Assert.InRange(Math.Abs(strip.ActualHeight - bottom), 0, 1);
        var tip = new RibbonScreenTip { Title = "Copy", Description = "Copy the selection to the Clipboard.", PlacementTarget = tab };
        tip.IsOpen = true;
        Layout(window);
        var rim = Part<Border>(tip, "OuterRim");
        Assert.Equal(new CornerRadius(0), rim.CornerRadius);
        Assert.Equal(Color.FromRgb(255, 255, 225), ColorOf(rim.Background));
        Preview(tip, "Luna-ScreenTip", dpi: 120);
        tip.IsOpen = false;
        Layout(window);
        LunaKey(window, Key.F10);
        var layer = AdornerLayer.GetAdornerLayer(tab)!;
        var badge = Assert.Single(layer.GetAdorners(tab)!.OfType<KeyTipAdorner>());
        var face = Assert.IsType<Border>(VisualTreeHelper.GetChild(badge, 0));
        Assert.Equal(ColorOf(rim.Background), ColorOf(face.Background));
        var label = Assert.IsType<TextBlock>(face.Child);
        Assert.Equal("H", label.Text);
        Assert.True(KeyboardFocusInteractionTests.Contrast(ColorOf(label.Foreground), ColorOf(face.Background)) >= 4.5);
        Assert.False(face.HasAnimatedProperties);
        Assert.Equal(1, face.Opacity);
        Preview(window, "Luna-KeyTips", 125, 120);
        LunaKey(window, Key.Escape);
        Assert.Empty((layer.GetAdorners(tab) ?? []).OfType<KeyTipAdorner>());
    });

    private static void LunaKey(Window window, Key key)
    {
        window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window),
            Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Layout(window);
    }

    [Fact]
    public void Luna_options_and_mdi_keep_their_system_colors_without_repainting_documents() => WithLuna(app =>
    {
        var mdi = new MdiContainer();
        var view = new RibbonTab { Header = "View" };
        var ribbon = new Ribbon { Tabs = { new RibbonTab { Header = "Home" }, view } };
        DockPanel.SetDock(ribbon, Dock.Top);
        var window = Host(new DockPanel { Children = { ribbon, mdi } });
        window.Show();
        var art = new Border { Background = Brushes.SeaGreen };
        var book = mdi.AddDocument(art, "Book");
        var notes = mdi.AddDocument(new TextBox { Text = "Notes" }, "Notes");
        Layout(window);
        var first = Assert.IsType<MdiChild>(mdi.ItemContainerGenerator.ContainerFromItem(book));
        var second = Assert.IsType<MdiChild>(mdi.ItemContainerGenerator.ContainerFromItem(notes));
        mdi.ActivateDocument(book);
        ThemeManager.SetAccent(app, Colors.LemonChiffon);
        Layout(window);
        var active = Part<Border>(first, "Caption");
        var inactive = Part<Border>(second, "Caption");
        Assert.IsType<LinearGradientBrush>(active.Background);
        Assert.Same(app.FindResource(BrushesKey + "MdiChild.ActiveCaptionBackground"), active.Background);
        Assert.Same(app.FindResource(BrushesKey + "MdiChild.InactiveCaptionBackground"), inactive.Background);
        Assert.Same(Brushes.SeaGreen, art.Background);
        CheckCloseFace(first);
        Assert.Same(app.FindResource(BrushesKey + "CaptionButton.Background"),
            Part<Border>(Part<Button>(first, "PART_MinimizeButton"), "Chrome").Background);
        Preview(window, "Luna-Mdi", dpi: 120);
        mdi.ActivateDocument(notes);
        Layout(window);
        Assert.Same(app.FindResource(BrushesKey + "MdiChild.InactiveCaptionBackground"), active.Background);
        Assert.Same(app.FindResource(BrushesKey + "MdiChild.ActiveCaptionBackground"), inactive.Background);

        var custom = new RibbonOptionsPage { Header = "Customize Ribbon", Content = new RibbonCustomizePage { Ribbon = ribbon } };
        var quick = new RibbonOptionsPage { Header = "Quick Access Toolbar", Content = new RibbonQuickAccessPage { Ribbon = ribbon } };
        var dialog = new RibbonOptionsDialog
        {
            Title = "Options", Width = 950, Height = 600,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false, Pages = { custom, quick },
        };
        dialog.Show();
        Layout(dialog);
        Assert.Same(app.FindResource(BrushesKey + "ApplicationMenu.NavBackground"), Part<Border>(dialog, "PageRail").Background);
        Assert.Same(app.FindResource(BrushesKey + "ApplicationMenu.PaneBackground"), Part<Grid>(dialog, "PageArea").Background);
        Assert.Same(app.FindResource(BrushesKey + "OptionsDialog.RailBackground"), Part<Border>(dialog, "ActionBar").Background);
        var ok = Part<Button>(dialog, "PART_OkButton");
        Assert.IsType<LinearGradientBrush>(ok.Background);
        Assert.True(ok.IsDefault);
        Assert.Same(app.FindResource(BrushesKey + "Item.HighlightForeground"), custom.Foreground);
        CheckCloseFace(dialog);
        ThemeManager.ClearAccent(app);
        Layout(dialog);
        Preview(dialog, "Luna-Options");
        var tree = Part<TreeView>((RibbonCustomizePage)custom.Content, "PART_Tree");
        var row = Assert.IsType<TreeViewItem>(tree.ItemContainerGenerator.ContainerFromIndex(1));
        var check = FindVisibilityBox(row)!;
        var glyph = Part<Shapes.Path>(check, "CheckMark");
        Assert.Same(app.FindResource(BrushesKey + "Option.Glyph"), glyph.Stroke);
        check.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
        Layout(dialog);
        Assert.False(glyph.IsVisible);
        Assert.Equal(Visibility.Collapsed, view.Visibility);
        check.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        Layout(dialog);
        Assert.True(glyph.IsVisible);
        Assert.Equal(Visibility.Visible, view.Visibility);
        dialog.SelectedPage = quick;
        Layout(dialog);
        Assert.Same(quick, Part<ListBox>(dialog, "PART_PageList").SelectedItem);
        Assert.True(((RibbonQuickAccessPage)quick.Content).IsVisible);
        Preview(dialog, "Luna-OptionsQuickAccess", dpi: 120);
        dialog.Close();

        foreach (var child in new RibbonCustomizeEditDialog[] { new(), new RibbonCustomizeMoveTabDialog() })
        {
            child.WindowStartupLocation = WindowStartupLocation.Manual;
            child.Top = child.Left = -10000;
            child.ShowActivated = false;
            child.Show();
            Layout(child);
            CheckCloseFace(child);
            child.Close();
        }

        static CheckBox? FindVisibilityBox(DependencyObject root)
        {
            if (root is CheckBox box) return box;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                if (FindVisibilityBox(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
            return null;
        }

        void CheckCloseFace(Control owner)
        {
            var close = Part<Button>(owner, "PART_CloseButton");
            var face = Part<Border>(close, "Chrome");
            Assert.InRange(Math.Abs(face.ActualWidth - 26), 0, 1);
            Assert.Equal(face.ActualWidth, face.ActualHeight);
            Assert.Same(app.FindResource(BrushesKey + "CaptionButton.CloseBackground"), face.Background);
            SetState(close, typeof(UIElement), "IsMouseOver", true);
            Assert.Same(app.FindResource(BrushesKey + "CaptionButton.CloseHoverBackground"), face.Background);
            SetState(close, typeof(ButtonBase), "IsPressed", true);
            Assert.Same(app.FindResource(BrushesKey + "CaptionButton.ClosePressedBackground"), face.Background);
            SetState(close, typeof(ButtonBase), "IsPressed", false);
            SetState(close, typeof(UIElement), "IsMouseOver", false);
        }
    });

    [Fact]
    public void Luna_high_contrast_changes_refresh_open_actions_and_scrollbars() => WithLuna(app =>
    {
        var notice = new RibbonMessage { Title = "Protected View", ActionContent = "Enable Editing" };
        var ribbon = new Ribbon { MessageBar = new RibbonMessageBar { Items = { notice } },
            Tabs = { new RibbonTab { Header = "Home" } } };
        var vertical = new RibbonScrollBar { Height = 180, Maximum = 100, ViewportSize = 20 };
        var horizontal = new RibbonScrollBar { Orientation = Orientation.Horizontal, Width = 180, Maximum = 100, ViewportSize = 20 };
        var window = Host(new StackPanel { Children = { ribbon, vertical, horizontal } });
        var dialog = new RibbonOptionsDialog { ShowActivated = false, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000 };
        window.Show();
        dialog.Show();
        Layout(window);
        Layout(dialog);
        var action = Part<Button>(notice, "PART_ActionButton");
        var cancel = Part<Button>(dialog, "PART_CancelButton");
        Assert.Equal(SystemParameters.HighContrast, UtilityChrome.GetHighContrast(action));

        // Exercise WPF's live resource invalidation without changing the desktop.
        foreach (bool highContrast in new[] { false, true, false })
        {
            window.Resources[SystemParameters.HighContrastKey] = highContrast;
            dialog.Resources[SystemParameters.HighContrastKey] = highContrast;
            Layout(window);
            Layout(dialog);
            Assert.Equal(!highContrast, Part<Border>(action, "InnerRim").IsVisible);
            Assert.Equal(!highContrast, cancel.Template.FindName("InnerRim", cancel) is Border);
            foreach (var bar in new[] { vertical, horizontal })
            {
                var arrow = Part<RepeatButton>(bar, "DecreaseButton");
                Assert.Equal(!highContrast, Part<Border>(arrow, "InnerBevel").IsVisible);
                Assert.Same(highContrast ? SystemColors.ScrollBarBrush : bar.FindResource(BrushesKey + "ScrollBar.Track"),
                    Part<Border>(bar, "Root").Background);
                if (highContrast)
                {
                    Assert.Same(SystemColors.ControlTextBrush, arrow.Foreground);
                    Assert.Same(SystemColors.HighlightBrush, Part<Thumb>(bar, "Thumb").Background);
                }
            }
        }
    });

    [Fact]
    public void Luna_message_action_matches_the_dialog_face_through_press_and_release() => WithLuna(app =>
    {
        var notice = new RibbonMessage { Title = "Protected View", ActionContent = "Enable Editing" };
        var ribbon = new Ribbon { MessageBar = new RibbonMessageBar { Items = { notice } } };
        ribbon.Tabs.Add(new RibbonTab { Header = "Home" });
        var window = Host(ribbon);
        window.Show();
        var dialog = new RibbonOptionsDialog { ShowActivated = false, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000 };
        dialog.Show();
        Layout(dialog);
        Layout(window);
        var action = Part<Button>(notice, "PART_ActionButton");
        var reference = Part<Button>(dialog, "PART_CancelButton");
        var size = action.RenderSize;
        Assert.True(action.IsVisible);
        Assert.Same(reference.Background, action.Background);
        Assert.Same(reference.BorderBrush, action.BorderBrush);
        var label = Part<ContentPresenter>(action, "Label");
        Assert.False(label.RecognizesAccessKey);
        var position = label.TranslatePoint(new Point(), action);
        CheckFace("Idle");
        SetBoth(typeof(UIElement), "IsMouseOver", true);
        CheckFace("Hover");
        SetBoth(typeof(ButtonBase), "IsPressed", true);
        CheckFace("Pressed");
        SetBoth(typeof(ButtonBase), "IsPressed", false);
        CheckFace("Released");
        SetBoth(typeof(UIElement), "IsMouseOver", false);
        SetBoth(typeof(UIElement), "IsKeyboardFocused", true);
        CheckFace("Focus");
        SetBoth(typeof(UIElement), "IsKeyboardFocused", false);
        ribbon.Density = RibbonDensity.Touch;
        Layout(window);
        Assert.True(action.ActualHeight >= 44);
        const string key = "RibbonKit.Templates.MessageBar.ActionButton";
        var custom = new ControlTemplate(typeof(Button));
        notice.Resources[key] = custom;
        Layout(window);
        Assert.Same(custom, action.Template);
        notice.Resources.Remove(key);
        Layout(window);
        Assert.True(Part<Border>(action, "InnerRim").IsVisible);
        ThemeManager.Apply(app, RibbonTheme.Office2024);
        Layout(window);
        Assert.Same(app.FindResource(BrushesKey + "Control.SurfaceBackground"), action.Background);
        Assert.False(Part<Border>(action, "InnerRim").IsVisible);

        void SetBoth(Type owner, string property, bool value)
        {
            SetState(reference, owner, property, value);
            SetState(action, owner, property, value);
        }

        void CheckFace(string state)
        {
            Layout(window);
            Layout(dialog);
            foreach (string name in new[] { "Chrome", "InnerRim" })
            {
                var expected = Part<Border>(reference, name);
                var actual = Part<Border>(action, name);
                Assert.Same(expected.Background, actual.Background);
                Assert.Same(expected.BorderBrush, actual.BorderBrush);
                Assert.Equal(expected.CornerRadius, actual.CornerRadius);
                Assert.Equal(expected.BorderThickness, actual.BorderThickness);
                Assert.Equal(expected.Opacity, actual.Opacity);
                Assert.Equal(expected.RenderTransform.Value, actual.RenderTransform.Value);
            }
            Assert.Equal(size, action.RenderSize);
            Assert.Equal(position, label.TranslatePoint(new Point(), action));
            Preview(notice, "Luna-MessageAction-" + state);
        }
    });

    [Fact]
    public void Luna_dialog_buttons_share_the_normal_face_and_keep_state_rims_inside() => WithLuna(app =>
    {
        var dialog = new RibbonOptionsDialog
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false,
        };
        dialog.Show();
        Layout(dialog);
        var ok = Part<Button>(dialog, "PART_OkButton");
        var cancel = Part<Button>(dialog, "PART_CancelButton");
        Assert.True(ok.IsDefault);
        Assert.True(cancel.IsCancel);
        Assert.Same(ok.Template, cancel.Template);
        Assert.Same(Assert.IsType<LinearGradientBrush>(ok.Background).GradientStops,
            Assert.IsType<LinearGradientBrush>(cancel.Background).GradientStops);
        Assert.Equal(ColorOf(ok.BorderBrush), ColorOf(cancel.BorderBrush));

        foreach (var button in new[] { ok, cancel })
        {
            var face = Part<Border>(button, "Chrome");
            var rim = Part<Border>(button, "InnerRim");
            var normal = rim.BorderBrush;
            var content = Part<ContentPresenter>(button, "Label");
            Assert.Same(app.FindResource(BrushesKey + "Bevel.Rim"), normal);
            Assert.Equal(0.2, rim.Opacity);
            var position = content.TranslatePoint(new Point(), button);
            Assert.Equal(new Thickness(1), rim.BorderThickness);
            SetState(button, typeof(UIElement), "IsKeyboardFocused", true);
            CheckRim("PrimaryFocusBorder");
            SetState(button, typeof(UIElement), "IsMouseOver", true);
            CheckRim("PrimaryHoverWash");
            SetState(button, typeof(ButtonBase), "IsPressed", true);
            Layout(dialog);
            Assert.Same(app.FindResource(BrushesKey + "OptionsDialog.PrimaryPressedWash"), face.Background);
            Assert.Equal(new Thickness(1), rim.BorderThickness);
            Assert.Same(normal, rim.BorderBrush);
            Assert.Equal(position, content.TranslatePoint(new Point(), button));
            SetState(button, typeof(ButtonBase), "IsPressed", false);
            CheckRim("PrimaryHoverWash");
            SetState(button, typeof(UIElement), "IsMouseOver", false);
            CheckRim("PrimaryFocusBorder");
            SetState(button, typeof(UIElement), "IsKeyboardFocused", false);
            Assert.Same(normal, rim.BorderBrush);

            void CheckRim(string key)
            {
                Layout(dialog);
                Assert.Same(app.FindResource(BrushesKey + "OptionsDialog." + key), rim.BorderBrush);
                Assert.Equal(new Thickness(2), rim.BorderThickness);
                Assert.Equal(1, rim.Opacity);
                Assert.Same(button.Background, face.Background);
                Assert.Same(button.BorderBrush, face.BorderBrush);
                Assert.Equal(position, content.TranslatePoint(new Point(), button));
            }
        }

        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Background = (Brush)app.FindResource(BrushesKey + "OptionsDialog.RailBackground") };
            foreach (string state in new[] { "Normal", "Hover", "Focus", "Pressed" })
            {
                var column = new StackPanel { Margin = new Thickness(8) };
                row.Children.Add(column);
                column.Children.Add(new TextBlock { Text = state, HorizontalAlignment = HorizontalAlignment.Center });
                foreach (var style in new[] { ok.Style, cancel.Style })
                {
                    var button = new Button
                    {
                        Style = style, Content = style == ok.Style ? "OK" : "Command1",
                        Width = style == ok.Style ? 88 : 168, Height = style == ok.Style ? 30 : 112,
                        Margin = new Thickness(0, 8, 0, 0),
                    };
                    column.Children.Add(button);
                    if (state is "Hover" or "Pressed") SetState(button, typeof(UIElement), "IsMouseOver", true);
                    if (state == "Focus") SetState(button, typeof(UIElement), "IsKeyboardFocused", true);
                    if (state == "Pressed") SetState(button, typeof(ButtonBase), "IsPressed", true);
                }
            }
            var window = Host(row);
            window.Width = 736;
            window.Height = 226;
            window.Title = "Dialog buttons";
            window.Show();
            SetLayoutDpi(window, 1.25);
            Preview(window, "Luna-DialogButtons", dpi: 120);
        }
        dialog.Close();
    });

    private static void WithLuna(Action<Application> verify) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            verify(app);
        }
        finally
        {
            RibbonAnimation.GlobalLevel = motion;
            Sta.ResetApplication();
        }
    });
}
