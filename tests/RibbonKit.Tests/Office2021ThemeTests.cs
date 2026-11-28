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
            var shadow = Assert.IsType<DropShadowEffect>(body.Effect);
            Assert.Equal(270, shadow.Direction);
            Assert.True(shadow.ShadowDepth >= shadow.BlurRadius && shadow.Opacity > 0);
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
