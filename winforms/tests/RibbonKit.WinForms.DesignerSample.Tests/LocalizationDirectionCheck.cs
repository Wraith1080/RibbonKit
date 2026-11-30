using System.Globalization;
using RibbonKit.WinForms;
using RibbonKit.WinForms.Samples;

namespace RibbonKitDesignerConsumer;

internal static class LocalizationDirectionCheck
{
    internal static void Verify(DesignerForm form, string output)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            var ribbon = form.Ribbon ?? throw new InvalidOperationException("Missing Designer Sample ribbon.");
            using var defaultRibbon = new RibbonControl();
            form.Show();
            Application.DoEvents();
            ControlSamplesWindow.Open(form, ribbon);
            var lab = form.OwnedForms.OfType<ControlSamplesWindow>().Single();
            var tabs = Descendants(lab).OfType<TabControl>().Single();
            tabs.SelectedIndex = 1;
            var direction = (CheckBox)lab.Controls.Find("RibbonDirection", true).Single();
            var language = (ComboBox)lab.Controls.Find("RibbonLanguage", true).Single();
            var hostedDirection = Descendants(lab).OfType<CheckBox>().Single(control => control.Text == "Right-to-left");
            hostedDirection.Checked = true;
            var inherited = (TextBox)lab.Controls.Find("InheritedDirectionEditor", true).Single();
            var explicitLeft = (TextBox)lab.Controls.Find("LeftToRightEditor", true).Single();
            Require(inherited.RightToLeft == RightToLeft.Yes && explicitLeft.RightToLeft == RightToLeft.No,
                "Inherited and explicit editor directions must differ.");
            using var source = new BindingSource { DataSource = new SampleText { Value = "Report تقرير" } };
            var binding = inherited.DataBindings.Add(nameof(TextBox.Text), source, nameof(SampleText.Value), false, DataSourceUpdateMode.OnPropertyChanged);
            explicitLeft.Select(1, 3);
            var handles = (inherited.Handle, explicitLeft.Handle);

            foreach (var theme in Enum.GetValues<RibbonBuiltInTheme>())
            foreach (bool dark in new[] { false, true })
            {
                ribbon.BuiltInTheme = theme;
                ribbon.DarkMode = dark;
                direction.Checked = true;
                language.SelectedIndex = 0;
                Require(defaultRibbon.FileMenu.Text == "File" && ribbon.RightToLeft == RightToLeft.Yes,
                    "English must remain available with RTL geometry.");
                language.SelectedIndex = 1;
                Require(defaultRibbon.FileMenu.Text == "ملف", "Arabic satellite resources did not load from the package.");
                direction.Checked = false;
                Require(defaultRibbon.FileMenu.Text == "ملف" && ribbon.RightToLeft == RightToLeft.No,
                    "Arabic must remain available with LTR geometry.");
                Require(handles == (inherited.Handle, explicitLeft.Handle) &&
                    ReferenceEquals(binding, inherited.DataBindings[nameof(TextBox.Text)]) && inherited.Text == "Report تقرير" && (explicitLeft.SelectionStart, explicitLeft.SelectionLength) == (1, 3),
                    "A ribbon language, direction or palette change replaced a native field or edited its state.");
            }
            lab.Close();
            VerifyAuthoredContent(form, ribbon);
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "result.log"),
                $"PASS: package-only Designer Sample at {form.DeviceDpi} DPI. English/Arabic satellites and independent ribbon direction across seven light/dark families. Retained mixed-direction native fields. Authored Backstage page and gallery card order follow direction.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            RibbonLocalization.Refresh();
        }
    }

    private static void VerifyAuthoredContent(Form form, RibbonControl ribbon)
    {
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        ribbon.LayoutMode = RibbonLayoutMode.Classic;
        ribbon.DarkMode = false;
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        ribbon.IsBackstageOpen = true;
        var info = ribbon.Backstage.Items.OfType<RibbonBackstagePageItem>().First(page => page.Content is BackstageInfoControl);
        ribbon.Backstage.SelectedPage = info;
        var page = (BackstageInfoControl)info.Content!;
        var heading = page.Controls.Find("headingLabel", true).Single();
        var document = page.Controls.Find("titleLabel", true).Single();
        var title = page.Controls.Find("titleTextBox", true).Single();
        Require(heading.Text == "معلومات المستند" && document.Left < title.Left, "Arabic Backstage content should support LTR independently.");
        ribbon.RightToLeft = RightToLeft.Yes;
        Require(document.Left > title.Left && title.RightToLeft == RightToLeft.Yes, "The authored Backstage table and editor must follow its localization callback.");
        ribbon.IsBackstageOpen = false;

        var galleryTab = ribbon.Tabs.First(tab => tab.Groups.SelectMany(group => group.Items).OfType<RibbonGalleryItem>()
            .Any(gallery => gallery.InRibbonPresenterType == typeof(GalleryStylesStripControl)));
        ribbon.SelectedTab = galleryTab;
        Application.DoEvents();
        var strip = Descendants(form).OfType<GalleryStylesStripControl>().Single(control => control.Visible);
        var tiles = strip.Context.Gallery.Items.OfType<RibbonGalleryTile>().Where(tile => tile.Visible).Take(2).ToArray();
        Require(strip.GetItemBounds(tiles[0]).Left > strip.GetItemBounds(tiles[1]).Left, "Authored gallery cards must start at the right.");
        var handle = strip.Handle;
        ribbon.RightToLeft = RightToLeft.No;
        Require(strip.GetItemBounds(tiles[0]).Left < strip.GetItemBounds(tiles[1]).Left, "Gallery card order did not return to LTR.");
        Require(strip.Handle == handle, "Changing direction replaced the inline presenter HWND.");
    }

    private sealed class SampleText { public string Value { get; set; } = ""; }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(control => Descendants(control).Prepend(control));
}
