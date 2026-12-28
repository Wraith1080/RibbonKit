using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

/// <summary>Guards the Ribbon Editor's design-only theme-token scope.</summary>
public class RibbonDesignThemePreviewTests
{
    [Fact]
    public void Authored_accent_and_caption_follow_theme_changes_without_leaking_to_other_windows() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        ThemeManager.Apply(app, RibbonTheme.Office2024);
        ThemeManager.SetAccent(app, Colors.Teal);
        var ribbon = (Ribbon)XamlReader.Parse(
            "<rk:Ribbon xmlns:rk='clr-namespace:RibbonKit.Controls;assembly=RibbonKit' AccentColor='#802E72' IsTitleBarAccented='True'/>");
        var window = new RibbonWindow { Content = ribbon, Width = 700, Height = 300, ShowInTaskbar = false,
            ShowActivated = false, Left = -10000, Top = -10000 };
        const string accent = "RibbonKit.Brushes.Accent";
        const string title = "RibbonKit.Brushes.TitleBar.Background";
        var purple = Color.FromRgb(128, 46, 114);
        try
        {
            window.Show(); Sta.Drain();
            var caption = Assert.IsType<Border>(window.Template.FindName("TitleBarBackgroundLayer", window));
            Assert.Equal(purple, Assert.IsType<SolidColorBrush>(ribbon.FindResource(accent)).Color);
            Assert.Equal(purple, Assert.IsType<SolidColorBrush>(caption.Background).Color);
            Assert.Equal(Colors.Teal, Assert.IsType<SolidColorBrush>(app.FindResource(accent)).Color);
            Assert.False(ThemeManager.IsAccentedTitleBar);
            Assert.Throws<ArgumentException>(() => ribbon.AccentColor = Colors.Transparent);
            ribbon.AccentColor = Colors.Maroon;
            Assert.Equal(Colors.Maroon, Assert.IsType<SolidColorBrush>(caption.Background).Color);
            foreach (var family in new[] { RibbonTheme.Office2007, RibbonTheme.Office2010 })
            {
                ThemeManager.Apply(app, family); Sta.Drain();
                Assert.IsType<LinearGradientBrush>(window.FindResource(title));
            }
            ThemeManager.Apply(app, RibbonTheme.Office2019); Sta.Drain();
            Assert.True((bool)ribbon.FindResource("RibbonKit.Metrics.QatTabRowColored"));
            ribbon.AccentColor = Colors.White;
            Assert.Equal(Colors.Black, Assert.IsType<SolidColorBrush>(window.FindResource("RibbonKit.Brushes.TitleBar.Foreground")).Color);
            ribbon.ClearValue(Ribbon.AccentColorProperty);
            Assert.Equal(Colors.Teal, Assert.IsType<SolidColorBrush>(window.FindResource(title)).Color);
            ribbon.IsTitleBarAccented = false;
            Assert.Same(app.FindResource(title), window.FindResource(title));
            ribbon.AccentColor = Colors.Orange;
            window.Content = null; Sta.Drain();
            Assert.Same(app.FindResource(accent), window.FindResource(accent));
        }
        finally { window.Close(); Sta.ResetApplication(); }
    });

    [Fact]
    public void Designer_accent_follows_the_preview_and_resets_without_removing_other_resources() => Sta.Run(() =>
    {
        var ribbon = new Ribbon();
        DesignerProperties.SetIsInDesignMode(ribbon, true);
        ribbon.DesignPreviewTheme = (int)RibbonTheme.Office2010;
        ribbon.AccentColor = Colors.Teal;
        ribbon.IsTitleBarAccented = true;
        Assert.IsType<LinearGradientBrush>(ribbon.FindResource("RibbonKit.Brushes.TitleBar.Background"));
        ribbon.DesignPreviewTheme = (int)RibbonTheme.Office2024;
        Assert.Equal(Colors.Teal, Assert.IsType<SolidColorBrush>(ribbon.FindResource("RibbonKit.Brushes.TitleBar.Background")).Color);
        ribbon.AccentColor = null;
        ribbon.IsTitleBarAccented = false;
        Assert.Single(ribbon.Resources.MergedDictionaries);
        var source = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "RibbonKit.Design", "RibbonEditorWindow.cs"));
        Assert.Contains("new PropSpec(\"AccentColor\", \"Accent color\", EditorKind.Color)", source);
        Assert.Contains("new PropSpec(\"IsTitleBarAccented\", \"Color title bar\", EditorKind.Bool)", source);
    });

    [Fact]
    public void Luna_preview_keeps_the_authored_accent_and_resets_to_the_project_palette() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, RibbonTheme.Office2024);
            ThemeManager.SetDarkMode(app, true);
            var ribbon = new Ribbon();
            DesignerProperties.SetIsInDesignMode(ribbon, true);
            ribbon.AccentColor = Colors.LightYellow;
            ribbon.IsTitleBarAccented = true;
            ribbon.DesignPreviewTheme = (int)RibbonTheme.WindowsXpLunaBlue;
            const string brushes = "RibbonKit.Brushes.";
            Assert.Same(ribbon.FindResource(brushes + "TitleBar.ColoredBackground"),
                ribbon.FindResource(brushes + "TitleBar.Background"));
            Assert.Same(Brushes.White, ribbon.FindResource(brushes + "TitleBar.Foreground"));
            Assert.Same(Brushes.Black, ribbon.FindResource(brushes + "Item.HighlightForeground"));
            Assert.NotEqual(Colors.LightYellow, ((SolidColorBrush)ribbon.FindResource(brushes + "Input.FocusBorder")).Color);
            ribbon.AccentColor = Colors.Purple;
            Assert.Same(Brushes.White, ribbon.FindResource(brushes + "Item.HighlightForeground"));
            ribbon.IsTitleBarAccented = false;
            Assert.IsType<SolidColorBrush>(ribbon.FindResource(brushes + "TitleBar.Background"));
            Assert.False((bool)app.FindResource("RibbonKit.Behaviors.LunaChrome"));
            ribbon.IsTitleBarAccented = true;
            ribbon.DesignPreviewTheme = -1;
            Assert.Equal(Colors.Purple, ((SolidColorBrush)ribbon.FindResource(brushes + "TitleBar.Background")).Color);
            Assert.Equal(DesignerSerializationVisibility.Hidden,
                TypeDescriptor.GetProperties(ribbon)[nameof(Ribbon.DesignPreviewTheme)]!.SerializationVisibility);
            ribbon.AccentColor = null;
            ribbon.IsTitleBarAccented = false;
            Assert.Empty(ribbon.Resources.MergedDictionaries);
            Assert.Same(app.FindResource(brushes + "Text.Primary"), ribbon.FindResource(brushes + "Text.Primary"));
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void Theme_preview_is_inert_at_runtime() => Sta.Run(() =>
    {
        var ribbon = new Ribbon
        {
            DesignPreviewTheme = (int)RibbonTheme.Office2007,
        };

        Assert.Empty(ribbon.Resources.MergedDictionaries);
    });

    [Fact]
    public void Theme_preview_scopes_and_replaces_token_dictionaries_only_in_design_mode() =>
        Sta.Run(() =>
        {
            var ribbon = new Ribbon();
            DesignerProperties.SetIsInDesignMode(ribbon, true);

            ribbon.DesignPreviewTheme = (int)RibbonTheme.Office2007;
            var office2007 = Assert.Single(ribbon.Resources.MergedDictionaries);
            Assert.EndsWith(
                "/RibbonKit;component/Themes/Tokens.Office2007.xaml",
                office2007.Source.OriginalString,
                StringComparison.Ordinal);
            Assert.Equal(
                new System.Windows.Thickness(2d, 2d, 2d, 0d),
                ribbon.TryFindResource("RibbonKit.Metrics.ApplicationButtonMargin"));
            Assert.Equal(RibbonApplicationButtonShape.Orb,
                ribbon.TryFindResource("RibbonKit.ApplicationButtonShape.Default"));

            ribbon.DesignPreviewTheme = (int)RibbonTheme.Office2019;
            var office2019 = Assert.Single(ribbon.Resources.MergedDictionaries);
            Assert.NotSame(office2007, office2019);
            Assert.EndsWith(
                "/RibbonKit;component/Themes/Tokens.Office2019.xaml",
                office2019.Source.OriginalString,
                StringComparison.Ordinal);
            Assert.Equal(
                new System.Windows.Thickness(8d, 4d, 2d, 0d),
                ribbon.TryFindResource("RibbonKit.Metrics.ApplicationButtonMargin"));
            Assert.Equal(RibbonApplicationButtonShape.Tab,
                ribbon.TryFindResource("RibbonKit.ApplicationButtonShape.Default"));

            ribbon.DesignPreviewTheme = (int)RibbonTheme.CrystalLight;
            var crystal = Assert.Single(ribbon.Resources.MergedDictionaries);
            Assert.EndsWith(
                "/RibbonKit;component/Themes/Tokens.Crystal.Light.xaml",
                crystal.Source.OriginalString,
                StringComparison.Ordinal);
            Assert.IsType<System.Windows.Media.DrawingBrush>(
                ribbon.TryFindResource("RibbonKit.Brushes.Tab.SelectedUnderline"));
            Assert.Equal(RibbonApplicationButtonShape.Tab,
                ribbon.TryFindResource("RibbonKit.ApplicationButtonShape.Default"));

            ribbon.DesignPreviewTheme = -1;
            Assert.Empty(ribbon.Resources.MergedDictionaries);
        });

    [Fact]
    public void Editor_uses_runtime_option_names_and_separate_automation_metadata() => Sta.Run(() =>
    {
        var directory = Path.Combine(RepositoryRoot(), "src", "RibbonKit.Design");
        var editor = File.ReadAllText(Path.Combine(directory, "RibbonEditorWindow.cs"));
        foreach (var property in new[] { Ribbon.QuickAccessIconAppearanceProperty, Ribbon.TabContentAnimationProperty })
        {
            var row = Assert.Single(editor.Split("new PropSpec("), part => part.StartsWith($"\"{property.Name}\"", StringComparison.Ordinal));
            var choices = row.Split("new[] { ")[1].Split(" }")[0];
            Assert.Equal(string.Join(", ", Array.ConvertAll(Enum.GetNames(property.PropertyType), name => $"\"{name}\"")), choices);
        }

        var button = new RibbonButton { Name = "saveButton", Header = "Save" };
        System.Windows.Automation.AutomationProperties.SetName(button, "Save document");
        System.Windows.Automation.AutomationProperties.SetHelpText(button, "Writes changes to disk");
        var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(button)!;
        Assert.Equal("Save document", peer.GetName());
        Assert.Equal("Writes changes to disk", peer.GetHelpText());
        Assert.Equal("saveButton", button.Name);
        Assert.Contains("new PropSpec(\"Name\", \"Accessible name\", EditorKind.AttachedText", editor);
        Assert.Contains("new PropSpec(\"HelpText\", \"Accessible description\", EditorKind.AttachedText", editor);
    });

    [Fact]
    public void Editor_preview_tab_wires_the_theme_selector_to_the_value_provider()
    {
        string repository = RepositoryRoot();
        string editor = File.ReadAllText(Path.Combine(
            repository,
            "src",
            "RibbonKit.Design",
            "RibbonEditorWindow.cs"));
        string provider = File.ReadAllText(Path.Combine(
            repository,
            "src",
            "RibbonKit.Design",
            "TabPreview.cs"));

        Assert.Contains("BuildPreviewRow(\"Theme\", _themeCombo)", editor, StringComparison.Ordinal);
        foreach (var theme in Enum.GetValues<RibbonTheme>())
        {
            Assert.Contains($"{theme} = {(int)theme},", provider, StringComparison.Ordinal);
            Assert.Contains($", ThemePreview.{theme})", editor, StringComparison.Ordinal);
        }
        Assert.Contains("AddThemePreview(\"Windows XP Luna Blue\", ThemePreview.WindowsXpLunaBlue)", editor, StringComparison.Ordinal);
        Assert.Contains("AddThemePreview(\"Crystal Light\", ThemePreview.CrystalLight)",
            editor, StringComparison.Ordinal);
        Assert.Contains("TabPreviewCoordinator.SetTheme(_ribbon, theme)", editor, StringComparison.Ordinal);
        Assert.Contains(
            "Properties.Add(new TypeIdentifier(RibbonType), \"DesignPreviewTheme\")",
            provider,
            StringComparison.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RibbonKit.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
