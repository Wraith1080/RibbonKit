using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public class Office2021ThemeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Square_ribbon_and_classic_backstage_keep_their_colors_when_the_caption_is_accented(bool dark) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var previousMotion = RibbonAnimation.GlobalLevel;
        RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
        ThemeManager.Apply(app, RibbonTheme.Office2021);
        ThemeManager.SetDarkMode(app, dark);
        Color accent = Color.FromRgb(0x21, 0x70, 0x52);
        ThemeManager.SetAccent(app, accent);

        var backstage = new Backstage();
        backstage.Items.Add(new BackstageTabItem { Header = "Info", Content = "Page" });
        var ribbon = new Ribbon { Backstage = backstage, ApplicationButtonHeader = "File" };
        var home = new RibbonTab { Header = "Home" };
        var group = new RibbonGroup { Header = "Commands" };
        group.Items.Add(new RibbonButton { Header = "Open" });
        home.Groups.Add(group);
        ribbon.Tabs.Add(home);
        ribbon.SelectedTab = home;
        var window = new RibbonWindow { Content = new Grid { Children = { ribbon } }, Width = 620, Height = 340,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            Sta.Drain();
            window.UpdateLayout();

            var caption = Part<Border>(window, "TitleBarBackgroundLayer");
            var tabHost = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var body = Part<Border>(tabHost, "ContentHost");
            var marker = Part<Rectangle>(tabHost, "PART_TabMarker");
            var file = Part<ToggleButton>(tabHost, "PART_ApplicationButton");
            Color neutralCaption = ColorOf(caption.Background);
            Color bodyColor = ColorOf(body.Background);
            Assert.Equal(bodyColor, ColorOf(ribbon.Background));
            Assert.Equal(new Thickness(0), body.Margin);
            Assert.Equal(new Thickness(0), body.BorderThickness);
            Assert.Equal(new CornerRadius(0), body.CornerRadius);
            Assert.Equal(new Thickness(0), Part<FrameworkElement>(tabHost, "PART_ContentScroll").Margin);
            Assert.Equal(tabHost.ActualWidth, body.ActualWidth, 5);
            Assert.True(marker.Width > 0);
            var palette = ThemeManager.CreatePalette(RibbonTheme.Office2021, accent, dark);
            Assert.Equal(ColorOf(palette["RibbonKit.Brushes.Tab.SelectedUnderline"]), ColorOf(marker.Fill));
            var fileChrome = Part<Border>(file, "Chrome");
            Assert.Equal(new CornerRadius(0), fileChrome.CornerRadius);
            Assert.Equal(Colors.Transparent, ColorOf(fileChrome.Background));
            Assert.NotEqual(Colors.Transparent, ColorOf(Part<Rectangle>(file, "HoverUnderline").Fill));

            ThemeManager.SetAccentedTitleBar(app, true);
            window.UpdateLayout();
            Assert.Equal(accent, ColorOf(caption.Background));
            Assert.Equal(bodyColor, ColorOf(ribbon.Background));
            Assert.Equal(bodyColor, ColorOf(body.Background));
            Assert.True(UtilityChrome.GetQatTitleBarColored(ribbon));
            Assert.False(UtilityChrome.GetQatTabRowColored(ribbon));

            ribbon.IsBackstageOpen = true;
            Sta.Drain();
            window.UpdateLayout();
            Assert.Equal(RibbonBackstageDesign.Classic, backstage.Design);
            var rail = Part<Border>(backstage, "NavColumn");
            Assert.Equal(ColorOf(palette["RibbonKit.Brushes.Backstage.Classic.NavBackground"]), ColorOf(rail.Background));
            ribbon.IsBackstageOpen = false;
            ThemeManager.SetAccentedTitleBar(app, false);
            window.UpdateLayout();
            Assert.Equal(neutralCaption, ColorOf(caption.Background));
            Assert.Equal(bodyColor, ColorOf(ribbon.Background));

            ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save" });
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            var lowerQat = Part<Border>(ribbon, "QatBelowHost");
            foreach (bool minimized in new[] { false, true })
            {
                ribbon.IsMinimized = minimized;
                Sta.Drain();
                window.UpdateLayout();
                Assert.Equal(Visibility.Visible, lowerQat.Visibility);
                Assert.Equal(bodyColor, ColorOf(lowerQat.Background));
                Assert.Equal(new Thickness(0, 1, 0, 0), lowerQat.BorderThickness);
                Assert.Equal(ColorOf(palette["RibbonKit.Brushes.Group.Separator"]), ColorOf(lowerQat.BorderBrush));
            }
        }
        finally
        {
            window.Close();
            RibbonAnimation.GlobalLevel = previousMotion;
            Sta.ResetApplication();
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Office_2024_shadow_profile_follows_the_lower_edge_when_the_ribbon_minimizes(bool dark) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        var previousMotion = RibbonAnimation.GlobalLevel;
        RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
        ThemeManager.Apply(app, RibbonTheme.Office2021);
        ThemeManager.SetDarkMode(app, dark);

        var ribbon = new Ribbon { QuickAccessPosition = RibbonQuickAccessPosition.TitleBar };
        ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save" });
        var tab = new RibbonTab { Header = "Home" };
        var group = new RibbonGroup { Header = "Commands" };
        group.Items.Add(new RibbonButton { Header = "Open" });
        tab.Groups.Add(group);
        ribbon.Tabs.Add(tab);
        ribbon.SelectedTab = tab;
        var window = new Window { Content = new Grid { Children = { ribbon } }, Width = 620, Height = 340,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            Layout();
            var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var body = Part<Border>(tabs, "ContentHost");
            var edge = Part<Grid>(ribbon, "RibbonEdgeShadowLayer");
            var shadow = Assert.IsType<DropShadowEffect>(Part<Border>(ribbon, "RibbonEdgeShadowCaster").Effect);
            var reference = Assert.IsType<DropShadowEffect>(
                ThemeManager.CreatePalette(RibbonTheme.Office2024, dark: dark)["RibbonKit.Effects.ContentShadow"]);
            Assert.Equal((reference.Direction, reference.ShadowDepth, reference.BlurRadius, reference.Opacity, reference.Color, reference.RenderingBias),
                (shadow.Direction, shadow.ShadowDepth, shadow.BlurRadius, shadow.Opacity, shadow.Color, shadow.RenderingBias));
            Assert.Null(body.Effect);
            Assert.False(edge.IsHitTestVisible);
            double expanded = CheckEdge();

            ribbon.IsMinimized = true;
            Layout();
            Assert.Equal(Visibility.Collapsed, body.Visibility);
            double minimized = CheckEdge();
            Assert.True(minimized < expanded);

            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            Layout();
            Assert.True(CheckEdge() > minimized);

            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
            ribbon.IsMinimized = false;
            Layout();
            Assert.Equal(expanded, CheckEdge(), 5);

            var message = new RibbonMessage { Title = "Protected View", Message = "Review before editing." };
            var messages = new RibbonMessageBar { Items = { message } };
            ribbon.MessageBar = messages;
            Layout();
            var top = Part<Border>(messages, "ExposedTopBorder");
            var row = Part<Border>(message, "PART_Root");
            Assert.Equal(row.BorderThickness.Bottom, top.BorderThickness.Top);
            Assert.Equal(1, top.BorderThickness.Top);
            Assert.Equal(0, row.BorderThickness.Top);
            Assert.Equal(ColorOf(row.BorderBrush), ColorOf(top.BorderBrush));

            ribbon.IsMinimized = true;
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            Layout();
            Assert.Equal(1, top.BorderThickness.Top);
            message.IsOpen = false;
            Layout();
            Assert.Equal(0, top.BorderThickness.Top);

            ThemeManager.Apply(app, RibbonTheme.Office2024);
            Layout();
            Assert.Equal(Visibility.Collapsed, edge.Visibility);
            Assert.IsType<DropShadowEffect>(body.Effect);

            double CheckEdge()
            {
                Assert.Equal(Visibility.Visible, edge.Visibility);
                var clip = Assert.IsType<RectangleGeometry>(edge.Clip).Rect;
                Assert.Equal(0, clip.X);
                Assert.Equal(ribbon.ActualWidth, clip.Width, 5);
                Assert.Equal(ribbon.ActualHeight, clip.Top, 5);
                Assert.True(clip.Height >= shadow.BlurRadius + shadow.ShadowDepth);
                return clip.Top;
            }

            void Layout()
            {
                Sta.Drain();
                window.UpdateLayout();
                Sta.Drain();
            }
        }
        finally
        {
            window.Close();
            RibbonAnimation.GlobalLevel = previousMotion;
            Sta.ResetApplication();
        }
    });

    private static T Part<T>(Control control, string name) => Assert.IsAssignableFrom<T>(control.Template.FindName(name, control));

    private static Color ColorOf(object? brush) => Assert.IsType<SolidColorBrush>(brush).Color;
}
