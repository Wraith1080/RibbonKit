using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Layout;
using RibbonKit.Showcase;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public partial class LunaBlueThemeTests
{
    [Fact]
    public void Luna_window_stays_scoped_through_live_application_theme_changes() => WithLuna(app =>
    {
        const string bodyKey = BrushesKey + "Ribbon.BodyBackground";
        const string focusKey = BrushesKey + "Input.FocusBorder";
        ThemeManager.SetDarkMode(app, true);
        ThemeManager.SetAccent(app, Colors.Teal);
        var global = new Ribbon { Tabs = { new RibbonTab { Header = "Home" } } };
        var local = new Ribbon { Tabs = { new RibbonTab { Header = "Home" } } };
        var main = Host(global);
        var scoped = Host(local);
        var palette = ThemeManager.CreatePalette(Luna, Colors.Gold, dark: true);
        scoped.Resources.MergedDictionaries.Add(palette);
        scoped.Resources[focusKey] = Brushes.Purple;
        main.Show();
        scoped.Show();
        foreach (var theme in Enum.GetValues<RibbonTheme>().Where(theme => theme != Luna))
        {
            SwitchTo(theme);
            SwitchTo(Luna);
        }

        void SwitchTo(RibbonTheme theme)
        {
            ThemeManager.Apply(app, theme);
            Layout(main);
            Layout(scoped);
            Assert.True(ThemeManager.IsDarkMode);
            Assert.Equal(ThemeManager.SupportsDarkMode(theme) ? 2 : 1, app.Resources.MergedDictionaries.Count);
            Assert.Equal(theme == Luna, global.FindResource("RibbonKit.Behaviors.LunaChrome"));
            Assert.Same(app.FindResource(bodyKey), Body(global).Background);
            Assert.True((bool)local.FindResource("RibbonKit.Behaviors.LunaChrome"));
            Assert.Same(palette[bodyKey], Body(local).Background);
            Assert.Same(Brushes.Purple, local.FindResource(focusKey));
            Assert.Equal(Colors.Gold, ColorOf((Brush)local.FindResource(BrushesKey + "Accent")));
        }

        static Border Body(Ribbon ribbon) =>
            Part<Border>(Part<RibbonTabControl>(ribbon, "TabControlHost"), "ContentHost");
    });

    [Theory]
    [InlineData(RibbonDensity.Compact, FlowDirection.LeftToRight)]
    [InlineData(RibbonDensity.Compact, FlowDirection.RightToLeft)]
    [InlineData(RibbonDensity.Touch, FlowDirection.LeftToRight)]
    [InlineData(RibbonDensity.Touch, FlowDirection.RightToLeft)]
    public void Luna_showcase_recovers_after_narrowing_scrolling_and_simplified_overflow(
        RibbonDensity density, FlowDirection direction) => Sta.Run(() =>
    {
        const double wide = 1540;
        var app = Sta.UseApplication(showcaseResources: true);
        var motion = RibbonAnimation.GlobalLevel;
        try
        {
            ThemeManager.Apply(app, Luna);
            var window = CreateLunaShowcase(wide, new ShowcaseAppearancePreferences
            {
                Theme = Luna, MotionLevel = RibbonAnimationLevel.None, TouchMode = density == RibbonDensity.Touch,
                FrameAppearance = RibbonWindowFrameAppearance.Luna, BackstageDesign = RibbonBackstageDesign.Classic2010,
            });
            window.MinWidth = wide;
            window.FlowDirection = direction;
            var ribbon = window.MainRibbon;
            ribbon.SelectedTab = window.HomeTab;
            window.Show();
            Layout(window);
            var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var scroll = Part<RibbonScrollContentHost>(tabs, "PART_ContentScroll");
            var strip = Part<RibbonScrollContentHost>(tabs, "PART_TabScroll");
            var notch = Part<Border>(tabs, "PART_ConnectNotch");
            var style = window.StylesGallery.SelectedItem;
            Assert.NotNull(style);
            AssertExpanded();

            window.MinWidth = window.Width = 360;
            Layout(window);
            Preview(window, $"Luna-Narrow-{density}-{direction}", 315);
            Assert.True(strip.CanScrollRight);
            AssertTabClip();
            strip.Offset = 8;
            Layout(window);
            Assert.True(strip.CanScrollLeft);
            Assert.True(notch.Width > 0 && notch.Width < window.HomeTab.ActualWidth);
            AssertTabClip();
            strip.Offset = strip.ExtentWidth;
            Layout(window);
            Assert.False(strip.CanScrollRight);
            Assert.Equal(0, notch.Width);
            AssertTabClip();
            strip.Offset = 0;
            Layout(window);
            Assert.Contains(window.HomeTab.Groups, group => group.SizeState == RibbonGroupSizeState.Collapsed);
            Assert.True(scroll.CanScrollRight);
            scroll.ScrollRightCommand.Execute(null);
            Layout(window);
            Assert.True(scroll.Offset > 0);

            ribbon.LayoutMode = RibbonLayoutMode.Simplified;
            Layout(window);
            var toolbar = ((RibbonGroupsHost)window.HomeTab.Content).SimplifiedToolBar!;
            var paste = Assert.Single(toolbar.Items.OfType<RibbonSplitButton>(),
                item => Ribbon.GetQuickAccessSource(item) == window.DemoSplitTarget);
            Assert.False(toolbar.IsOverflowed(paste));
            Assert.Contains(toolbar.Items.OfType<UIElement>(), toolbar.IsOverflowed);
            Preview(window, $"Luna-Simplified-{density}-{direction}", 210);
            toolbar.OpenOverflow();
            Layout(window);
            var popup = Part<Popup>(toolbar, "PART_OverflowPopup");
            Assert.True(popup.IsOpen);
            Assert.Contains(toolbar.OverflowEntries, entry => entry.IsVisible && entry.ActualWidth > 0);
            toolbar.CloseOverflow();
            window.MinWidth = window.Width = wide;
            Layout(window);
            Assert.False(popup.IsOpen);
            Assert.True(paste.IsVisible && paste.ActualWidth > 0);
            ribbon.LayoutMode = RibbonLayoutMode.Classic;
            Layout(window);
            AssertExpanded();

            void AssertTabClip()
            {
                // The tab labels and their hit areas must stop before each overlaid arrow,
                // including the transparent gap between the arrow and the edge of the strip.
                var bounds = strip.Clip?.Bounds ?? new Rect(strip.RenderSize);
                var arrows = ((Grid)VisualTreeHelper.GetParent(strip)).Children.OfType<RepeatButton>()
                    .Where(arrow => arrow.IsVisible).ToArray();
                Assert.Equal((strip.CanScrollLeft ? 1 : 0) + (strip.CanScrollRight ? 1 : 0), arrows.Length);
                foreach (var arrow in arrows)
                {
                    var face = Part<Border>(arrow, "Chrome");
                    var x = face.TranslatePoint(new Point(), strip).X;
                    if (arrow.HorizontalAlignment == HorizontalAlignment.Left)
                        Assert.True(bounds.Left >= x + face.ActualWidth - 1);
                    else
                        Assert.True(bounds.Right <= x + 1);
                }
                if (notch.Width > 0)
                {
                    var start = notch.TranslatePoint(new Point(), strip).X;
                    Assert.InRange(start, bounds.Left - 1, bounds.Right);
                    Assert.True(start + notch.ActualWidth <= bounds.Right + 1);
                }
            }

            void AssertExpanded()
            {
                Assert.Equal(density, ribbon.Density);
                Assert.Equal(direction, ribbon.FlowDirection);
                Assert.Same(window.HomeTab, ribbon.SelectedTab);
                Assert.Same(style, window.StylesGallery.SelectedItem);
                Assert.True(window.StylesGallery.IsVisible && window.StylesGallery.ActualWidth > 0);
                Assert.True(window.DemoSplitTarget.IsVisible && window.DemoSplitTarget.ActualWidth > 0);
                Assert.DoesNotContain(window.HomeTab.Groups, group => group.SizeState == RibbonGroupSizeState.Collapsed);
                Assert.Equal(0, scroll.Offset);
                Assert.False(scroll.CanScrollRight);
                Assert.Equal(new Rect(strip.RenderSize), strip.Clip?.Bounds ?? new Rect(strip.RenderSize));
                Assert.True(notch.IsVisible);
                Assert.InRange(Math.Abs(notch.Width - window.HomeTab.ActualWidth), 0, 1);
            }
        }
        finally
        {
            RibbonAnimation.GlobalLevel = motion;
            Sta.ResetApplication();
        }
    });
}
