using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using RibbonKit;
using RibbonKit.Controls;
using RibbonKit.Interop;
using RibbonKit.Theming;
using RibbonKit.Writer.Appearance;
using RibbonKit.Writer.Tests.Document;
using Xunit;

namespace RibbonKit.Writer.Tests.Appearance;

[Collection("Writer UI")]
public sealed class WriterAppearancePageTests
{
    [Theory]
    [InlineData(RibbonTheme.Office2007)]
    [InlineData(RibbonTheme.Office2010)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue)]
    public void LegacyThemesSuspendGlassAndRetainTheModernChoice(RibbonTheme theme) => StaTestHelper.Run(() =>
    {
        var page = new WriterAppearancePage();
        page.SetPreferences(new WriterAppearancePreferences { Theme = theme, GlassSurfaces = true });
        var glass = (CheckBox)page.FindName("GlassSurfacesCheck");
        Assert.False(glass.IsEnabled); Assert.False(glass.IsChecked);
        Assert.True(page.Preferences.GlassSurfaces);
        page.SetPreferences(page.Preferences with { Theme = RibbonTheme.Office2024 });
        Assert.True(glass.IsEnabled); Assert.True(glass.IsChecked);
    });

    [Fact]
    public void LunaPickerSuspendsDarkPaintAndRestoresSavedChoices() => StaTestHelper.Run(() =>
    {
        var page = new WriterAppearancePage();
        var office = new WriterAppearancePreferences { DarkPalette = true, GlassSurfaces = true,
            Backdrop = RibbonBackdrop.Mica, Accent = "#FFFFFAD0", AccentedTitleBar = true };
        page.SetPreferences(office);
        var theme = (ComboBox)page.FindName("ThemeCombo");
        var palette = (ComboBox)page.FindName("PaletteCombo");
        var frame = (ComboBox)page.FindName("FrameCombo");
        var title = (CheckBox)page.FindName("AccentedTitleBarCheck");
        ComboBoxItem Choice(ComboBox combo, object tag) =>
            combo.Items.Cast<ComboBoxItem>().Single(item => Equals(item.Tag, tag));
        WriterAppearancePreferences? preview = null;
        page.PreferencesChanged += (_, value) => preview = value;
        theme.SelectedItem = Choice(theme, RibbonTheme.WindowsXpLunaBlue);
        Assert.Equal(office with { Theme = RibbonTheme.WindowsXpLunaBlue,
            BackstageDesign = RibbonBackstageDesign.Classic2010 }, preview);
        Assert.False(palette.IsEnabled);
        Assert.Same(Choice(palette, "False"), palette.SelectedItem);
        Assert.False(page.Preferences.EffectiveDarkPalette);
        Assert.False(Choice(frame, RibbonWindowFrameAppearance.Office2010Aero).IsEnabled);
        Assert.True(Choice(frame, RibbonWindowFrameAppearance.Luna).IsEnabled);
        frame.SelectedItem = Choice(frame, RibbonWindowFrameAppearance.Luna);
        Assert.True(title.IsEnabled);
        Assert.True(title.IsChecked);
        var saved = page.Preferences with { BackstageDesign = RibbonBackstageDesign.Classic };
        var json = WriterAppearancePreferencesSerializer.Serialize(saved);
        Assert.True(WriterAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        page.SetPreferences(restored);
        Assert.Equal(saved, page.Preferences);
        Assert.Equal(RibbonBackdrop.Mica, WriterAppearanceCompatibility.ResolveBackdrop(restored, true));
        Assert.Equal(RibbonWindowFrameAppearance.Luna, restored.FrameAppearance);
        theme.SelectedItem = Choice(theme, office.Theme);
        Assert.True(palette.IsEnabled);
        Assert.Same(Choice(palette, "True"), palette.SelectedItem);
        Assert.True(page.Preferences.EffectiveDarkPalette);
        Assert.Equal(office with { BackstageDesign = saved.BackstageDesign }, page.Preferences);
    });

    [Fact]
    public void AppearanceDefaultsRetainViewDensityAndResetQatAppearance()
    {
        StaTestHelper.Run(() =>
        {
            var page = new WriterAppearancePage();
            page.SetPreferences(new WriterAppearancePreferences { Density = RibbonDensity.Touch,
                Theme = RibbonTheme.Office2024Flat, QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.AdaptiveColor });
            ((Button)page.FindName("AppearanceDefaultsButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(new WriterAppearancePreferences { Density = RibbonDensity.Touch }, page.Preferences);
        });
    }

    [Fact]
    public void TwoColumnAppearanceUsesSharedOptionsWithoutOverlapAndStacksInNarrowWindows()
    {
        StaTestHelper.Run(() =>
        {
            var page = new WriterAppearancePage { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(16) };
            var window = new Window { Content = page, Width = 680, Height = 700,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
                ShowInTaskbar = false, ShowActivated = false };
            using var scope = new WriterAppearanceScope(window);
            try
            {
                window.Show();
                foreach (var (theme, dark) in new[] { (RibbonTheme.CrystalLight, false),
                    (RibbonTheme.CrystalLight, true), (RibbonTheme.WindowsXpLunaBlue, true) })
                {
                    var preferences = new WriterAppearancePreferences { Theme = theme, DarkPalette = dark,
                        BackstageDesign = WriterAppearanceCompatibility.DefaultBackstageDesign(theme) };
                    scope.Apply(preferences);
                    page.SetPreferences(preferences);
                    Assert.Same(window.FindResource("RibbonKit.Brushes.Text.Primary"), page.Foreground);
                    foreach (double width in new[] { 680d, 380d, 680d })
                    {
                        window.Width = width;
                        window.UpdateLayout();
                        window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                        var left = (StackPanel)page.FindName("AppearanceLeftColumn");
                        var right = (StackPanel)page.FindName("AppearanceRightColumn");
                        var leftPosition = left.TranslatePoint(new Point(), page);
                        var rightPosition = right.TranslatePoint(new Point(), page);
                        Assert.True(width == 680 ? rightPosition.X > leftPosition.X + left.ActualWidth
                            : rightPosition.Y >= leftPosition.Y + left.ActualHeight);
                        foreach (string name in new[] { "ThemeCombo", "PaletteCombo", "BackdropCombo", "FrameCombo", "BackstageCombo", "ApplicationButtonCombo", "AnimationCombo", "QatIconCombo" })
                        {
                            var combo = Assert.IsType<RibbonComboBox>(page.FindName(name));
                            Assert.True(combo.ActualWidth > 100);
                            Assert.InRange(combo.InputWidth, combo.ActualWidth - 1, combo.ActualWidth + 1);
                        }
                        foreach (var column in new[] { left, right })
                        {
                            double precedingBottom = 0;
                            foreach (var check in column.Children.OfType<RibbonCheckBox>())
                            {
                                double top = check.TranslatePoint(new Point(), column).Y;
                                Assert.True(top >= precedingBottom);
                                Assert.True(check.ActualHeight >= 28);
                                precedingBottom = top + check.ActualHeight;
                            }
                        }
                        if (width == 680)
                        {
                            var bitmap = new RenderTargetBitmap((int)page.ActualWidth, (int)page.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                            var drawing = new DrawingVisual();
                            using (var context = drawing.RenderOpen())
                            {
                                context.DrawRectangle((Brush)window.FindResource("RibbonKit.Brushes.Control.SurfaceBackground"), null, new Rect(page.RenderSize));
                                context.DrawRectangle(new VisualBrush(page), null, new Rect(page.RenderSize));
                            }
                            bitmap.Render(drawing);
                            string folder = Path.Combine(AppContext.BaseDirectory, "writer-theme-diagnostics");
                            Directory.CreateDirectory(folder);
                            var encoder = new PngBitmapEncoder();
                            encoder.Frames.Add(BitmapFrame.Create(bitmap));
                            string variant = theme == RibbonTheme.WindowsXpLunaBlue ? "luna" : dark ? "dark" : "light";
                            using var output = File.Create(Path.Combine(folder, $"WriterAppearance-two-columns-{variant}.png"));
                            encoder.Save(output);
                            Assert.True(page.DesiredSize.Height - page.Margin.Top - page.Margin.Bottom < 460,
                                $"Appearance content height {page.DesiredSize.Height - page.Margin.Top - page.Margin.Bottom}, total {page.DesiredSize.Height}");
                        }
                    }
                }
            }
            finally { window.Close(); }
        });
    }

    [Fact]
    public void PagePublishesLivePreviewAndAppearanceOnlyDefaultsWithStableAutomationNames()
    {
        StaTestHelper.Run(() =>
        {
            var page = new WriterAppearancePage();
            var custom = new WriterAppearancePreferences
            {
                Theme = RibbonTheme.Office2007,
                DarkPalette = true,
                BackstageDesign = RibbonBackstageDesign.Glass2007,
                Backdrop = RibbonBackdrop.Acrylic,
                FrameAppearance = RibbonWindowFrameAppearance.Office2007Aero,
                ApplicationButtonShape = RibbonApplicationButtonShape.Orb,
                ShowRuler = false,
            };
            page.SetPreferences(custom);

            Assert.Equal(custom, page.Preferences);
            Assert.Equal("Appearance settings", AutomationProperties.GetName(page));
            Assert.Equal("WriterAppearancePage", AutomationProperties.GetAutomationId(page));
            var content = Assert.IsType<StackPanel>(page.Content);
            var introduction = Assert.IsType<TextBlock>(content.Children[0]);
            Assert.StartsWith("Preview Writer's theme", introduction.Text, StringComparison.Ordinal);
            Assert.DoesNotContain(content.Children.OfType<TextBlock>(), text => text.Text == "Appearance");

            WriterAppearancePreferences? preview = null;
            page.PreferencesChanged += (_, preferences) => preview = preferences;
            var defaults = Assert.IsType<Button>(page.FindName("AppearanceDefaultsButton"));
            defaults.RaiseEvent(new System.Windows.RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(new WriterAppearancePreferences(), preview);
            Assert.Equal(new WriterAppearancePreferences(), page.Preferences);
            Assert.Equal("Restore appearance defaults", AutomationProperties.GetName(defaults));
            Assert.Same(page.TryFindResource("OptionsDialogActionButtonStyle"), defaults.Style);
            var accent = Assert.IsType<Button>(page.FindName("AccentButton"));
            Assert.Same(page.TryFindResource("OptionsDialogActionButtonStyle"), accent.Style);
            var apply = Assert.IsType<Button>(page.FindName("AppearanceApplyButton"));
            Assert.Same(page.TryFindResource("OptionsDialogPrimaryButtonStyle"), apply.Style);
            Assert.Equal(
                "Apply appearance settings",
                AutomationProperties.GetName(apply));
        });
    }
}
