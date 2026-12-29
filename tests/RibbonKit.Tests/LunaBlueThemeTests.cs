using System.IO;
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows;
using System.Windows.Threading;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Showcase;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public partial class LunaBlueThemeTests
{
    private const RibbonTheme Luna = RibbonTheme.WindowsXpLunaBlue;
    private const string BrushesKey = "RibbonKit.Brushes.";

    [Fact]
    public void Luna_supplies_the_shared_contract_without_showcase_resources() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, RibbonTheme.Office2010);
            var office = ThemeManager.CreatePalette(RibbonTheme.Office2010).MergedDictionaries.Single();
            var palette = ThemeManager.CreatePalette(Luna);
            var luna = Assert.Single(palette.MergedDictionaries);
            // Resolve directly on the compiled dictionary, including merged styles.
            // A lookup on the control could accidentally fall back to global Office.
            var keys = ThemeDictionaryScopeTests.SharedDynamicResourceKeys().ToArray();
            Assert.Contains("RibbonKit.Behaviors.LunaChrome", keys);
            Assert.Contains("RibbonKit.Styles.MessageBar.ActionButton", keys);
            // An explicit x:Null (the optional ribbon edge shadow) is a valid definition.
            Assert.All(keys, key => Assert.True(luna.Contains(key), $"Unresolved Luna resource: {key}"));
            Assert.Equal(office.Count, luna.Count);
            foreach (object key in office.Keys)
            {
                Assert.True(luna.Contains(key), key.ToString());
                if (office[key] is Brush) Assert.IsAssignableFrom<Brush>(luna[key]);
                else Assert.Equal(office[key]?.GetType(), luna[key]?.GetType());
            }

            var ribbon = new Ribbon();
            ribbon.Resources.MergedDictionaries.Add(palette);
            Assert.Equal(RibbonApplicationButtonShape.Tab, ribbon.FindResource("RibbonKit.ApplicationButtonShape.Default"));
            Assert.IsType<LinearGradientBrush>(ribbon.FindResource(BrushesKey + "ApplicationButton.Background"));
            Assert.True((bool)ribbon.FindResource("RibbonKit.Behaviors.LunaChrome"));
            Assert.False((bool)app.FindResource("RibbonKit.Behaviors.LunaChrome"));
            Assert.Equal(RibbonTheme.Office2010, ThemeManager.CurrentTheme);
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_preserves_explorer_states_and_restores_the_dark_preference() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, RibbonTheme.Office2024);
            ThemeManager.SetDarkMode(app, true);
            ThemeManager.SetAccent(app, Colors.Purple);
            ThemeManager.SetTitleBarBackdrop(app, true);
            Assert.Same(Brushes.Transparent, app.FindResource(BrushesKey + "TitleBar.Background"));
            var previous = Solid("Text.Primary");
            ThemeManager.Apply(app, Luna);
            Assert.False(ThemeManager.SupportsDarkMode(Luna));
            Assert.True(ThemeManager.IsDarkMode);
            Assert.True(ThemeManager.IsTitleBarBackdrop);
            Assert.Equal(byte.MaxValue, Solid("TitleBar.Background").A);
            ThemeManager.SetAccentedTitleBar(app, true);
            Assert.Same(app.FindResource(BrushesKey + "TitleBar.ColoredBackground"),
                app.FindResource(BrushesKey + "TitleBar.Background"));
            Assert.Equal(Colors.White, Solid("TitleBar.Foreground"));
            ThemeManager.SetAccentedTitleBar(app, false);
            Assert.Equal(Color.FromRgb(0x15, 0x15, 0x15), Solid("Text.Primary"));
            Assert.Equal(Colors.Purple, Solid("Input.FocusBorder"));
            var scoped = ThemeManager.CreatePalette(Luna, Colors.Purple, dark: true);
            Assert.Single(scoped.MergedDictionaries);
            foreach (string key in new[] { "Text.Primary", "Input.FocusBorder", "Backstage.Classic.NavBackground" })
                Assert.Equal(Solid(key), Assert.IsType<SolidColorBrush>(scoped[BrushesKey + key]).Color);
            LinearGradientBrush Face(string name) =>
                Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + name));
            foreach (string name in new[] { "Control.PressedBackground",
                "Control.CheckedBackground", "Control.CheckedHoverBackground", "ApplicationButton.Background",
                "ApplicationButton.HoverBackground", "ApplicationButton.PressedBackground", "ApplicationButton.MenuOpenBackground" })
            {
                var stops = Face(name).GradientStops;
                Assert.All(stops, stop => Assert.Equal(byte.MaxValue, stop.Color.A));
                Assert.Equal(stops.Select(stop => stop.Color),
                    Assert.IsType<LinearGradientBrush>(scoped[BrushesKey + name]).GradientStops.Select(stop => stop.Color));
            }
            Assert.Same(Assert.IsType<DrawingBrush>(app.FindResource(BrushesKey + "Control.HoverBackground")).Drawing,
                Assert.IsType<DrawingBrush>(app.FindResource(BrushesKey + "Control.SplitActiveHover")).Drawing);
            Assert.Same(Face("ApplicationButton.PressedBackground").GradientStops, Face("ApplicationButton.MenuOpenBackground").GradientStops);
            Assert.True(Face("ApplicationButton.HoverBackground").GradientStops[2].Color.G >
                        Face("ApplicationButton.Background").GradientStops[2].Color.G);
            Assert.True(Face("ApplicationButton.PressedBackground").GradientStops[2].Color.G <
                        Face("ApplicationButton.Background").GradientStops[2].Color.G);
            Assert.Equal(Colors.White, Face("Control.CheckedBackground").GradientStops[2].Color);
            var body = Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "Ribbon.BodyBackground"));
            var selected = Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "Tab.SelectedBackground"));
            Assert.True(body.EndPoint.X > body.EndPoint.Y);
            Assert.Equal(Color.FromRgb(0xEC, 0xE9, 0xD8), body.GradientStops.Last().Color);
            Assert.Equal(Solid("Tab.ConnectNotch"), body.GradientStops.First().Color);
            Assert.Equal(Solid("Tab.ConnectNotch"), selected.GradientStops.Last().Color);
            ThemeManager.Apply(app, RibbonTheme.Office2024);
            Assert.Equal(previous, Solid("Text.Primary"));
            Assert.Same(Brushes.Transparent, app.FindResource(BrushesKey + "TitleBar.Background"));
        }
        finally { Sta.ResetApplication(); }

        Color Solid(string name) => Assert.IsType<SolidColorBrush>(app.FindResource(BrushesKey + name)).Color;
    });

    [Fact]
    public void Luna_highlights_live_items_with_opaque_accent_and_contrasting_ink() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, Luna);
            var tile = new RibbonGalleryItem { Content = "Gallery", IsSelected = true };
            var menu = new RibbonMenuItem { Header = "Choice", Description = "Description" };
            Selector.SetIsSelected(menu, true);
            var nav = new RibbonApplicationMenuItem { Header = "Open" };
            nav.SetActive(true);
            var combo = new RibbonComboBox { Items = { "First", "Second" }, SelectedIndex = 0 };
            var buttons = new StackPanel { Children = { tile, menu, nav, combo } };
            var window = Host(buttons);
            window.Show();
            combo.IsDropDownOpen = true;
            Layout(window);
            var option = Assert.IsType<ComboBoxItem>(combo.ItemContainerGenerator.ContainerFromIndex(0));
            CheckPopup(Part<Border>(combo, "PART_PopupRoot"));
            var hover = app.FindResource(BrushesKey + "Control.HoverBackground");
            Check(Color.FromRgb(0x31, 0x6A, 0xC5), Colors.White);
            ThemeManager.SetAccent(app, Colors.LemonChiffon);
            Check(Colors.LemonChiffon, Colors.Black);
            ThemeManager.SetAccent(app, Colors.Indigo);
            Check(Colors.Indigo, Colors.White);
            ThemeManager.ClearAccent(app);
            Check(Color.FromRgb(0x31, 0x6A, 0xC5), Colors.White);
            combo.IsDropDownOpen = false;

            void Check(Color accent, Color ink)
            {
                Layout(window);
                Assert.True(KeyboardFocusInteractionTests.Contrast(accent, ink) >= 4.5);
                foreach (var control in new Control[] { tile, menu, option })
                {
                    var chrome = Part<Border>(control, "Chrome");
                    Assert.Equal(accent, ColorOf(chrome.Background));
                    Assert.Equal(accent, ColorOf(chrome.BorderBrush));
                    Assert.Equal(new CornerRadius(0), chrome.CornerRadius);
                    Assert.Equal(ink, ColorOf(control.Foreground));
                }
                Assert.Equal(ink, ColorOf(Part<TextBlock>(menu, "DescriptionText").Foreground));
                Assert.Equal(accent, ColorOf(Part<Border>(nav, "MainFill").Background));
                Assert.Equal(ink, ColorOf(Part<Button>(nav, "PART_Primary").Foreground));
                Assert.Same(hover, app.FindResource(BrushesKey + "Control.HoverBackground"));
            }
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_colored_qat_matches_footer_buttons_and_keeps_light_icons() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccentedTitleBar(app, true);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var save = new RibbonButton { Size = RibbonControlSize.Small };
            var toggle = new RibbonToggleButton { Size = RibbonControlSize.Small };
            var drop = new RibbonDropDownButton { Size = RibbonControlSize.Small, Items = { new RibbonMenuItem { Header = "Touch" } } };
            var split = new RibbonSplitButton { Size = RibbonControlSize.Small, CheckOnClick = true };
            var ribbon = new Ribbon { QuickAccessPosition = RibbonQuickAccessPosition.TitleBar,
                QuickAccessItems = { save, toggle, drop, split }, Tabs = { new RibbonTab { Header = "Home" } } };
            var window = Host(ribbon);
            window.Show();
            Layout(window);

            var arrow = Part<ToggleButton>(drop, "PART_Toggle");
            var primary = Part<Button>(split, "PART_Primary");
            var menu = Part<ToggleButton>(split, "PART_Toggle");
            var qat = Assert.IsType<RibbonQuickAccessToolBar>(window.TitleBarContent);
            var overflow = Part<ToggleButton>(qat, "PART_OverflowButton");
            overflow.ApplyTemplate();
            foreach (var button in new ButtonBase[] { save, toggle, arrow, primary, menu, overflow })
            {
                SetState(button, typeof(UIElement), "IsMouseOver", true);
                CheckFace(button, "Hover");
                SetState(button, typeof(ButtonBase), "IsPressed", true);
                CheckFace(button, "Pressed");
                SetState(button, typeof(ButtonBase), "IsPressed", false);
                SetState(button, typeof(UIElement), "IsMouseOver", false);
            }
            toggle.IsChecked = split.IsChecked = true;
            drop.IsDropDownOpen = true;
            Layout(window);
            CheckFace(toggle, "Pressed");
            CheckFace(primary, "Pressed");
            CheckFace(arrow, "Pressed");
            drop.IsDropDownOpen = false;
            Layout(window);

            ThemeManager.SetAccentedTitleBar(app, false);
            Layout(window);
            CheckExplorer();
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            ThemeManager.SetAccentedTitleBar(app, true);
            Layout(window);
            CheckExplorer();

            void CheckFace(ButtonBase button, string state)
            {
                var face = Part<Border>(button, "Chrome");
                var rim = button == overflow ? Part<Border>(button, "CrystalUtilityRim")
                    : button == save || button == toggle ? Part<Border>(button, "ColoredStateRim") : face;
                var key = BrushesKey + "FileSurface.Button" + state;
                var footer = Assert.IsType<LinearGradientBrush>(app.FindResource(key));
                var fill = Assert.IsType<LinearGradientBrush>(face.Background);
                Assert.Equal(footer.GradientStops.Select(s => (s.Offset, s.Color)), fill.GradientStops.Select(s => (s.Offset, s.Color)));
                Assert.Equal(1, rim.Opacity);
                Assert.Equal(ColorOf((Brush)app.FindResource(key + "Border")), ColorOf(rim.BorderBrush));
                foreach (Control command in new Control[] { save, toggle, drop, split })
                    Assert.Equal(Colors.White, ColorOf(Part<System.Windows.Shapes.Rectangle>(command, "SmallImageTint").Fill));
                Assert.Equal(Colors.White, ColorOf(Part<System.Windows.Shapes.Path>(drop, "SmallChevron").Stroke));
                Assert.Equal(Colors.White, ColorOf(Part<System.Windows.Shapes.Path>(menu, "ToggleChevron").Stroke));
                Assert.Equal(Colors.White, ColorOf(Part<System.Windows.Shapes.Path>(overflow, "Chevron").Stroke));
            }

            void CheckExplorer()
            {
                Assert.False(Ribbon.GetQatOnColoredSurface(drop));
                SetState(arrow, typeof(UIElement), "IsMouseOver", true);
                Assert.Same(app.FindResource(BrushesKey + "Control.HoverBackground"), Part<Border>(arrow, "Chrome").Background);
                SetState(arrow, typeof(UIElement), "IsMouseOver", false);
            }
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_frame_is_opaque_restored_only_and_independent_of_caption_and_accent() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, Luna);
            var command = new RibbonToggleButton { Header = "Folders", Size = RibbonControlSize.Small, IsChecked = true };
            var ribbon = new Ribbon { QuickAccessPosition = RibbonQuickAccessPosition.TitleBar };
            ribbon.QuickAccessItems.Add(command);
            ribbon.Tabs.Add(new RibbonTab { Header = "Home" });
            var window = Host(ribbon);
            window.Title = "Luna";
            window.Icon = new DrawingImage();
            window.Show();
            Layout(window);
            var frame = Part<Border>(window, "AeroFrameHost");
            var title = Part<Border>(window, "TitleBarBackgroundLayer");
            var corners = Part<Grid>(window, "LunaInnerCorners");
            Assert.Equal(Visibility.Collapsed, corners.Visibility);
            Assert.Equal(new Thickness(0), frame.BorderThickness);
            var neutral = ColorOf(title.Background);
            Assert.InRange(Math.Abs(neutral.R - neutral.B), 0, 16);
            CheckCaptionSpacing();
            var identity = CaptionPositions(window);
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            Layout(window);
            Assert.Equal(identity, CaptionPositions(window));
            Assert.Equal(new Thickness(4), frame.BorderThickness);
            Assert.Equal(255, ColorOf(frame.BorderBrush).A);
            CheckNeutralFrameEdges(frame, 1);
            Assert.Equal(new Thickness(0), title.Margin);
            Assert.Equal(Visibility.Visible, corners.Visibility);
            Assert.Equal(0, Grid.GetRow(corners));
            Assert.Equal(2, Grid.GetRowSpan(corners));
            Assert.False(corners.IsHitTestVisible);
            var captionButtons = Part<StackPanel>(window, "CaptionButtons");
            var controlPosition = captionButtons.TranslatePoint(new Point(), frame);
            CheckCaptionSpacing();
            Assert.Equal(neutral, ColorOf(title.Background));
            Assert.Equal(Visibility.Collapsed, Part<Grid>(window, "AeroFrameOverlay").Visibility);
            Assert.Equal(Visibility.Collapsed, Part<Grid>(window, "AeroTitleVisual").Visibility);
            ThemeManager.SetAccentedTitleBar(app, true);
            ThemeManager.SetAccent(app, Colors.Yellow);
            Layout(window);
            Assert.Same(app.FindResource(BrushesKey + (window.IsActive ? "WindowFrame.Luna" : "WindowFrame.LunaInactive")), frame.BorderBrush);
            Assert.Equal(controlPosition, captionButtons.TranslatePoint(new Point(), frame));
            CheckCaptionSpacing();
            CheckLunaFrame(window);
            var caption = Assert.IsType<LinearGradientBrush>(title.Background);
            Assert.All(caption.GradientStops, stop => Assert.True(stop.Color.B > stop.Color.R));
            Assert.True(Ribbon.GetQatOnColoredSurface(command));
            Assert.Same(app.FindResource(Ribbon.QatColoredHoverBackgroundKey),
                command.FindResource(Ribbon.QatColoredHoverBackgroundKey));
            var close = Part<Button>(window, "PART_CloseButton");
            var maximize = Part<Button>(window, "PART_MaximizeButton");
            Assert.Same(SystemCommands.MaximizeWindowCommand, maximize.Command);
            Assert.Same(SystemCommands.CloseWindowCommand, close.Command);
            var red = Assert.IsType<LinearGradientBrush>(Part<Border>(close, "Chrome").Background);
            Assert.All(red.GradientStops, stop => Assert.True(stop.Color.R > stop.Color.B));
            window.FrameAppearance = RibbonWindowFrameAppearance.Default;
            Layout(window);
            Assert.Same(caption, title.Background);
            Assert.Equal(identity, CaptionPositions(window));
            CheckCaptionSpacing();
            Assert.Equal(controlPosition.X, captionButtons.TranslatePoint(new Point(), frame).X, 2);
            Assert.Equal(new Thickness(0), title.Margin);
            Assert.Equal(Visibility.Collapsed, corners.Visibility);
            Assert.Equal(new Thickness(0), frame.BorderThickness);
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            window.WindowState = WindowState.Maximized;
            Layout(window);
            Assert.Equal(new Thickness(0), frame.BorderThickness);
            Assert.Equal(Visibility.Visible, Part<Button>(window, "PART_RestoreButton").Visibility);
            CheckCaptionSpacing();
            Preview(window, "Luna-Restore", 58, (int)Math.Round(VisualTreeHelper.GetDpi(window).PixelsPerInchX));
            Assert.False(Part<Border>(window, "LunaClientRails").IsVisible);
            Assert.Equal(new Thickness(0), title.Margin);
            Assert.Equal(Visibility.Collapsed, corners.Visibility);
            ThemeManager.SetAccentedTitleBar(app, false);
            Layout(window);
            Assert.Equal(neutral, ColorOf(title.Background));
            Assert.Equal(new Thickness(0), title.Margin);
            Assert.Equal(Visibility.Collapsed, corners.Visibility);
            window.WindowState = WindowState.Normal;
            Layout(window);
            Assert.Equal(new Thickness(4), frame.BorderThickness);
            Assert.Equal(neutral, ColorOf(title.Background));
            // Exercise the 100% to 125% transition even on a high-DPI test host.
            SetLayoutDpi(window, 1d);
            window.FlowDirection = FlowDirection.RightToLeft;
            SetLayoutDpi(window, 1.25);
            Assert.Equal(new Thickness(4), frame.BorderThickness);
            CheckNeutralFrameEdges(frame, 1.25);
            Assert.True(close.ActualWidth > 0 && maximize.ActualWidth > 0);
            ThemeManager.SetAccentedTitleBar(app, true);
            Layout(window);
            CheckLunaFrame(window);
            CheckCaptionSpacing();
            window.FrameAppearance = RibbonWindowFrameAppearance.Default;
            Layout(window);
            CheckCaptionSpacing();

            // Custom title content and touch density can make the row taller.
            // Keep the glyphs centered without stretching the button faces.
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            command.Size = RibbonControlSize.Large;
            Layout(window);
            CheckCaptionSpacing(tall: true);
            command.Size = RibbonControlSize.Small;
            ribbon.Density = RibbonDensity.Touch;
            Layout(window);
            CheckCaptionSpacing(tall: true);
            ribbon.Density = RibbonDensity.Compact;
            foreach (double scale in new[] { 1d, 1.25, 1.5, 1.75, 2d })
            {
                SetLayoutDpi(window, scale);
                CheckCaptionSpacing();
                var framed = CaptionPositions(window);
                window.FrameAppearance = RibbonWindowFrameAppearance.Default;
                Layout(window);
                Assert.Equal(framed, CaptionPositions(window));
                window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
                Layout(window);
            }

            void CheckCaptionSpacing(bool tall = false)
            {
                // PART_WindowRoot excludes native maximize compensation and stays physical LTR.
                var root = Part<Border>(window, "PART_WindowRoot");
                var button = Part<Button>(window, "PART_CloseButton");
                var face = Part<Border>(button, "Chrome");
                var band = Part<Grid>(window, "TitleBarBand");
                var middle = window.WindowState == WindowState.Maximized ? "PART_RestoreButton" : "PART_MaximizeButton";
                var edge = face.TranslatePoint(new Point(face.ActualWidth, 0), root).X;
                var gap = window.FlowDirection == FlowDirection.RightToLeft
                    ? edge + frame.BorderThickness.Left
                    : root.ActualWidth - edge + frame.BorderThickness.Right;
                double pixel = 1 / VisualTreeHelper.GetDpi(window).DpiScaleX;
                Assert.InRange(Math.Abs(gap - 5), 0, pixel);
                foreach (var part in new[] { "PART_MinimizeButton", middle, "PART_CloseButton" })
                {
                    var control = Part<Button>(window, part);
                    var chrome = Part<Border>(control, "Chrome");
                    var glyph = control == button ? Part<System.Windows.Shapes.Path>(control, "Glyph")
                        : Assert.IsType<System.Windows.Shapes.Path>(control.Content);
                    Assert.InRange(glyph.Data.Bounds.Width, 12, 16);
                    if (control != button)
                    {
                        Assert.Equal(Colors.White, ColorOf(glyph.Fill));
                        Assert.Null(glyph.Stroke);
                    }
                    CheckInnerBevel(control);
                    Assert.Equal(chrome.ActualWidth, chrome.ActualHeight, 3);
                    Assert.InRange(Math.Abs(chrome.ActualWidth - 26), 0, pixel / 2 + 0.001);
                    double y = chrome.TranslatePoint(new Point(), band).Y;
                    double top = y + frame.BorderThickness.Top;
                    double bottom = band.ActualHeight - y - chrome.ActualHeight;
                    if (tall)
                    {
                        Assert.True(top > gap);
                        Assert.InRange(Math.Abs(top - bottom), 0, pixel + 0.01);
                    }
                    else
                    {
                        // Measure the same outside gap on each edge, even at fractional DPI.
                        Assert.Equal(top, bottom, 2);
                        Assert.InRange(Math.Abs(top - gap), 0, pixel + 0.01);
                        Assert.InRange(Math.Abs(bottom - gap), 0, pixel + 0.01);
                    }
                }
                if (frame.BorderThickness.Right > 0)
                {
                    // The slot includes the frame inset for layout only. The outer
                    // rail must still belong to the native resize hit test.
                    var point = button.TranslatePoint(new Point(button.ActualWidth / 2, 1), window);
                    var hit = window.InputHitTest(point) as DependencyObject;
                    Assert.False(hit == button || (hit != null && button.IsAncestorOf(hit)));
                }
                else
                {
                    var point = button.TranslatePoint(new Point(button.ActualWidth - 0.5, button.ActualHeight / 2), window);
                    var hit = Assert.IsAssignableFrom<DependencyObject>(window.InputHitTest(point));
                    Assert.True(button == hit || button.IsAncestorOf(hit));
                }
            }
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_caption_has_continuous_white_rims_and_balanced_glyphs_at_fractional_dpi() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccentedTitleBar(app, true);
            var window = Host(new Grid());
            window.Title = "RibbonKit";
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            window.Width = 320;
            window.Height = 160;
            window.Show();
            SetState(window, typeof(Window), "IsActive", true);

            foreach (int dpi in new[] { 96, 120, 144, 168, 192 })
            {
                double scale = dpi / 96d;
                SetLayoutDpi(window, scale);
                int Px(double dip) => (int)Math.Round(dip * scale);
                int width = Px(window.ActualWidth), height = Px(42);
                int captionBottom = Px(Part<Grid>(window, "TitleBarBand").ActualHeight +
                    Part<Border>(window, "AeroFrameHost").BorderThickness.Top);
                // WPF rounds the 26-DIP face and both insets independently.
                Assert.Equal(Px(26) + 2 * Px(5), captionBottom);
                var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
                bitmap.Render(window);
                var pixels = new int[width * height];
                bitmap.CopyPixels(pixels, width * 4, 0);
                Preview(window, $"Luna-Caption-{dpi}", 42, dpi);

                foreach (string part in new[] { "PART_MinimizeButton", "PART_MaximizeButton", "PART_CloseButton" })
                {
                    var control = Part<Button>(window, part);
                    var face = Part<Border>(control, "Chrome");
                    var origin = face.TranslatePoint(new Point(), window);
                    int left = Px(origin.X), top = Px(origin.Y), size = Px(face.ActualWidth);
                    Assert.Equal(Px(26), size);
                    Assert.Equal(Px(5), top);
                    Assert.Equal(top, captionBottom - top - size);
                    if (part == "PART_CloseButton") Assert.Equal(top, width - left - size);
                    const int white = unchecked((int)0xFFFFFFFF);
                    int Pixel(int x, int y) => pixels[(top + y) * width + left + x];
                    // Every straight side must be opaque white right up to the inset fill.
                    for (int i = Px(4); i < size - Px(4); i++)
                    for (int j = 0; j < Px(1); j++)
                    {
                        Assert.Equal(white, Pixel(i, j));
                        Assert.Equal(white, Pixel(i, size - 1 - j));
                        Assert.Equal(white, Pixel(j, i));
                        Assert.Equal(white, Pixel(size - 1 - j, i));
                    }

                    if (part != "PART_MaximizeButton") continue;
                    // Scan across the hollow part of Maximize. Aliasing a pair of
                    // 2-DIP strokes at 125% used to produce 2 pixels and 3 pixels.
                    int pad = Px(4), mid = size / 2;
                    int CountWhite(int start, int end) =>
                        Enumerable.Range(start, end - start).Count(x => Pixel(x, mid) == white);
                    Assert.Equal(Px(1.8), CountWhite(pad, mid));
                    Assert.Equal(Px(1.8), CountWhite(mid, size - pad));
                }
            }
        }
        finally { Sta.ResetApplication(); }
    });

    private static (Point Icon, Point Toolbar, Point Title, Point Close) CaptionPositions(RibbonWindow window)
    {
        Point Origin(FrameworkElement element) => element.TranslatePoint(new Point(), window);
        return (Origin(Part<Image>(window, "PART_WindowIcon")),
            Origin(Part<ContentPresenter>(window, "TitleBarContentHost")),
            Origin(Part<TextBlock>(window, "PART_Title")),
            Origin(Part<Border>(Part<Button>(window, "PART_CloseButton"), "Chrome")));
    }

    private static void SetLayoutDpi(RibbonWindow window, double scale)
    {
        // SetRootDpi changes the DPI metadata but leaves the old rounded sizes
        // cached. Recreate the layout pass that a real monitor change requests.
        VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
        Invalidate(window);
        Layout(window);

        static void Invalidate(DependencyObject node)
        {
            if (node is UIElement visual)
            {
                visual.InvalidateMeasure();
                visual.InvalidateVisual();
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                Invalidate(VisualTreeHelper.GetChild(node, i));
        }
    }

    [Fact]
    public void Luna_file_menu_anchors_its_flat_top_and_bounds_the_title_to_both_panes() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            ThemeManager.Apply(app, Luna);
            var action = new Button { Content = "Manage",
                Style = (Style)app.FindResource("RibbonKit.Styles.FileSurface.Action") };
            var command = new RibbonApplicationMenuItem { Header = "Save as", PaneHeader = "Format",
                Content = new RibbonApplicationMenuPaneItem { Content = "Document" } };
            var footer = new RibbonApplicationMenuButton { Content = "Options" };
            var menu = new RibbonApplicationMenu { DefaultContent = action,
                FooterContent = footer, Items = { command } };
            for (int i = 0; i < 8; i++) menu.Items.Add(new RibbonApplicationMenuItem { Header = $"Action {i}" });
            var ribbon = new Ribbon { ApplicationMenu = menu, Tabs = { new RibbonTab { Header = "Home" } } };
            var window = Host(ribbon);
            window.Title = new string('W', 160);
            window.Show();
            Layout(window);
            ribbon.IsBackstageOpen = true;
            Layout(window);

            var frame = Part<Border>(menu, "Frame");
            var banner = Part<Control>(menu, "FileBanner");
            var file = FindFile(ribbon);
            Assert.Equal(new CornerRadius(0, 0, 8, 8), frame.CornerRadius);
            Assert.Equal(new CornerRadius(0), Part<Border>(menu, "TopBand").CornerRadius);
            Assert.IsType<LinearGradientBrush>(Part<Border>(menu, "FooterBand").Background);
            Assert.InRange(Math.Abs(frame.TranslatePoint(new Point(), file).Y - file.ActualHeight), 0, 1);
            double wide = frame.ActualWidth;
            window.Width = 420;
            Layout(window);
            // The application menu dismisses on resize. Measure the new viewport on reopen.
            Assert.False(ribbon.IsApplicationMenuOpen);
            ribbon.IsBackstageOpen = true;
            Layout(window);
            Assert.True(ribbon.IsApplicationMenuOpen);
            // The two separator strokes round to physical pixels at fractional DPI.
            var pane = Part<Border>(menu, "PART_Pane");
            Assert.Equal(pane.TranslatePoint(new Point(pane.ActualWidth, 0), banner).X, banner.ActualWidth, 2);
            Assert.InRange(frame.ActualWidth, 300, ribbon.ActualWidth);
            Assert.True(frame.ActualWidth < wide);
            Assert.True(Part<ScrollViewer>(menu, "NavigationScroll").ScrollableHeight > 0);
            Assert.True(footer.TranslatePoint(new Point(0, footer.ActualHeight), window).Y <= window.ActualHeight);
            Assert.Equal(Colors.White, ColorOf(Part<Border>(menu, "Navigation").Background));
            var blue = Color.FromRgb(0xD3, 0xE5, 0xFA);
            Assert.Equal(blue, ColorOf(Part<Border>(menu, "PART_Pane").Background));
            Assert.Equal(Visibility.Collapsed, Part<Border>(banner, "Badge").Visibility);
            Assert.False(banner.IsHitTestVisible);
            Assert.True(Part<DockPanel>(banner, "Identity").IsVisible);
            Assert.IsType<SolidColorBrush>(Part<Border>(window, "TitleBarBackgroundLayer").Background);
            Assert.True(Part<Grid>(menu, "FooterEdges").IsVisible);
            Assert.Same(app.FindResource(BrushesKey + "FileSurface.BandEdge"), banner.BorderBrush);
            Assert.NotNull(Part<TextBlock>(banner, "Title").Effect);
            var chrome = Part<Border>(footer, "Chrome");
            var idle = chrome.Background;
            Assert.Equal(0, ColorOf(idle).A);
            SetState(footer, typeof(UIElement), "IsMouseOver", true);
            Assert.Equal(Colors.White, ColorOf(footer.Foreground));
            Assert.Same(app.FindResource(BrushesKey + "FileSurface.ButtonHover"), chrome.Background);
            var hover = Assert.IsType<LinearGradientBrush>(chrome.Background);
            SetState(footer, typeof(ButtonBase), "IsPressed", true);
            Assert.Equal(Colors.White, ColorOf(footer.Foreground));
            Assert.Same(app.FindResource(BrushesKey + "FileSurface.ButtonPressed"), chrome.Background);
            var pressed = Assert.IsType<LinearGradientBrush>(chrome.Background);
            Assert.True(pressed.GradientStops[0].Color.B < hover.GradientStops[0].Color.B);
            SetState(footer, typeof(ButtonBase), "IsPressed", false);
            Assert.Same(hover, chrome.Background);
            SetState(footer, typeof(UIElement), "IsMouseOver", false);
            Assert.Same(idle, chrome.Background);
            SetState(action, typeof(UIElement), "IsMouseOver", true);
            Assert.Same(hover, action.Background);
            SetState(action, typeof(ButtonBase), "IsPressed", true);
            Assert.Same(pressed, action.Background);
            Assert.Equal(Colors.White, ColorOf(action.Foreground));
            SetState(action, typeof(ButtonBase), "IsPressed", false);
            SetState(action, typeof(UIElement), "IsMouseOver", false);

            window.Title = "Notes";
            menu.NotifyItemHoverChanged(command, true);
            Layout(window);
            Assert.Equal("Notes", Part<TextBlock>(banner, "Title").Text);
            Assert.True(Part<Border>(menu, "ActivePage").IsVisible);
            Assert.Equal(blue, ColorOf(Part<Border>(menu, "HeaderBand").Background));
            Assert.Equal(blue, ColorOf(Part<Border>(menu, "ActivePage").Background));
            Assert.Same(command.Content, menu.ActivePaneContent);
            menu.RequestClose();
            Layout(window);
            Assert.False(ribbon.IsBackstageOpen);
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_backstage_covers_tabs_and_temporarily_colors_only_its_own_caption() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccentedTitleBar(app, false);
            var backstage = new Backstage { Design = RibbonBackstageDesign.Classic2010 };
            for (int i = 0; i < 9; i++)
                backstage.Items.Add(new BackstageTabItem { Header = $"Page {i}", Content = new TextBlock { Text = $"Content {i}" } });
            var ribbon = new Ribbon { Backstage = backstage, Tabs = { new RibbonTab { Header = "Home" } } };
            DockPanel.SetDock(ribbon, Dock.Top);
            var window = Host(new DockPanel { Children = { ribbon, new Border() } });
            var other = Host(new Border());
            other.Show();
            window.Show();
            Layout(window);
            var title = Part<Border>(window, "TitleBarBackgroundLayer");
            var blue = Part<Border>(window, "LunaBackstageCaption");
            var neutral = ColorOf(title.Background);
            var foreground = ColorOf(Part<TextBlock>(window, "PART_Title").Foreground);
            ribbon.IsBackstageOpen = true;
            Layout(window);

            var header = Part<Grid>(Part<RibbonTabControl>(ribbon, "TabControlHost"), "PART_TabHeaderHost");
            var banner = Part<Control>(backstage, "FileBanner");
            var nav = Part<Border>(backstage, "NavColumn");
            var page = Part<Border>(backstage, "ContentArea");
            var back = Part<Button>(backstage, "PART_BackButton");
            var face = Part<Border>(back, "Chrome");
            Assert.True(back.IsVisible);
            Assert.False(Part<DockPanel>(banner, "Identity").IsVisible);
            Assert.Equal(Visibility.Collapsed, Part<Grid>(backstage, "Classic2010ContentLeftShadow").Visibility);
            Assert.Equal(Colors.White, ColorOf(Part<Grid>(backstage, "RootGrid").Background));
            Assert.Null(nav.Background);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.Background"), face.Background);
            SetState(back, typeof(UIElement), "IsMouseOver", true);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.HoverBackground"), face.Background);
            SetState(back, typeof(ButtonBase), "IsPressed", true);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.PressedBackground"), face.Background);
            SetState(back, typeof(ButtonBase), "IsPressed", false);
            SetState(back, typeof(UIElement), "IsMouseOver", false);
            Assert.Equal(Color.FromRgb(0xD3, 0xE5, 0xFA), ColorOf(page.Background));
            Assert.True(Part<BackstageTabItem>(backstage, "PART_NavigationMore").IsVisible);
            CheckPosition();
            var lowerBand = Part<Border>(backstage, "FileBase");
            Assert.True(lowerBand.IsVisible);
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            Layout(window);
            CheckPosition();
            Assert.False(lowerBand.IsVisible);
            Assert.Same(Part<Border>(window, "AeroFrameHost").BorderBrush, banner.BorderBrush);
            Assert.Equal(new Thickness(-4, -4, -4, 0), blue.Margin);
            window.Height = 720;
            window.FlowDirection = FlowDirection.RightToLeft;
            ribbon.Density = RibbonDensity.Touch;
            ThemeManager.SetAccent(app, Colors.LemonChiffon);
            backstage.SelectedIndex = 1;
            Layout(window);
            CheckPosition();
            Preview(window, "Luna-BackstageRtl", 165);
            CheckBackstageRails(window, banner);
            var selected = Assert.IsType<BackstageTabItem>(backstage.SelectedItem);
            Assert.Same(selected.Content, backstage.SelectedContent);
            Assert.Equal(Colors.LemonChiffon, ColorOf(Part<Border>(selected, "Chrome").Background));
            Assert.Equal(Colors.Black, ColorOf(System.Windows.Documents.TextElement.GetForeground(Part<StackPanel>(selected, "NavText"))));
            Assert.False(Part<BackstageTabItem>(backstage, "PART_NavigationMore").IsVisible,
                $"Viewport {nav.ActualHeight}, row {selected.ActualHeight}, window {window.ActualHeight}");
            back.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, back));
            Layout(window);
            Assert.False(ribbon.IsBackstageOpen);
            Assert.True(window.IsTitleBarContentVisible);
            Assert.False(blue.IsVisible);
            Assert.Equal(neutral, ColorOf(title.Background));
            Assert.Equal(foreground, ColorOf(Part<TextBlock>(window, "PART_Title").Foreground));
            Assert.Equal(new Thickness(0), title.Margin);
            Assert.False(ThemeManager.IsAccentedTitleBar);

            void CheckPosition()
            {
                Assert.False(ThemeManager.IsAccentedTitleBar);
                Assert.Equal(neutral, ColorOf(Part<Border>(other, "TitleBarBackgroundLayer").Background));
                Assert.False(window.IsTitleBarContentVisible);
                Assert.True(blue.IsVisible);
                Assert.False(blue.IsHitTestVisible);
                Assert.Equal(1d, blue.Opacity);
                Assert.Equal(Colors.White, ColorOf(Part<TextBlock>(window, "PART_Title").Foreground));
                Assert.Same(app.FindResource(BrushesKey + (window.IsActive ? "FileSurface.BackstageCaption"
                    : "TitleBar.ColoredInactiveBackground")), blue.Background);
                Assert.Same(app.FindResource(BrushesKey + (window.IsActive ? "FileSurface.BackstageHeader"
                    : "FileSurface.BackstageHeaderInactive")), banner.Background);
                Assert.Equal(Assert.IsType<LinearGradientBrush>(blue.Background).GradientStops.Last().Color,
                    Assert.IsType<LinearGradientBrush>(banner.Background).GradientStops.First().Color);
                Assert.InRange(Math.Abs(banner.TranslatePoint(new Point(), header).Y), 0, 1);
                Assert.InRange(Math.Abs(banner.TranslatePoint(new Point(), blue).Y - blue.ActualHeight), 0, 1);
                Assert.Equal(0, nav.TranslatePoint(new Point(), banner).Y, 2);
                Assert.Equal(banner.ActualHeight, page.TranslatePoint(new Point(), banner).Y, 2);
                Assert.Equal(nav.ActualHeight, page.ActualHeight + banner.ActualHeight, 2);
                Assert.Equal(banner.ActualHeight, back.ActualHeight, 2);
                Assert.Equal(face.ActualWidth, face.ActualHeight, 2);
            }
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Luna_caption_and_inner_corners_follow_backstage_fade_and_restore_layout_on_close(bool colored) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        bool respectMotion = RibbonAnimation.RespectSystemReduceMotion;
        try
        {
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccentedTitleBar(app, colored);
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var backstage = new Backstage { Design = RibbonBackstageDesign.Classic2010 };
            backstage.Items.Add(new BackstageTabItem { Header = "Home" });
            var ribbon = new Ribbon
            {
                Backstage = backstage,
                Tabs = { new RibbonTab { Header = "Home" } },
                QuickAccessPosition = RibbonQuickAccessPosition.TitleBar,
                QuickAccessItems = { new RibbonButton { Header = "Save" } },
            };
            DockPanel.SetDock(ribbon, Dock.Top);
            var window = Host(new DockPanel { Children = { ribbon, new Border() } });
            window.Title = "Luna";
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            window.Show();
            window.WindowState = WindowState.Maximized;
            Layout(window);
            var title = Part<TextBlock>(window, "PART_Title");
            var caption = Part<Border>(window, "TitleBarBackgroundLayer");
            var blue = Part<Border>(window, "LunaBackstageCaption");
            var qat = Part<ContentPresenter>(window, "TitleBarContentHost");
            var left = Part<FrameworkElement>(window, "LunaTopLeft");
            var right = Part<FrameworkElement>(window, "LunaTopRight");
            var original = caption.Background;
            var originalInk = ColorOf(title.Foreground);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.Subtle;
            ribbon.IsBackstageOpen = true;
            Layout(window);
            Assert.IsType<LinearGradientBrush>(blue.Background);
            Assert.Equal(new Thickness(0), blue.Margin);
            Assert.False(Part<Border>(window, "LunaClientRails").IsVisible);
            Assert.True(Part<Border>(backstage, "FileBase").IsVisible);

            var frame = new DispatcherFrame();
            int closed = 0;
            ribbon.BackstageClosed += (_, _) => { closed++; frame.Continue = false; };
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.Expressive;
            ribbon.IsBackstageOpen = false;
            Assert.True(window.IsTitleBarContentVisible);
            Assert.True(blue.IsVisible);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            ribbon.IsBackstageOpen = true;
            window.WindowState = WindowState.Normal;
            Layout(window);
            Assert.False(window.IsTitleBarContentVisible);
            Assert.Equal(0, closed);

            // Sample the live fade deterministically, independent of the machine's frame rate.
            var corners = Part<Grid>(window, "LunaInnerCorners");
            Assert.Equal(colored ? 1 : 0, Grid.GetRow(corners));
            Assert.True(left.IsVisible && right.IsVisible);
            foreach (double opacity in new[] { 1d, 0.85, 0.5, 0.25 })
            {
                backstage.Opacity = opacity;
                Layout(window);
                Assert.Equal(opacity, blue.Opacity);
                Assert.Equal(opacity >= 0.75 ? Colors.White : originalInk, ColorOf(title.Foreground));
                Assert.Equal(1d - opacity, left.Opacity);
                Assert.Equal(left.Opacity, right.Opacity);
                Assert.Equal(left.Opacity, qat.Opacity);
                Assert.Same(original, caption.Background);
            }

            // Render the corner layer by itself at 2x. Both outer tips should
            // already have 75% coverage before Backstage has disappeared.
            int width = (int)Math.Round(corners.ActualWidth * 2);
            int top = (int)Math.Ceiling(VisualTreeHelper.GetOffset(corners).Y * 2);
            var image = new RenderTargetBitmap(width, top + 1, 192, 192, PixelFormats.Pbgra32);
            image.Render(corners);
            var pixels = new byte[width * 4];
            image.CopyPixels(new Int32Rect(0, top, width, 1), pixels, pixels.Length, 0);
            Assert.InRange((int)pixels[3], 190, 192);
            Assert.InRange((int)pixels[^1], 190, 192);

            backstage.Opacity = 1d;
            Layout(window);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.Expressive;
            ribbon.IsBackstageOpen = false;
            window.UpdateLayout();
            Assert.True(qat.IsVisible);
            Assert.True(blue.IsVisible);
            Assert.True(backstage.HasAnimatedProperties);
            Assert.True(Assert.IsType<TranslateTransform>(title.RenderTransform).HasAnimatedProperties);
            var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            timeout.Tick += (_, _) => frame.Continue = false;
            timeout.Start();
            try { Dispatcher.PushFrame(frame); }
            finally { timeout.Stop(); }
            Layout(window);
            Assert.Equal(1, closed);
            Assert.False(blue.IsVisible);
            Assert.Equal(1d, left.Opacity);
            Assert.Equal(1d, right.Opacity);
            Assert.Equal(1d, qat.Opacity);
            Assert.Same(original, caption.Background);
            Assert.Equal(colored, ThemeManager.IsAccentedTitleBar);
        }
        finally
        {
            RibbonAnimation.GlobalLevel = motion;
            RibbonAnimation.RespectSystemReduceMotion = respectMotion;
            Sta.ResetApplication();
        }
    });

    private static MainWindow CreateLunaShowcase(double width, ShowcaseAppearancePreferences preferences)
    {
        var window = new MainWindow { Width = width, Height = 600, Left = -10000, Top = -10000,
            WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, ShowInTaskbar = false };
        // Exercise the real preference path without reading or saving the user's settings.
        window.Loaded -= (RoutedEventHandler)typeof(MainWindow).GetMethod("OnWindowLoaded",
            BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate(typeof(RoutedEventHandler), window);
        ApplyShowcasePreferences(window, preferences);
        return window;
    }

    private static void ApplyShowcasePreferences(MainWindow window, ShowcaseAppearancePreferences preferences)
    {
        window.ApplyAppearancePreferences(preferences);
        typeof(MainWindow).GetField("_restoringAppearance", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(window, true);
    }

    [Fact]
    public void Luna_showcase_restores_frame_and_renders_file_and_dropdown() => Sta.Run(() =>
    {
        var app = Sta.UseApplication(showcaseResources: true);
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            var window = CreateLunaShowcase(1160, new ShowcaseAppearancePreferences
            {
                Theme = Luna, FileSurface = ShowcaseFileSurface.ApplicationMenu,
                BackstageDesign = RibbonBackstageDesign.Classic2010,
                MotionLevel = RibbonAnimationLevel.None,
            });
            Assert.Equal(Visibility.Visible, window.LunaFrameToggle.Visibility);
            Assert.Equal(Visibility.Collapsed, window.AeroFrameSettingsPanel.Visibility);
            Assert.False(window.AccentedTitleBarToggle.IsChecked);
            window.LunaFrameToggle.IsChecked = true;
            string json = ShowcaseAppearancePreferencesSerializer.Serialize(window.CaptureAppearancePreferences());
            Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var saved));
            window.LunaFrameToggle.IsChecked = false;
            ApplyShowcasePreferences(window, saved);
            Assert.Equal(RibbonWindowFrameAppearance.Luna, window.FrameAppearance);
            Assert.True(window.LunaFrameToggle.IsChecked);
            Assert.Equal("Luna Menu", window.ApplicationMenuToggle.Header);
            Assert.Equal("Luna Backstage", window.BackstageLayoutSelector.Header);
            var ribbon = window.MainRibbon;
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
            ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "View"));
            window.Show();
            Layout(window);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
            {
                ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "Home"));
                Layout(window);
                Preview(window, "Luna-Home", 184, 120);
                // Show the final hover frame without moving the desktop pointer.
                var cutWash = Part<Border>(window.DemoButtonTarget, "HoverWash");
                cutWash.Opacity = 1;
                Preview(window, "Luna-Cut", 186);
                cutWash.Opacity = 0;
                window.DemoSplitTarget.IsDropDownOpen = true;
                Layout(window);
                Preview(Part<Border>(window.DemoSplitTarget, "PART_MenuHost"), "Luna-PasteMenu", dpi: 120);
                window.DemoSplitTarget.IsDropDownOpen = false;
                Layout(window);
                window.StylesGallery.IsDropDownOpen = true;
                Layout(window);
                Preview(Part<Border>(window.StylesGallery, "PART_PopupHost"), "Luna-StylesMenu", dpi: 120);
                window.StylesGallery.IsDropDownOpen = false;
                Layout(window);
                window.FontFamilyCombo.IsDropDownOpen = true;
                Layout(window);
                Preview(Part<Border>(window.FontFamilyCombo, "PART_PopupRoot"), "Luna-FontMenu", dpi: 120);
                window.FontFamilyCombo.IsDropDownOpen = false;
                Layout(window);
                ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "View"));
                Layout(window);
            }
            var file = FindFile(ribbon);
            Assert.Equal("File", file.Content);
            var face = Part<Border>(file, "Chrome");
            var caption = Part<ContentPresenter>(file, "ApplicationCaption");
            Assert.Equal(FontWeights.Normal, System.Windows.Documents.TextElement.GetFontWeight(caption));
            Assert.Equal(FontStyles.Normal, System.Windows.Documents.TextElement.GetFontStyle(caption));
            Assert.Equal(new CornerRadius(4, 4, 0, 0), face.CornerRadius);
            Assert.Equal(face.CornerRadius, Part<Border>(file, "InnerRim").CornerRadius);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.Background"), face.Background);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.SurfaceLight"), Part<Border>(file, "InnerRim").Background);
            Preview(window, "Luna-Neutral", 186);
            Preview(window, "Luna-NeutralFrame", dpi: 120);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
            {
                var group = Assert.IsType<RibbonGroup>(window.AcrylicToggle.Parent);
                group.CollapsedButton!.IsChecked = true;
                Layout(window);
                var flyout = Part<Border>(group, "PART_PopupHost");
                var wash = Part<Border>(window.AcrylicToggle, "HoverWash");
                wash.Opacity = 1;
                Preview(flyout, "Luna-GroupHover", dpi: 120);
                wash.Opacity = 0;
                SetState(window.AcrylicToggle, typeof(ButtonBase), "IsPressed", true);
                Layout(window);
                Preview(flyout, "Luna-GroupPressed", dpi: 120);
                SetState(window.AcrylicToggle, typeof(ButtonBase), "IsPressed", false);
                group.CollapsedButton.IsChecked = false;
                Layout(window);
            }
            window.AccentedTitleBarToggle.IsChecked = true;
            Layout(window);
            Preview(window, "Luna-Inactive", 186);
            SetState(file, typeof(UIElement), "IsMouseOver", true);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.HoverBackground"), face.Background);
            SetState(file, typeof(ButtonBase), "IsPressed", true);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.PressedBackground"), face.Background);
            SetState(file, typeof(ButtonBase), "IsPressed", false);
            SetState(file, typeof(UIElement), "IsMouseOver", false);
            window.TouchModeSelector.IsDropDownOpen = true;
            Layout(window);
            var popup = Part<Border>(window.TouchModeSelector, "PART_MenuHost");
            CheckPopup(popup);
            Preview(popup, "Luna-Menu");
            window.TouchModeSelector.IsDropDownOpen = false;
            Layout(window);
            ribbon.IsBackstageOpen = true;
            Layout(window);
            Assert.True(ribbon.IsApplicationMenuOpen);
            Assert.Same(app.FindResource(BrushesKey + "ApplicationButton.MenuOpenBackground"), face.Background);
            Preview(window, "Luna-File", dpi: 120);
            var menu = window.ShowcaseApplicationMenu;
            var options = (RibbonApplicationMenuButton)((StackPanel)menu.FooterContent!).Children[0];
            SetState(options, typeof(UIElement), "IsMouseOver", true);
            Layout(window);
            Preview(window, "Luna-FileHover", dpi: 120);
            SetState(options, typeof(ButtonBase), "IsPressed", true);
            Layout(window);
            Preview(window, "Luna-FilePressed", dpi: 120);
            SetState(options, typeof(ButtonBase), "IsPressed", false);
            SetState(options, typeof(UIElement), "IsMouseOver", false);
            var banner = Part<Control>(menu, "FileBanner");
            Assert.Same(window.Icon, Part<Image>(banner, "AppIcon").Source);
            Assert.Equal(window.Title, Part<TextBlock>(banner, "Title").Text);
            var saveAs = menu.Items.OfType<RibbonApplicationMenuItem>().First(row => row.HasPane);
            menu.NotifyItemClaimed(saveAs);
            Layout(window);
            Assert.Same(saveAs, menu.ActiveItem);
            Preview(window, "Luna-FilePane");
            ribbon.IsBackstageOpen = false;
            Layout(window);
            ribbon.ApplicationMenu = null;
            ribbon.IsBackstageOpen = true;
            Layout(window);
            Assert.False(ribbon.IsApplicationMenuOpen);
            Assert.True(Part<Control>(window.ShowcaseBackstage, "FileBanner").IsVisible);
            Assert.Equal(0, window.HomePageScroll.ScrollableHeight);
            Assert.NotNull(Part<Image>(window.BackstageInfoPage, "ColorIcon").Source);
            Preview(window, "Luna-Backstage", dpi: 120);
            var pageBanner = Part<Control>(window.ShowcaseBackstage, "FileBanner");
            var back = Part<Button>(window.ShowcaseBackstage, "PART_BackButton");
            Assert.True(back.IsVisible);
            Assert.True(window.CaptureAppearancePreferences().AccentedTitleBar);
            Assert.Same(Part<Border>(window, "AeroFrameHost").BorderBrush, pageBanner.BorderBrush);
            Assert.False(Part<Border>(window.ShowcaseBackstage, "FileBase").IsVisible);
            CheckBackstageRails(window, pageBanner);
            SetState(back, typeof(UIElement), "IsMouseOver", true);
            Layout(window);
            Preview(window, "Luna-BackHover", 116, 120);
            SetState(back, typeof(ButtonBase), "IsPressed", true);
            Layout(window);
            Preview(window, "Luna-BackPressed", 116, 120);
            SetState(back, typeof(ButtonBase), "IsPressed", false);
            SetState(back, typeof(UIElement), "IsMouseOver", false);
            window.Width = 640;
            Layout(window);
            Assert.True(window.HomePageScroll.ScrollableHeight > 0);
            Preview(window, "Luna-BackstageNarrow");
            window.Width = 1160;
            Layout(window);
            ribbon.IsBackstageOpen = false;
            Layout(window);
            CheckLunaFrame(window);
            window.AccentedTitleBarToggle.IsChecked = false;
            ribbon.IsBackstageOpen = true;
            Layout(window);
            Assert.False(window.CaptureAppearancePreferences().AccentedTitleBar);
            CheckBackstageRails(window, pageBanner);
            back.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, back));
            Layout(window);
            Assert.False(ribbon.IsBackstageOpen);
            Assert.False(window.AccentedTitleBarToggle.IsChecked);
            Assert.IsType<SolidColorBrush>(Part<Border>(window, "TitleBarBackgroundLayer").Background);
            window.AccentedTitleBarToggle.IsChecked = true;
            ribbon.ApplicationMenu = menu;
            Layout(window);
            CheckLunaFrame(window);
            Preview(window, "Luna-Colored", 186);
            Preview(window, "Luna-Frame", dpi: 120);
            Preview(window, "Luna-Caption", 65, 120);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
            {
                Assert.True(ribbon.AddToQuickAccess(window.TouchModeSelector));
                Layout(window);
                var touch = Assert.IsType<RibbonDropDownButton>(ribbon.QuickAccessItems[^1]);
                var trigger = Part<ToggleButton>(touch, "PART_Toggle");
                SetState(trigger, typeof(UIElement), "IsMouseOver", true);
                Layout(window);
                Assert.Same(app.FindResource(Ribbon.QatColoredHoverBackgroundKey), Part<Border>(trigger, "Chrome").Background);
                Preview(window, "Luna-QatHover", 36, 120, 310);
                SetState(trigger, typeof(ButtonBase), "IsPressed", true);
                Layout(window);
                Assert.Same(app.FindResource(Ribbon.QatColoredPressedBackgroundKey), Part<Border>(trigger, "Chrome").Background);
                Preview(window, "Luna-QatPressed", 36, 120, 310);
                SetState(trigger, typeof(ButtonBase), "IsPressed", false);
                SetState(trigger, typeof(UIElement), "IsMouseOver", false);
                ribbon.QuickAccessItems.Remove(touch);
                Layout(window);
            }

            // With the QAT below the ribbon, even Touch keeps a compact window caption.
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            ribbon.Density = RibbonDensity.Touch;
            ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "Ribbon Lab"));
            Layout(window);
            var framed = CaptionPositions(window);
            Preview(window, "Luna-CaptionFrameOn", 92, 120);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
            {
                Preview(window, "Luna-LabTouch", 270, 120);
                var lab = ribbon.SelectedTab;
                ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "Home"));
                Layout(window);
                Preview(window, "Luna-HomeTouch", 270, 120);
                ribbon.SelectedTab = lab;
                Layout(window);
            }
            window.LunaFrameToggle.IsChecked = false;
            Layout(window);
            Assert.Equal(framed, CaptionPositions(window));
            Preview(window, "Luna-CaptionFrameOff", 92, 120);
            window.LunaFrameToggle.IsChecked = true;
            ribbon.Density = RibbonDensity.Compact;
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
            ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "View"));
            Layout(window);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS")))
            {
                window.ProtectedViewMessage.IsOpen = true;
                window.SecurityNoticeMessage.IsOpen = true;
                Layout(window);
                Preview(window, "Luna-Messages", 270);
                window.ProtectedViewMessage.Dismiss();
                window.SecurityNoticeMessage.Dismiss();
                ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "Ribbon Lab"));
                window.LunaFrameToggle.IsChecked = false;
                Layout(window);
                Preview(window, "Luna-NoFrame", 186, 120);
                window.LunaFrameToggle.IsChecked = true;
                ribbon.SelectedTab = ribbon.Tabs.Single(tab => Equals(tab.Header, "View"));
                Layout(window);
            }
            SetState(file, typeof(UIElement), "IsMouseOver", true);
            SetState(Part<ToggleButton>(window.QatIconAppearanceSelector, "PART_Toggle"), typeof(UIElement), "IsMouseOver", true);
            SetState(window.PageWidthButton, typeof(ButtonBase), "IsPressed", true);
            Layout(window);
            Preview(window, "Luna-States", 186);
            SetState(file, typeof(UIElement), "IsMouseOver", false);
            SetState(window.PageWidthButton, typeof(ButtonBase), "IsPressed", false);
            SetState(Part<ToggleButton>(window.QatIconAppearanceSelector, "PART_Toggle"), typeof(UIElement), "IsMouseOver", false);
            window.QatIconAppearanceSelector.IsDropDownOpen = true;
            Layout(window);
            Preview(window, "Luna-Pressed", 186);
            window.QatIconAppearanceSelector.IsDropDownOpen = false;
            ThemeManager.SetAccent(app, Colors.LemonChiffon);
            Layout(window);
            var autoTile = Assert.IsType<RibbonGalleryItem>(window.AccentGallery.SelectedItem);
            var autoLabel = Assert.IsType<TextBlock>(Assert.IsType<Border>(autoTile.Content).Child);
            Assert.Equal(Colors.Black, ColorOf(autoLabel.Foreground));
            Preview(window, "Luna-LightAccent", 186);
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_scrollbars_raise_both_axes_and_reverse_the_bevel_on_press_and_drag() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccentedTitleBar(app, true);
            var viewer = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Visible,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                Content = new TextBlock
                {
                    Width = 940, Height = 600, Padding = new Thickness(12), LineHeight = 24,
                    Text = "Quarterly report.docx\nMeeting notes.docx\nRibbonKit roadmap.docx\nOffice 2007 theme plan.docx",
                },
            };
            var window = Host(viewer);
            window.Title = "Recent Documents";
            window.FrameAppearance = RibbonWindowFrameAppearance.Luna;
            window.Width = 320;
            window.Height = 196;
            window.Show();
            // Show the active caption without activating the off-screen HWND.
            SetState(window, typeof(Window), "IsActive", true);
            Layout(window);
            Preview(window, "Luna-ScrollBars", dpi: 120);

            foreach (var axis in new[] { Orientation.Vertical, Orientation.Horizontal })
            {
                var bar = Part<ScrollBar>(viewer, $"PART_{axis}ScrollBar");
                var vertical = axis == Orientation.Vertical;
                var up = Part<RepeatButton>(bar, "DecreaseButton");
                var down = Part<RepeatButton>(bar, "IncreaseButton");
                Assert.Same(vertical ? ScrollBar.LineUpCommand : ScrollBar.LineLeftCommand, up.Command);
                Assert.Same(vertical ? ScrollBar.LineDownCommand : ScrollBar.LineRightCommand, down.Command);
                foreach (var arrow in new[] { up, down })
                {
                    var face = Part<Border>(arrow, "Chrome");
                    Assert.Equal(face.ActualWidth, face.ActualHeight, 2);
                    Assert.Equal(Colors.White, ColorOf(face.BorderBrush));
                    Assert.Equal(new CornerRadius(2), face.CornerRadius);
                    CheckGradientAxis(face, arrow, vertical);
                    CheckInnerBevel(arrow);
                    SetState(arrow, typeof(UIElement), "IsMouseOver", true);
                    Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbHover"), face.Background);
                    SetState(arrow, typeof(ButtonBase), "IsPressed", true);
                    Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbPressed"), face.Background);
                    Assert.Equal(Colors.White, ColorOf(face.BorderBrush));
                    CheckInnerBevel(arrow, recessed: true);
                    SetState(arrow, typeof(ButtonBase), "IsPressed", false);
                    SetState(arrow, typeof(UIElement), "IsMouseOver", false);
                }

                var thumb = Part<Thumb>(bar, "Thumb");
                var pill = Part<Border>(thumb, "Pill");
                Assert.Equal(Colors.White, ColorOf(pill.BorderBrush));
                CheckGradientAxis(pill, thumb, !vertical);
                var bounds = pill.TransformToAncestor(thumb).TransformBounds(new Rect(pill.RenderSize));
                Assert.Equal(vertical, bounds.Height > bounds.Width);
                var grip = Part<Grid>(thumb, "Grip");
                Assert.True(grip.IsVisible);
                var ribs = grip.TransformToAncestor(thumb).TransformBounds(new Rect(grip.RenderSize));
                Assert.Equal(vertical, ribs.Width < ribs.Height);
                CheckInnerBevel(thumb);
                SetState(thumb, typeof(UIElement), "IsMouseOver", true);
                Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbHover"), pill.Background);
                CheckGradientAxis(pill, thumb, !vertical);
                SetState(thumb, typeof(Thumb), "IsDragging", true);
                Assert.Same(app.FindResource(BrushesKey + "ScrollBar.ThumbPressed"), pill.Background);
                CheckInnerBevel(thumb, recessed: true);
                CheckGradientAxis(pill, thumb, !vertical);
                SetState(thumb, typeof(Thumb), "IsDragging", false);
                SetState(thumb, typeof(UIElement), "IsMouseOver", false);
                Assert.Same(app.FindResource(BrushesKey + "ScrollBar.Thumb"), pill.Background);
            }

            foreach (double scale in new[] { 1d, 1.25, 1.5, 2d })
            {
                SetLayoutDpi(window, scale);
                foreach (var axis in new[] { Orientation.Vertical, Orientation.Horizontal })
                {
                    var bar = Part<ScrollBar>(viewer, $"PART_{axis}ScrollBar");
                    var frame = Part<Border>(bar, "Root");
                    Assert.Equal(new Thickness(1), frame.BorderThickness);
                    Assert.Same(app.FindResource(BrushesKey + "Control.CompanionBorder"), frame.BorderBrush);
                    Assert.Equal(Colors.White, ColorOf(frame.Background));
                    Assert.NotEqual(ColorOf(frame.Background), ColorOf(frame.BorderBrush));
                    var rail = Part<Grid>(bar, "Rail");
                    foreach (string name in new[] { "DecreaseButton", "IncreaseButton" })
                    {
                        var arrow = Part<RepeatButton>(bar, name);
                        Assert.Equal(arrow.ActualWidth, arrow.ActualHeight, 2);
                        Assert.Equal(axis == Orientation.Vertical ? rail.ActualWidth : rail.ActualHeight, arrow.ActualWidth, 2);
                        Assert.InRange(arrow.ActualWidth, 15, 17);
                    }
                }
            }
        }
        finally { Sta.ResetApplication(); }
    });

    private static void CheckGradientAxis(Border face, Control control, bool vertical)
    {
        var gradient = Assert.IsType<LinearGradientBrush>(face.Background);
        var transform = face.TransformToAncestor(control);
        var axis = transform.Transform(gradient.EndPoint) - transform.Transform(gradient.StartPoint);
        Assert.Equal(vertical ? new Vector(0, 1) : new Vector(1, 0), axis);
    }

    private static void CheckInnerBevel(Control control, bool recessed = false)
    {
        var bevel = Part<Border>(control, "InnerBevel");
        Assert.True(bevel.IsVisible);
        Assert.False(bevel.IsHitTestVisible);
        if (control is RepeatButton or Thumb or ToggleButton)
        {
            Assert.Equal(new Thickness(0, 0, 1, 1), bevel.BorderThickness);
            Assert.Same(control.FindResource(BrushesKey + "ScrollBar.Glyph"), bevel.BorderBrush);
            Assert.Null(bevel.Background);
        }
        else
        {
            Assert.IsType<LinearGradientBrush>(bevel.BorderBrush);
            Assert.Equal(new Thickness(1), bevel.BorderThickness);
            Assert.IsType<DrawingBrush>(bevel.Background);
        }
        Assert.Equal(recessed, !bevel.RenderTransform.Value.IsIdentity);
    }

    [Theory]
    [InlineData(RibbonQuickAccessPosition.BelowRibbon)]
    [InlineData(RibbonQuickAccessPosition.TitleBar)]
    [InlineData(RibbonQuickAccessPosition.TabRow)]
    public void Luna_minimized_body_overlays_lower_qat_and_messages_from_the_tab_edge(RibbonQuickAccessPosition position) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var notice = new RibbonMessage { Title = "PROTECTED VIEW", Message = "Be careful with files from the Internet." };
            var other = new RibbonMessage { Message = "Another notice", IsOpen = false };
            var ribbon = new Ribbon
            {
                IsMinimized = true, Density = RibbonDensity.Touch, QuickAccessPosition = position,
                QuickAccessItems = { new RibbonButton { Header = "Save", Size = RibbonControlSize.Small } },
                MessageBar = new RibbonMessageBar { Items = { notice, other } },
            };
            var tab = new RibbonTab { Header = "Insert" };
            tab.Groups.Add(new RibbonGroup { Header = "Tables", Items = { new RibbonButton { Header = "Table" } } });
            ribbon.Tabs.Add(tab);
            var document = new Border();
            DockPanel.SetDock(ribbon, Dock.Top);
            var window = Host(new DockPanel { Children = { ribbon, document } });
            window.Show();
            Layout(window);
            var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var popup = Part<Popup>(tabs, "PART_MinimizedBodyPopup");
            var qat = Part<Border>(ribbon, "QatBelowHost");
            var header = Part<Grid>(tabs, "PART_TabHeaderHost");
            if (position == RibbonQuickAccessPosition.BelowRibbon)
            {
                Assert.Equal(new Thickness(0, 1, 0, 1), qat.BorderThickness);
                Assert.Equal(ColorOf(Part<Border>(ribbon, "MinimizedDivider").Background), ColorOf(qat.BorderBrush));
            }

            CheckOverlay();
            other.IsOpen = true;
            ribbon.FlowDirection = FlowDirection.RightToLeft;
            ribbon.MessageBar.Margin = new Thickness(0, 3, 0, 7);
            Layout(window);
            CheckOverlay();
            notice.Dismiss();
            other.Dismiss();
            ribbon.FlowDirection = FlowDirection.LeftToRight;
            ribbon.Density = RibbonDensity.Compact;
            Layout(window);
            CheckOverlay();
            if (position == RibbonQuickAccessPosition.BelowRibbon)
                Assert.Equal(1, qat.BorderThickness.Top);
            else
                Assert.True(Part<Border>(ribbon, "MinimizedDivider").IsVisible);
            ribbon.IsMinimized = false;
            Layout(window);
            Assert.Equal(0, qat.BorderThickness.Top);

            void CheckOverlay()
            {
                var documentTop = document.TranslatePoint(new Point(), window).Y;
                var messageWasOpen = notice.IsOpen;
                var bottom = header.TranslatePoint(new Point(0, header.ActualHeight), ribbon).Y;
                if (position == RibbonQuickAccessPosition.BelowRibbon)
                    Assert.Equal(bottom, qat.TranslatePoint(new Point(), ribbon).Y, 3);
                Assert.True(ribbon.OpenMinimizedTabBody(tab));
                Layout(window);
                Assert.Same(ribbon, popup.PlacementTarget);
                Assert.True(popup.IsOpen);
                Assert.Equal(ribbon.ActualWidth, popup.PlacementRectangle.Width);
                Assert.Equal(bottom, popup.PlacementRectangle.Bottom, 3);
                Assert.Equal(documentTop, document.TranslatePoint(new Point(), window).Y, 3);
                ribbon.CloseMinimizedTabBody();
                Layout(window);
                Assert.Equal(documentTop, document.TranslatePoint(new Point(), window).Y, 3);
                Assert.Equal(position == RibbonQuickAccessPosition.BelowRibbon, qat.IsVisible);
                Assert.Equal(messageWasOpen, notice.IsVisible);
            }
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_message_uses_the_caption_close_face_but_only_dismisses_its_own_row() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var notice = new RibbonMessage { Title = "Notice", Message = "First" };
            var other = new RibbonMessage { Message = "Second", IsDismissible = false };
            var ribbon = new Ribbon { MessageBar = new RibbonMessageBar { Items = { notice, other } } };
            ribbon.Tabs.Add(new RibbonTab { Header = "Home" });
            var window = Host(ribbon);
            window.Show();
            Layout(window);

            var panel = Part<Border>(notice, "PART_Root");
            Assert.Equal(Color.FromRgb(255, 255, 225), ColorOf(panel.Background));
            var dismiss = Part<Button>(notice, "PART_CloseButton");
            var close = Part<Button>(window, "PART_CloseButton");
            Assert.True(dismiss.Focusable);
            Assert.Null(dismiss.Command);
            Assert.Equal(Visibility.Collapsed, Part<Button>(other, "PART_CloseButton").Visibility);
            var face = Part<Border>(dismiss, "Chrome");
            var captionFace = Part<Border>(close, "Chrome");
            Assert.Equal(captionFace.RenderSize, face.RenderSize);
            Assert.Equal(captionFace.CornerRadius, face.CornerRadius);
            Assert.Equal(captionFace.BorderThickness, face.BorderThickness);
            Assert.Equal(ColorOf(Part<Border>(close, "Rim").Background), ColorOf(Part<Border>(dismiss, "Rim").Background));
            var glyph = Part<System.Windows.Shapes.Path>(dismiss, "Glyph");
            var captionGlyph = Part<System.Windows.Shapes.Path>(close, "Glyph");
            Assert.Equal(captionGlyph.Data.ToString(), glyph.Data.ToString());
            Assert.Equal(captionGlyph.StrokeThickness, glyph.StrokeThickness);
            Assert.Equal(ColorOf(captionGlyph.Stroke), ColorOf(glyph.Stroke));
            Assert.Same(captionFace.Background, face.Background);
            foreach (var button in new[] { close, dismiss })
                SetState(button, typeof(UIElement), "IsMouseOver", true);
            Assert.Same(app.FindResource(BrushesKey + "CaptionButton.CloseHoverBackground"), face.Background);
            Assert.Same(captionFace.Background, face.Background);
            foreach (var button in new[] { close, dismiss })
                SetState(button, typeof(ButtonBase), "IsPressed", true);
            Assert.Same(app.FindResource(BrushesKey + "CaptionButton.ClosePressedBackground"), face.Background);
            Assert.Same(captionFace.Background, face.Background);
            foreach (var button in new[] { close, dismiss })
            {
                CheckInnerBevel(button, recessed: true);
                SetState(button, typeof(ButtonBase), "IsPressed", false);
                SetState(button, typeof(UIElement), "IsMouseOver", false);
                CheckInnerBevel(button);
            }

            ribbon.Density = RibbonDensity.Touch;
            window.FlowDirection = FlowDirection.RightToLeft;
            Layout(window);
            Assert.True(dismiss.ActualWidth >= 44 && dismiss.ActualHeight >= 44);
            dismiss.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, dismiss));
            Layout(window);
            Assert.False(notice.IsOpen);
            Assert.True(other.IsPresented);
            Assert.True(window.IsVisible);
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_collapsed_group_adapts_commands_to_the_white_flyout() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var normal = new RibbonButton { Header = "Search" };
            var toggle = new RibbonToggleButton { Header = "Folders" };
            var drop = new RibbonDropDownButton { Header = "Views" };
            var split = new RibbonSplitButton { Header = "Organize" };
            var group = new RibbonGroup { Header = "Explorer", Items = { normal, toggle, drop, split } };
            var window = Host(new StackPanel { Orientation = Orientation.Horizontal, Height = 100, Children = { group } });
            window.Show();
            Layout(window);
            var popup = Part<Border>(group, "PART_PopupHost");
            var hover = Part<Border>(normal, "HoverWash");
            string key = BrushesKey + "Control.HoverBackground";
            Assert.Same(app.FindResource(key), hover.Background);
            group.SetSizeState(RibbonGroupSizeState.Collapsed);
            group.CollapsedButton!.IsChecked = true;
            Layout(window);
            Assert.NotNull(group.FlyoutContent);
            CheckPopup(popup);
            var raised = Assert.IsType<DrawingBrush>(hover.Background);
            var pressed = Assert.IsType<LinearGradientBrush>(Part<Border>(normal, "PressWash").Background);
            Assert.Same(raised, Part<Border>(toggle, "HoverWash").Background);
            Assert.Same(app.FindResource(BrushesKey + "Control.PressedBackground"),
                Part<Border>(group.CollapsedButton, "Chrome").Background);

            var drawing = new DrawingVisual();
            using (var dc = drawing.RenderOpen())
            {
                dc.DrawRectangle(raised, null, new Rect(0, 0, 40, 40));
                dc.DrawRectangle(pressed, null, new Rect(40, 0, 40, 40));
            }
            var bitmap = new RenderTargetBitmap(80, 40, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawing);
            var pixels = new uint[80 * 40];
            bitmap.CopyPixels(pixels, 80 * 4, 0);
            Assert.Equal(0xFFFFFFFFu, pixels[20 * 80 + 20]);
            Assert.Equal(0xFFEFEFEFu, pixels[20 * 80 + 60]);

            var ink = CaptionColor(toggle);
            SetState(toggle, typeof(ButtonBase), "IsPressed", true);
            Assert.Equal(ink, CaptionColor(toggle));
            SetState(toggle, typeof(ButtonBase), "IsPressed", false);
            foreach (var button in new ButtonBase[] { Part<ToggleButton>(drop, "PART_Toggle"),
                Part<Button>(split, "PART_Primary"), Part<ToggleButton>(split, "PART_Toggle") })
            {
                var face = Part<Border>(button, "Chrome");
                SetState(button, typeof(UIElement), "IsMouseOver", true);
                Assert.Same(raised.Drawing, Assert.IsType<DrawingBrush>(face.Background).Drawing);
                SetState(button, typeof(ButtonBase), "IsPressed", true);
                Assert.Same(pressed, face.Background);
                SetState(button, typeof(ButtonBase), "IsPressed", false);
                SetState(button, typeof(UIElement), "IsMouseOver", false);
            }

            var added = new RibbonButton { Header = "New" };
            group.Items.Add(added);
            Assert.Same(raised, added.FindResource(key));
            group.Items.Remove(added);
            Assert.Same(app.FindResource(key), added.FindResource(key));
            group.SetSizeState(RibbonGroupSizeState.Large);
            Layout(window);
            Assert.Null(group.FlyoutContent);
            Assert.Same(app.FindResource(key), hover.Background);
            Assert.Same(app.FindResource(BrushesKey + "Control.PressedBackground"),
                Part<Border>(normal, "PressWash").Background);
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_toolbar_states_and_popup_hosts_use_separate_paint() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var search = new RibbonButton { Header = "Search" };
            var folders = new RibbonToggleButton { Header = "Folders", IsChecked = true };
            var up = new RibbonButton { Header = "Up" };
            var drop = new RibbonDropDownButton { Header = "Views", DropDownHeader = "Choose a view" };
            var row = new RibbonMenuItem { Header = "Thumbnails" };
            drop.Items.Add(row);
            var split = new RibbonSplitButton { Header = "Paste", DropDownHeader = "Paste options",
                Items = { new RibbonMenuItem { Header = "Keep text only" } } };
            var gallery = new InRibbonGallery { DropDownHeader = "Styles",
                Items = { new RibbonGalleryItem { Content = "Normal" } } };
            var group = new RibbonGroup { Header = "Collapsed" };
            var qat = new RibbonQuickAccessToolBar();
            var toolbar = new StackPanel { Orientation = Orientation.Horizontal,
                Children = { search, folders, up, drop, split, gallery, group, qat }, Height = 88 };
            var window = Host(toolbar);
            window.Show();
            Layout(window);
            SetState(up, typeof(ButtonBase), "IsPressed", true);
            Layout(window);
            foreach (var (control, part, state) in new (Control, string, string)[]
            {
                (search, "HoverWash", "Hover"), (folders, "CheckWash", "Checked"), (up, "PressWash", "Pressed")
            })
            {
                var face = Part<Border>(control, part);
                Assert.Equal(control == search ? 0 : 1, face.Opacity);
                Assert.Same(app.FindResource(BrushesKey + "Control." + state + "Background"), face.Background);
                Assert.Equal(new Thickness(1), face.BorderThickness);
            }
            foreach (var button in new ButtonBase[] { Part<ToggleButton>(drop, "PART_Toggle"),
                Part<Button>(split, "PART_Primary"), Part<ToggleButton>(split, "PART_Toggle"),
                Part<RepeatButton>(gallery, "PART_LineUp"), Part<RepeatButton>(gallery, "PART_LineDown"),
                Part<ToggleButton>(gallery, "PART_ExpandToggle") })
            {
                SetState(button, typeof(UIElement), "IsMouseOver", true);
                var face = Part<Border>(button, "Chrome");
                Assert.Same(Assert.IsType<DrawingBrush>(Part<Border>(search, "HoverWash").Background).Drawing,
                    Assert.IsType<DrawingBrush>(face.Background).Drawing);
                SetState(button, typeof(UIElement), "IsMouseOver", false);
            }
            CheckPopup(Part<Border>(split, "PART_MenuHost"));
            CheckPopup(Part<Border>(gallery, "PART_PopupHost"));
            CheckPopup(Part<Border>(group, "PART_PopupHost"));
            CheckPopup(Part<Border>(qat, "PART_OverflowPopupHost"));
            var body = Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "Ribbon.BodyBackground"));
            void CheckHeader(Control control)
            {
                var header = Part<Border>(control, "DropDownHeaderHost");
                Assert.True(header.IsVisible);
                var background = Assert.IsType<LinearGradientBrush>(header.Background);
                Assert.Same(body.GradientStops, background.GradientStops);
                Assert.Equal(body.StartPoint, background.StartPoint);
                Assert.Equal(body.EndPoint, background.EndPoint);
            }

            split.IsDropDownOpen = true;
            Layout(window);
            CheckHeader(split);
            split.IsDropDownOpen = false;
            Layout(window);
            drop.IsDropDownOpen = true;
            Layout(window);
            CheckHeader(drop);
            CheckPopup(Part<Border>(drop, "PART_MenuHost"));
            Assert.Equal(Colors.White, CaptionColor(drop));
            SetState(row, typeof(UIElement), "IsMouseOver", true);
            Assert.Equal(ColorOf((Brush)app.FindResource(BrushesKey + "Accent")), ColorOf(Part<Border>(row, "Chrome").Background));
            Assert.Equal(Colors.White, ColorOf(row.Foreground));
            drop.IsDropDownOpen = false;
            Layout(window);
            Assert.Equal(CaptionColor(search), CaptionColor(drop));
            gallery.IsDropDownOpen = true;
            Layout(window);
            CheckHeader(gallery);
            var expand = Part<ToggleButton>(gallery, "PART_ExpandToggle");
            Assert.Same(app.FindResource(BrushesKey + "Control.PressedBackground"), Part<Border>(expand, "Chrome").Background);
            gallery.IsDropDownOpen = false;
            var sub = new MenuItem { Header = "More", Items = { new MenuItem { Header = "List" } } };
            var context = new ContextMenu { PlacementTarget = search, Items = { sub } };
            Ribbon.ApplyModernMenuStyle(context);
            context.IsOpen = true;
            try
            {
                Layout(window);
                CheckPopup(Assert.IsType<Border>(VisualTreeHelper.GetChild(context, 0)));
                CheckPopup(Assert.IsType<Border>(Part<Popup>(sub, "PART_Popup").Child));
            }
            finally { context.IsOpen = false; }
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_toolbar_keeps_the_bevel_at_the_edges_and_lightens_only_pressed_labels() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            ThemeManager.SetAccent(app, Colors.LemonChiffon);
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            var normal = new RibbonButton { Header = "Up" };
            var toggle = new RibbonToggleButton { Header = "Folders", IsChecked = true };
            var split = new RibbonSplitButton { Header = "Views" };
            var window = Host(new StackPanel { Orientation = Orientation.Horizontal,
                Children = { normal, toggle, split }, Height = 88 });
            window.Show();
            Layout(window);
            var dark = ColorOf((Brush)app.FindResource(BrushesKey + "Text.Primary"));
            var primary = Part<Button>(split, "PART_Primary");
            foreach (var (owner, button) in new (Control, ButtonBase)[] { (normal, normal), (toggle, toggle), (split, primary) })
            {
                Assert.Equal(dark, CaptionColor(owner));
                SetState(button, typeof(ButtonBase), "IsPressed", true);
                Assert.Equal(Colors.White, CaptionColor(owner));
                SetState(button, typeof(ButtonBase), "IsPressed", false);
                Assert.Equal(dark, CaptionColor(owner));
            }
            split.Layout = RibbonSplitButtonLayout.Vertical;
            Layout(window);
            var arrow = Part<ToggleButton>(split, "PART_Toggle");
            SetState(arrow, typeof(ButtonBase), "IsPressed", true);
            Assert.Equal(Colors.White, ColorOf(Part<TextBlock>(arrow, "VerticalCaption").Foreground));
            Assert.Equal(dark, CaptionColor(split));
            SetState(arrow, typeof(ButtonBase), "IsPressed", false);

            // Sample the same brushes WPF paints on the command. A broad dark fade on a
            // tall button can pass endpoint checks yet look unlike Explorer's shallow rim.
            var hover = Part<Border>(normal, "HoverWash").Background;
            var down = Part<Border>(normal, "PressWash").Background;
            var check = Part<Border>(toggle, "CheckWash").Background;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                // Each template border paints in its own coordinate space. Offset the
                // drawing context, so the absolute brush origin moves with each face.
                var face = new Rect(0, 0, 80, 56);
                dc.DrawRectangle(hover, null, face);
                dc.PushTransform(new TranslateTransform(0, 56));
                dc.DrawRectangle(down, null, face);
                dc.Pop();
                dc.PushTransform(new TranslateTransform(0, 112));
                dc.DrawRectangle(check, null, face);
                dc.Pop();
            }
            var bitmap = new RenderTargetBitmap(80, 168, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var pixels = new byte[80 * 168 * 4];
            bitmap.CopyPixels(pixels, 80 * 4, 0);
            int Red(int x, int y) => pixels[(y * 80 + x) * 4 + 2];
            Assert.InRange(Red(40, 28), 241, 250);
            Assert.InRange(Red(40, 8) - Red(40, 46), 0, 10);
            Assert.True(Red(40, 28) - Red(79, 28) >= 12);
            Assert.True(Red(40, 28) - Red(40, 55) >= 12);
            Assert.InRange(Red(40, 84), 221, 234);
            Assert.InRange(Math.Abs(Red(40, 64) - Red(40, 102)), 0, 6);
            Assert.True(Red(40, 56) < Red(40, 84));
            Assert.InRange(Red(40, 140), 253, 255);
        }
        finally { RibbonAnimation.GlobalLevel = motion; Sta.ResetApplication(); }
    });

    [Theory]
    [InlineData(96)]
    [InlineData(120)]
    [InlineData(144)]
    [InlineData(192)]
    public void Luna_toolbar_and_inner_bevel_have_constant_depth_in_dips(int dpi) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, Luna);
            double scale = dpi / 96.0;
            foreach (var (key, bottomRight) in new[]
            {
                ("Control.HoverBackground", true), ("Bevel.Shade", true),
                ("Control.PressedBackground", false), ("Control.CheckedBackground", false),
            })
            {
                var brush = (Brush)app.FindResource(BrushesKey + key);
                byte[] Rim(int width, int height)
                {
                    var drawing = new DrawingVisual();
                    using (var dc = drawing.RenderOpen())
                    {
                        var bounds = new Rect(0, 0, width, height);
                        dc.DrawRectangle(Brushes.White, null, bounds);
                        dc.DrawRectangle(brush, null, bounds);
                    }
                    int w = (int)(width * scale), h = (int)(height * scale);
                    var bitmap = new RenderTargetBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32);
                    bitmap.Render(drawing);
                    var pixels = new byte[w * h * 4];
                    bitmap.CopyPixels(pixels, w * 4, 0);
                    byte Red(int x, int y) => pixels[4 * (y * w + x) + 2];
                    // Compare all pixels in the outer five DIPs, away from the corners.
                    return Enumerable.Range(0, (int)(5 * scale))
                        .SelectMany(i => bottomRight
                            ? new[] { Red(w - 1 - i, h / 2), Red(w / 2, h - 1 - i) }
                            : new[] { Red(w / 2, i) }).ToArray();
                }
                var square = Rim(24, 24);
                Assert.Equal(square, Rim(144, 24)); // Cut in a wide command stack
                Assert.Equal(square, Rim(24, 96));
                Assert.Equal(square, Rim(80, 56));
                int stride = bottomRight ? 2 : 1;
                for (int axis = 0; axis < stride; axis++)
                {
                    // Raised faces alternate right and bottom. Recessed faces sample the top.
                    double depth = (bottomRight && axis == 0 ? 2 : 3) * scale;
                    var edge = square.Where((_, i) => i % stride == axis).ToArray();
                    Assert.True(edge[0] < edge[^1]);
                    if (bottomRight)
                        Assert.True(edge[(int)Math.Floor(depth) - 1] < edge[^1]);
                    Assert.All(edge.Skip((int)Math.Ceiling(depth)), value => Assert.Equal(edge[^1], value));
                }
            }
        }
        finally { Sta.ResetApplication(); }
    });

    private static Color CaptionColor(Control command) =>
        ColorOf(Part<StackPanel>(command, "LargeLayout").Children.OfType<TextBlock>().Single().Foreground);

    // Exercise the real template triggers without sending input to the user's desktop.
    private static void SetState(DependencyObject target, Type owner, string name, bool value) =>
        target.SetValue((DependencyPropertyKey)owner.GetField(name + "PropertyKey",
            BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!, value);

    private static ToggleButton FindFile(DependencyObject root)
    {
        var pending = new Queue<DependencyObject>();
        pending.Enqueue(root);
        while (pending.TryDequeue(out var element))
        {
            if (element is ToggleButton { Name: "PART_ApplicationButton" } button) return button;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                pending.Enqueue(VisualTreeHelper.GetChild(element, i));
        }
        throw new InvalidOperationException("Missing File button.");
    }

    private static void CheckBackstageRails(RibbonWindow window, Control banner)
    {
        // Sample the same 125% scale as the reference. Include the final caption
        // pixel, the ribbon shadow behind the adorner and both ends of the banner.
        var host = Part<Border>(window, "AeroFrameHost");
        var rails = Part<Border>(window, "LunaClientRails");
        Assert.False(rails.IsHitTestVisible);
        Assert.True(rails.IsVisible);
        const double scale = 1.25;
        int w = (int)Math.Round(host.ActualWidth * scale);
        int h = (int)Math.Round(host.ActualHeight * scale);
        var image = new RenderTargetBitmap(w, h, 120, 120, PixelFormats.Pbgra32);
        image.Render(host);
        var pixels = new int[w * h];
        image.CopyPixels(pixels, w * 4, 0);
        var color = ColorOf(host.BorderBrush);
        int blue = (color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;
        int side = (int)Math.Round(host.BorderThickness.Left * scale);
        int captionEnd = (int)Math.Round(rails.TranslatePoint(new Point(), host).Y * scale);
        int bannerTop = (int)Math.Round(banner.TranslatePoint(new Point(), host).Y * scale);
        int bannerEnd = bannerTop + (int)Math.Round(banner.ActualHeight * scale);
        Assert.Equal(captionEnd, bannerTop);
        // The normal caption has a second highlight just above its lower edge.
        // The open surface should read as one band across that whole region.
        for (int y = captionEnd - (window.IsActive ? 8 : 1); y <= bannerTop + 1; y++)
            Assert.Equal(blue, pixels[y * w + w / 2]);
        for (int y = captionEnd - 1; y < h; y++)
        {
            int width = side + (y >= bannerTop && y < bannerEnd ? 1 : 0);
            for (int x = 0; x < width; x++)
            {
                Assert.Equal(blue, pixels[y * w + x]);
                Assert.Equal(blue, pixels[y * w + w - 1 - x]);
            }
        }
    }

    private static void CheckNeutralFrameEdges(Border frame, double scale)
    {
        int w = (int)Math.Round(frame.ActualWidth * scale);
        int h = (int)Math.Round(frame.ActualHeight * scale);
        var image = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        image.Render(frame);
        var pixels = new int[w * h];
        image.CopyPixels(pixels, w * 4, 0);
        var color = ColorOf(frame.BorderBrush);
        int blue = (color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;

        // Each midpoint must have exactly four DIPs of opaque frame before the client begins.
        int edge = (int)Math.Round(4 * scale);
        for (int i = 0; i <= edge; i++)
        {
            Assert.Equal(i < edge, pixels[i * w + w / 2] == blue);
            Assert.Equal(i < edge, pixels[(h - 1 - i) * w + w / 2] == blue);
            Assert.Equal(i < edge, pixels[h / 2 * w + i] == blue);
            Assert.Equal(i < edge, pixels[h / 2 * w + w - 1 - i] == blue);
        }
    }

    private static void CheckLunaFrame(RibbonWindow window)
    {
        var frame = Part<Border>(window, "AeroFrameHost");
        var title = Part<Border>(window, "TitleBarBackgroundLayer");
        var corners = Part<Grid>(window, "LunaInnerCorners");
        Assert.Equal(Visibility.Visible, corners.Visibility);
        Assert.Equal(1, Grid.GetRow(corners));
        Assert.Equal(1, Grid.GetRowSpan(corners));
        Assert.Equal(new Thickness(-4, -4, -4, 0), title.Margin);
        Assert.False(title.IsHitTestVisible);
        Assert.Equal(frame.ActualWidth, title.ActualWidth, 3);
        Assert.Equal(0, title.TranslatePoint(new Point(), frame).Y, 3);
        Assert.Equal(title.ActualHeight, corners.TranslatePoint(new Point(), frame).Y, 3);
        Assert.Equal(4, corners.Children.Count);
        foreach (FrameworkElement tip in corners.Children)
        {
            Assert.Equal(3, tip.Width);
            Assert.Equal(3, tip.Height);
            Assert.Same(frame.BorderBrush, Assert.IsType<System.Windows.Shapes.Path>(tip).Fill);
        }

        // Compare both former side strips against the unoccupied middle of the caption.
        // Render at 2x so the tiny curves can also be sampled inside the client area.
        int w = (int)Math.Round(frame.ActualWidth * 2), h = (int)Math.Round(frame.ActualHeight * 2);
        var bitmap = new RenderTargetBitmap(w, h, 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(frame);
        var pixels = new int[w * h];
        bitmap.CopyPixels(pixels, w * 4, 0);
        int Pixel(int x, int y) => pixels[y * w + x];
        int bottom = (int)Math.Round(title.ActualHeight * 2);
        var bevel = Part<Border>(window, "LunaCaptionLip");
        Assert.True(bevel.IsVisible);
        Assert.False(bevel.IsHitTestVisible);
        int bevelTop = (int)Math.Floor(bevel.TranslatePoint(new Point(), frame).Y * 2);
        for (int y = 0; y < bevelTop - 1; y++)
        {
            Assert.Equal(Pixel(w / 2, y), Pixel(2, y));
            Assert.Equal(Pixel(w / 2, y), Pixel(w - 3, y));
        }
        int side = (int)(frame.BorderThickness.Left * 2);
        int foot = (int)(frame.BorderThickness.Bottom * 2);
        // Compare the rails and corner fills with the active or inactive frame brush.
        var ink = ColorOf(frame.BorderBrush);
        int blue = (ink.A << 24) | (ink.R << 16) | (ink.G << 8) | ink.B;
        // The lower bevel stops inside the rails. Both outside strips must
        // already be the frame color on the final scanline of the caption.
        foreach (int x in new[] { side / 2, w - 1 - side / 2 })
        {
            Assert.Equal(blue, Pixel(x, bottom - 1));
            Assert.Equal(blue, Pixel(x, bottom));
        }
        Assert.NotEqual(blue, Pixel(w / 2, bottom - 1));
        foreach (int x in new[] { side, w - side - 1 })
        {
            Assert.Equal(blue, Pixel(x, bottom + 1));
            Assert.Equal(blue, Pixel(x, h - foot - 2));
            Assert.NotEqual(blue, Pixel(x, h - foot - 9));
        }
    }

    private static void CheckPopup(Border popup)
    {
        Assert.Equal(Colors.White, ColorOf(popup.Background));
        Assert.Equal(Color.FromRgb(160, 160, 160), ColorOf(popup.BorderBrush));
        Assert.Equal(new Thickness(1), popup.BorderThickness);
        Assert.Equal(new CornerRadius(0), popup.CornerRadius);
    }

    private static Color ColorOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static T Part<T>(Control control, string name) where T : FrameworkElement =>
        Assert.IsAssignableFrom<T>(control.Template.FindName(name, control));

    private static RibbonWindow Host(UIElement content) => new()
    {
        Content = content, Width = 760, Height = 380, Top = -10000, Left = -10000,
        ShowActivated = false, ShowInTaskbar = false,
    };

    private static void Layout(Window window)
    {
        Sta.Drain(DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }

    private static void Preview(FrameworkElement element, string name, int height = 0, int dpi = 96, int width = 0)
    {
        string? directory = Environment.GetEnvironmentVariable("RIBBONKIT_LUNA_PREVIEWS");
        if (string.IsNullOrEmpty(directory)) return;
        if (PresentationSource.FromVisual(element)?.RootVisual is FrameworkElement root && root is not Window)
            element = root;
        Directory.CreateDirectory(directory);
        double scale = dpi / 96d;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling((width == 0 ? element.ActualWidth : width) * scale),
            (int)Math.Ceiling((height == 0 ? element.ActualHeight : height) * scale), dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(directory, name + ".png"));
        encoder.Save(file);
    }
}
