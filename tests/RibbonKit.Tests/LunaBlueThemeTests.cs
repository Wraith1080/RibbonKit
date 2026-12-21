using System.Windows;
using System.Windows.Media;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public class LunaBlueThemeTests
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
            Assert.Equal(Color.FromRgb(0x23, 0x75, 0x1B),
                Assert.IsType<SolidColorBrush>(ribbon.FindResource(BrushesKey + "ApplicationButton.Background")).Color);
            Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "ApplicationButton.Background"));
            Assert.Equal(RibbonTheme.Office2010, ThemeManager.CurrentTheme);
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void Luna_preserves_matte_states_and_restores_the_dark_preference() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, RibbonTheme.Office2024);
            ThemeManager.SetDarkMode(app, true);
            ThemeManager.SetAccent(app, Colors.Purple);
            var previous = Solid("Text.Primary");
            ThemeManager.Apply(app, Luna);
            Assert.False(ThemeManager.SupportsDarkMode(Luna));
            Assert.True(ThemeManager.IsDarkMode);
            Assert.Equal(Color.FromRgb(0x15, 0x15, 0x15), Solid("Text.Primary"));
            Assert.Equal(Colors.Purple, Solid("Input.FocusBorder"));
            Assert.Equal(Color.FromRgb(0xFF, 0xDE, 0x86), Solid("Control.CheckedBackground"));
            Assert.Equal(Color.FromRgb(0x17, 0x58, 0x10), Solid("ApplicationButton.MenuOpenBackground"));
            var scoped = ThemeManager.CreatePalette(Luna, Colors.Purple, dark: true);
            foreach (string name in new[] { "Control.HoverBackground", "Control.PressedBackground",
                "Control.CheckedBackground", "Control.CheckedHoverBackground", "ApplicationButton.Background",
                "ApplicationButton.HoverBackground", "ApplicationButton.PressedBackground", "Backstage.Classic.NavBackground" })
            {
                var color = Solid(name);
                Assert.Equal(byte.MaxValue, color.A);
                Assert.Equal(color, Assert.IsType<SolidColorBrush>(scoped[BrushesKey + name]).Color);
            }
            var body = Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "Ribbon.BodyBackground"));
            var selected = Assert.IsType<LinearGradientBrush>(app.FindResource(BrushesKey + "Tab.SelectedBackground"));
            Assert.Equal(Solid("Tab.ConnectNotch"), body.GradientStops.First().Color);
            Assert.Equal(Solid("Tab.ConnectNotch"), selected.GradientStops.Last().Color);
            ThemeManager.Apply(app, RibbonTheme.Office2024);
            Assert.Equal(previous, Solid("Text.Primary"));
        }
        finally { Sta.ResetApplication(); }

        Color Solid(string name) => Assert.IsType<SolidColorBrush>(app.FindResource(BrushesKey + name)).Color;
    });
}
