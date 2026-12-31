using System.Drawing.Imaging;
using RibbonKit.WinForms.Design;
using RibbonKit.WinForms.Design.Client;
using RibbonKit.WinForms.Design.Protocol;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class LunaBlueThemeTests
{
    [Fact]
    public void Two_windows_keep_independent_palettes_caption_activation_and_application_reset() => FoundationTests.Sta(() =>
    {
        using var first = new Window("Luna Blue");
        using var other = new Window("Office");
        var application = RibbonThemes.Office2024Light with { Background = Color.Honeydew };
        var ribbon = first.Bar;
        ribbon.Theme = application;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        ribbon.DarkMode = true;
        other.Bar.DarkMode = true;
        other.Bar.AccentColor = Color.DarkRed;
        first.Show();
        other.Show();
        Application.DoEvents();
        var office = other.Bar.Theme;
        var dark = ribbon.Theme;
        Assert.True(dark.IsDarkPalette);
        ribbon.BuiltInTheme = RibbonBuiltInTheme.WindowsXpLunaBlue;
        Assert.Same(RibbonThemes.WindowsXpLunaBlue, ribbon.Theme);
        Assert.Equal(Color.FromArgb(237, 236, 227), first.PaintAndSample("neutral", true));
        var strip = ribbon.Theme.BackgroundFill;
        ribbon.IsTitleBarAccented = true;
        ribbon.AccentColor = Color.LemonChiffon;
        var active = first.PaintAndSample("active", true);
        Assert.True(active.B > 210 && active.R < 20);
        Assert.Equal(Color.White, first.CaptionTheme(ribbon.Theme, false).Foreground);
        var inactive = first.PaintAndSample("inactive", false);
        Assert.True(inactive.B > 190 && inactive.R > 100);
        Assert.Equal(Color.White, first.CaptionTheme(ribbon.Theme, false).SecondaryText);
        Assert.Equal(inactive, first.CaptionColor(ribbon.Theme, true));
        Assert.Equal(1f, first.TitleBarTintOpacity);
        first.TitleBarTintOpacity = .5f;
        Assert.Equal(128, first.CaptionColor(ribbon.Theme, true).A);
        Assert.Equal(inactive, first.CaptionColor(ribbon.Theme, false));
        Assert.Equal(strip, ribbon.Theme.BackgroundFill);
        first.TitleBarColor = Color.Beige;
        Assert.Equal(Color.Beige.ToArgb(), first.PaintAndSample("explicit", false).ToArgb());
        Assert.Equal(Color.Black, first.CaptionTheme(ribbon.Theme, false).Foreground);
        Assert.Null(first.CaptionFill(ribbon.Theme, true));
        first.TitleBarColor = Color.Empty;
        Assert.Equal(active, first.PaintAndSample("restored", true));
        Assert.Equal(.5f, first.TitleBarTintOpacity);
        Assert.Same(office, other.Bar.Theme);
        Assert.True(other.Bar.Theme.IsDarkPalette);
        Assert.True(other.TitleBarColor.IsEmpty);
        ribbon.AccentColor = Color.Empty;
        ribbon.IsTitleBarAccented = false;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Same(dark, ribbon.Theme);
        ribbon.BuiltInTheme = null;
        Assert.Same(application, ribbon.Theme);
        Assert.True(ribbon.DarkMode);
        Assert.Same(office, other.Bar.Theme);
    });

    [Fact]
    public void Designer_choice_retains_dark_preference_through_cancel_commit_reopen_and_reset() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host();
        using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        ribbon.DarkMode = true;
        var original = ribbon.Theme;
        RibbonDesignSnapshot Read() => RibbonDesignSnapshot.Deserialize(RibbonDesignCommitter.Read(ribbon, host).Serialize());
        foreach (bool accept in new[] { false, true })
        {
            var draft = Read();
            using var editor = new RibbonEditorDialog(draft, value => { RibbonDesignCommitter.Apply(ribbon, host, value); return null; });
            _ = editor.Controls.Find("StructureTree", true).Single().Handle;
            var choice = (ComboBox)editor.Controls.Find("BuiltInTheme", true).Single();
            var dark = (CheckBox)editor.Controls.Find("DarkMode", true).Single();
            choice.SelectedItem = nameof(RibbonBuiltInTheme.WindowsXpLunaBlue);
            Assert.Equal("WindowsXpLunaBlue", draft.BuiltInTheme);
            Assert.True(dark.Checked);
            Assert.Contains("saved", dark.Text);
            Assert.Same(original, ribbon.Theme);
            if (accept) editor.AcceptDraft();
            else editor.DialogResult = DialogResult.Cancel;
        }
        Assert.Equal(1, host.Committed);
        Assert.Same(RibbonThemes.WindowsXpLunaBlue, ribbon.Theme);
        var reopened = Read();
        Assert.Equal("WindowsXpLunaBlue", reopened.BuiltInTheme);
        Assert.True(reopened.DarkMode);
        reopened.BuiltInTheme = "";
        Assert.True(RibbonDesignCommitter.Apply(ribbon, host, reopened));
        Assert.Same(original, ribbon.Theme);
        Assert.True(ribbon.DarkMode);
    });

    private sealed class Window : RibbonForm
    {
        internal RibbonControl Bar { get; } = new() { AnimationLevel = RibbonAnimationLevel.None };

        internal Window(string title)
        {
            Text = title;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = new(-16000, -16000, 800, 420);
            Bar.Tabs.Add(new RibbonTab { Text = "Home" });
            Controls.Add(Bar);
            Ribbon = Bar;
        }

        internal Color PaintAndSample(string name, bool active)
        {
            var activation = Message.Create(Handle, 0x86, active ? 1 : 0, 0);
            WndProc(ref activation);
            using var image = new Bitmap(ClientSize.Width, CaptionHeight);
            using (var graphics = Graphics.FromImage(image)) PaintCaption(graphics, Bar);
            if (Environment.GetEnvironmentVariable("RIBBONKIT_THEME_CAPTURE") is { Length: > 0 } directory)
            {
                Directory.CreateDirectory(directory);
                image.Save(Path.Combine(directory, $"luna-{name}-{DeviceDpi}.png"), ImageFormat.Png);
            }
            var actual = image.GetPixel(image.Width / 2, image.Height / 2);
            var expected = CaptionColor(Bar.Theme, false);
            Assert.InRange(Math.Abs(expected.R - actual.R) + Math.Abs(expected.G - actual.G) + Math.Abs(expected.B - actual.B), 0, 5);
            return expected;
        }
    }
}
