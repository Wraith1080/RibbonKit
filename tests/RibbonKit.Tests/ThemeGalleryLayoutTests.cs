using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Showcase;
using RibbonKit.Theming;
using Xunit;
using Xunit.Abstractions;

namespace RibbonKit.Tests;

public sealed class ThemeGalleryLayoutTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(RibbonTheme.Office2024, 1, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, 1, FlowDirection.RightToLeft)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, 1.25, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, 1.5, FlowDirection.RightToLeft)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, 2, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.Office2010, 1.25, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.Office2010, 1.5, FlowDirection.RightToLeft)]
    [InlineData(RibbonTheme.Office2010, 1.75, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.CrystalLight, 2, FlowDirection.RightToLeft)]
    public void Side_buttons_share_height_and_match_the_trailing_inset(
        RibbonTheme theme, double scale, FlowDirection flow) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), theme);
        var gallery = new InRibbonGallery { Width = 180, Items = { "Normal", "Heading", "Title" }, SelectedIndex = 0 };
        var window = new Window { Content = gallery, FlowDirection = flow, Width = 210, Height = 120,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false, UseLayoutRounding = true };
        try
        {
            window.Show();
            VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
            foreach (var density in new[] { RibbonDensity.Compact, RibbonDensity.Touch, RibbonDensity.Compact })
            {
                Ribbon.SetDensity(gallery, density);
                Sta.Drain();
                window.UpdateLayout();
                var host = Assert.IsType<Grid>(gallery.Template.FindName("SideButtonHost", gallery));
                Assert.Equal(gallery.ActualHeight, host.ActualHeight, 3);
                var buttons = host.Children.OfType<ButtonBase>().Where(b => b.IsVisible).ToArray();
                Assert.Equal(density == RibbonDensity.Touch ? 1 : 3, buttons.Length);
                if (density == RibbonDensity.Touch)
                {
                    Assert.True(buttons[0].ActualWidth >= 44);
                    Assert.True(buttons[0].ActualHeight >= 44);
                }

                // Check the face and stroke in device pixels. Equal DIP margins alone
                // allow opposite edges to snap in different directions at 125%.
                var faces = buttons.Select(button =>
                {
                    var border = Assert.IsType<Border>(button.Template.FindName("Chrome", button));
                    var face = border.TransformToAncestor(host).TransformBounds(new Rect(border.RenderSize));
                    face.Scale(scale, scale);
                    var glyph = border.Child;
                    var ink = glyph.TransformToAncestor(host).TransformBounds(VisualTreeHelper.GetDescendantBounds(glyph));
                    ink.Scale(scale, scale);
                    Assert.InRange(Math.Abs(ink.X + ink.Width / 2 - face.X - face.Width / 2), 0, 0.25);
                    Assert.InRange(Math.Abs(ink.Y + ink.Height / 2 - face.Y - face.Height / 2), 0, 0.25);
                    return face;
                }).ToArray();
                double edge = Math.Round(2 * scale, MidpointRounding.AwayFromZero);
                Assert.Equal(edge, faces[0].Top, 3);
                Assert.Equal(edge, host.ActualHeight * scale - faces[^1].Bottom, 3);
                Assert.All(faces, face =>
                {
                    Assert.Equal(edge, host.ActualWidth * scale - face.Right, 3);
                    Assert.Equal(Math.Round(face.Top), face.Top, 3);
                    Assert.Equal(Math.Round(face.Bottom), face.Bottom, 3);
                    Assert.Equal(faces[0].Height, face.Height, 3);
                });
                foreach (var button in buttons)
                {
                    Assert.Equal(host.ActualHeight / buttons.Length, button.ActualHeight, 3);
                    foreach (var y in new[] { 0.25, button.ActualHeight - 0.25 })
                    {
                        var point = button.TranslatePoint(new Point(button.ActualWidth / 2, y), gallery);
                        var hit = Assert.IsAssignableFrom<Visual>(gallery.InputHitTest(point));
                        Assert.True(hit == button || button.IsAncestorOf(hit));
                    }
                }
            }
        }
        finally { window.Close(); Sta.ResetApplication(); }
    });

    [Theory]
    [InlineData(1.25)]
    [InlineData(2)]
    public void Theme_tiles_fit_the_strip_at_both_dpi_scales(double scale) => Sta.Run(() =>
    {
        var application = Sta.UseApplication(showcaseResources: true);
        ThemeManager.Apply(application, RibbonTheme.Office2024);
        var oldMotion = RibbonAnimation.GlobalLevel;
        RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
        var main = new MainWindow();
        typeof(MainWindow).GetField("_restoringAppearance", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(main, true);
        var theme = main.ThemeGallery;
        var styles = main.StylesGallery;
        main.MainRibbon.Tabs.SelectMany(tab => tab.Groups).Single(group => group.Items.Contains(theme)).Items.Remove(theme);
        main.HomeTab.Groups.Single(group => group.Items.Contains(styles)).Items.Remove(styles);
        var surface = new Grid { Width = 460, Height = 90, Background = Brushes.White };
        surface.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        surface.ColumnDefinitions.Add(new ColumnDefinition());
        theme.HorizontalAlignment = styles.HorizontalAlignment = HorizontalAlignment.Left;
        Grid.SetColumn(styles, 1);
        surface.Children.Add(theme);
        surface.Children.Add(styles);
        var window = new Window { Content = surface, Width = 500, Height = 140,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
            Layout();
            Assert.Equal(scale, VisualTreeHelper.GetDpi(theme).DpiScaleY, 5);
            theme.IsDropDownOpen = true;
            Layout();
            var popup = Assert.IsType<Border>(theme.Template.FindName("PART_PopupHost", theme));
            Assert.Equal(440, popup.ActualWidth, 2);
            var groups = theme.Items.Groups!.Cast<System.Windows.Data.CollectionViewGroup>().ToArray();
            Assert.Equal(new[] { "Modern", "Office Modern", "Office Legacy", "Windows" }, groups.Select(group => group.Name));
            Assert.Equal(new[] { 1, 5, 2, 1 }, groups.Select(group => group.ItemCount));
            var luna = Assert.IsType<RibbonGalleryItem>(Assert.Single(groups[^1].Items));
            Assert.Equal(nameof(RibbonTheme.WindowsXpLunaBlue), luna.Tag);
            Assert.Equal("Windows XP Luna Blue", luna.ToolTip);
            var tileContent = Assert.IsType<StackPanel>(luna.Content);
            Assert.Equal("Luna Blue", Assert.IsType<TextBlock>(tileContent.Children[1]).Text);
            var thumbnail = Assert.IsType<DrawingImage>(Assert.IsType<Image>(tileContent.Children[0]).Source);
            Assert.NotSame(main.FindResource("Icon.Palette"), thumbnail);
            foreach (var group in groups)
            {
                var bounds = group.Items.Cast<RibbonGalleryItem>().Select(tile =>
                    tile.TransformToVisual(popup).TransformBounds(new Rect(tile.RenderSize))).ToArray();
                // The Office Modern choices wrap within the existing popup width.
                foreach (var row in bounds.GroupBy(rect => Math.Round(rect.Top, 2)))
                {
                    var ordered = row.OrderBy(rect => rect.Left).ToArray();
                    for (int i = 1; i < ordered.Length; i++)
                        Assert.True(ordered[i].Left >= ordered[i - 1].Right - 0.01);
                }
                Assert.All(bounds, rect => Assert.True(rect.Left >= 0 && rect.Right <= popup.ActualWidth + 0.01));
            }
            SavePreview(popup, scale, "grouped-theme-popup");
            theme.IsDropDownOpen = false;
            Layout();
            foreach (RibbonGalleryItem tile in theme.Items)
            {
                // Picking in the expanded gallery reveals the selected row when it closes.
                theme.IsDropDownOpen = true;
                Layout();
                theme.SelectedItem = tile;
                Layout();
                Assert.Same(tile, theme.SelectedItem);
                Assert.True(Assert.IsType<ScrollViewer>(theme.Template.FindName("PART_PopupScrollViewer", theme)).ViewportHeight >= tile.ActualHeight);
                theme.IsDropDownOpen = false;
                Layout();
                Assert.Same(tile, theme.SelectedItem);
                Assert.Equal(scale, VisualTreeHelper.GetDpi(tile).DpiScaleY, 5);
                if (Equals(tile.Tag, "Office2024")) SavePreview(surface, scale);
                if (tile == luna) SavePreview(surface, scale, "luna-theme-tile");
                var viewer = Assert.IsType<ScrollViewer>(theme.Template.FindName("PART_ScrollViewer", theme));
                var styleViewer = Assert.IsType<ScrollViewer>(styles.Template.FindName("PART_ScrollViewer", styles));
                var styleTile = Assert.IsType<RibbonGalleryItem>(styles.Items[0]);
                output.WriteLine($"scale={scale}, theme={tile.Tag}, theme tile={tile.ActualHeight}, viewport={viewer.ViewportHeight}, style tile={styleTile.ActualHeight}, viewport={styleViewer.ViewportHeight}");
                Assert.True(tile.ActualHeight <= viewer.ViewportHeight + 0.01,
                    $"{tile.Tag}: tile height {tile.ActualHeight} exceeds viewport {viewer.ViewportHeight} at {scale * 100}%.");
                var chrome = Assert.IsType<Border>(tile.Template.FindName("Chrome", tile));
                var bounds = chrome.TransformToVisual(viewer).TransformBounds(new Rect(chrome.RenderSize));
                Assert.True(bounds.Top >= -0.01 && bounds.Bottom <= viewer.ActualHeight + 0.01,
                    $"{tile.Tag}: selected border {bounds} does not fit viewport {viewer.RenderSize}.");
                Assert.True(styleTile.ActualHeight <= styleViewer.ViewportHeight + 0.01);
                var content = Assert.IsType<StackPanel>(tile.Content);
                var icon = Assert.IsType<Image>(content.Children[0]);
                var text = Assert.IsType<TextBlock>(content.Children[1]);
                var iconBounds = icon.TransformToVisual(content).TransformBounds(new Rect(icon.RenderSize));
                var textBounds = text.TransformToVisual(content).TransformBounds(new Rect(text.RenderSize));
                Assert.True(iconBounds.Right <= textBounds.Left);
                Assert.True(textBounds.Right <= content.ActualWidth + 0.01);
            }
        }
        finally
        {
            window.Close();
            main.Close();
            RibbonAnimation.GlobalLevel = oldMotion;
            Sta.ResetApplication();
        }
        void Layout() { Sta.Drain(); window.UpdateLayout(); Sta.Drain(); }
    });

    private void SavePreview(FrameworkElement surface, double scale, string name = "theme-and-styles")
    {
        var image = new RenderTargetBitmap((int)Math.Ceiling(surface.ActualWidth * scale),
            (int)Math.Ceiling(surface.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        image.Render(surface);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "RibbonKit.sln"))) root = root.Parent;
        var directory = Path.Combine(root!.FullName, "tests", "RibbonKit.Tests", "TestResults", "theme-gallery-diagnostics");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{name}-{scale * 100}-{DateTime.UtcNow:HHmmssfff}.png");
        using var stream = File.Create(path);
        encoder.Save(stream);
        output.WriteLine(path);
    }
}
