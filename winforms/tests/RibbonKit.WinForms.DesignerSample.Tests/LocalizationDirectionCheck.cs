using System.Globalization;
using System.Runtime.InteropServices;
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
            VerifyPastePopup(form, ribbon, output);
            CaptureRtlInputMode(ribbon, output);
            int dpi = form.DeviceDpi;
            form.Close();
            VerifyComboText(output);
            File.WriteAllText(Path.Combine(output, "result.log"),
                $"PASS: package-only Designer Sample at {dpi} DPI. English/Arabic satellites and independent ribbon direction across seven light/dark families. Retained mixed-direction native fields. Authored Backstage page, gallery card order and Paste popup layout follow direction. Read-only and editable combo text survives live direction changes in Compact and Touch.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
            RibbonLocalization.Refresh();
        }
    }

    private static void CaptureRtlInputMode(RibbonControl ribbon, string output)
    {
        var tab = ribbon.Tabs.Single(tab => tab.Groups.Any(group => group.Items.Any(item => item.Id == "inputMode.selector")));
        var selector = (RibbonDropDownItem)tab.Groups.SelectMany(group => group.Items).Single(item => item.Id == "inputMode.selector");
        ribbon.SelectedTab = tab;
        ribbon.RightToLeft = RightToLeft.Yes;
        Application.DoEvents();
        try
        {
            selector.ShowDropDown();
            Application.DoEvents();
            Require(selector.IsDropDownOpen && Control.FromHandle(GetForegroundWindow()) is ToolStripDropDown, "The RTL input-mode popup must open visibly.");
            var popup = Control.FromHandle(GetForegroundWindow())!;
            using var image = new Bitmap(popup.Width, popup.Height);
            using (var graphics = Graphics.FromImage(image)) graphics.CopyFromScreen(popup.PointToScreen(Point.Empty), Point.Empty, popup.Size);
            image.Save(Path.Combine(output, "input-mode-rtl.png"));
        }
        finally { selector.CloseDropDown(); }
    }

    private static void VerifyPastePopup(DesignerForm form, RibbonControl ribbon, string output)
    {
        var paste = form.PopupContentExample.Split;
        var popup = (PopupOptionsControl)paste.Content!;
        var cancel = Descendants(popup).OfType<Button>().Single(button => button.Text == "Cancel");
        ribbon.SelectedTab = ribbon.Tabs.Single(tab => tab.Groups.Any(group => group.Items.Contains(paste)));
        var editor = popup.ValueEditor;
        editor.Text = "Retained Paste value";
        popup.ModeEditor.SelectedIndex = 1;
        foreach (bool rtl in new[] { false, true, false })
        {
            ribbon.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            Application.DoEvents();
            paste.ShowDropDown();
            Application.DoEvents();
            Require(paste.IsDropDownOpen && popup.Visible && popup.RightToLeft == ribbon.RightToLeft, "The retained Paste popup must receive direction.");
            int x = popup.ApplyButton.PointToScreen(Point.Empty).X;
            Require((x > cancel.PointToScreen(Point.Empty).X) == rtl, "The Paste action buttons must mirror as a group.");
            Require(ReferenceEquals(popup.ValueEditor, editor) && editor.Text == "Retained Paste value" && popup.ModeEditor.SelectedIndex == 1,
                "Changing direction must retain the Paste content and editor values.");
            using var image = new Bitmap(popup.Width, popup.Height);
            popup.DrawToBitmap(image, popup.ClientRectangle);
            image.Save(Path.Combine(output, rtl ? "paste-rtl.png" : "paste-ltr.png"));
            paste.CloseDropDown();
        }
    }

    private static void VerifyComboText(string output)
    {
        var origin = Screen.FromPoint(Point.Empty).WorkingArea.Location;
        using var form = new DesignerForm { Backdrop = RibbonWindowBackdrop.None, ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual, Location = origin + new Size(20, 60) };
        var ribbon = form.Ribbon!;
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        var tab = ribbon.Tabs.Single(tab => tab.Groups.SelectMany(group => group.Items).Any(item => item.Text == "Font Size :"));
        ribbon.SelectedTab = tab;
        form.Show();
        form.Activate();
        Application.DoEvents();
        var originalSize = form.ClientSize;
        var combos = tab.Groups.SelectMany(group => group.Items).OfType<RibbonComboBoxItem>()
            .Where(item => item.Text is "Font :" or "Font Size :").ToArray();
        Require(combos.Length == 2 && combos.All(combo => !combo.IsEditable), "Expected the authored read-only font and size combo boxes.");
        foreach (var combo in combos)
        foreach (bool editable in new[] { false, true })
        {
            combo.IsEditable = editable;
            combo.Value = combo.Text == "Font :" ? "Aptos" : "10";
            Application.DoEvents();
            var native = Descendants(ribbon).OfType<ComboBox>().Single(control => control.Name == combo.Id);
            nint handle = native.Handle;
            nint edit = GetWindow(handle, 5); // GW_CHILD
            foreach (var density in new[] { RibbonDensity.Compact, RibbonDensity.Touch, RibbonDensity.Compact })
            {
                // The authored window keeps the font group inline in Compact.
                // Touch needs room for the wider fields and surrounding groups.
                form.ClientSize = density == RibbonDensity.Touch ? new(Math.Max(1400, originalSize.Width), originalSize.Height) : originalSize;
                ribbon.Density = density;
                var before = ReadInk("initial");
                ribbon.RightToLeft = RightToLeft.Yes;
                var mirrored = ReadInk("rtl");
                ribbon.RightToLeft = RightToLeft.No;
                var restored = ReadInk("restored");
                Require(before.Width > 3 && before.SlotWidth == mirrored.SlotWidth && Math.Abs(mirrored.Width - before.Width) <= 2 &&
                    mirrored.Right >= mirrored.SlotWidth - 3 && before == restored,
                    $"The {combo.Text} value was clipped or moved after changing direction. Editable={editable}, density={density}, before={before}, RTL={mirrored}, restored={restored}.");

                (int Width, int Right, int SlotWidth) ReadInk(string stage)
                {
                    Application.DoEvents();
                    Require(native.Visible, $"The {combo.Text} field must stay inline in {density}.");
                    Require(handle == native.Handle && GetWindow(handle, 5) == edit, $"Changing direction replaced the {combo.Text} HWND.");
                    Require(native.ClientSize == native.Size, $"A native border or scrollbar changed the {combo.Text} client area in {stage}.");
                    using var measure = native.CreateGraphics();
                    var slot = Rectangle.Round(native.Region!.GetBounds(measure));
                    Require(slot.Width > 0 && slot.Height > 0, $"The {combo.Text} text slot is empty.");
                    using var image = RenderComboField(form, native);
                    image.Save(Path.Combine(output, $"{(editable ? "editable" : "read-only")}-{(combo.Text == "Font :" ? "font" : "size")}-{density}-{stage}.png"));
                    int left = slot.Width, right = 0, ink = 0;
                    for (int x = 0; x < slot.Width; x++)
                    for (int y = 0; y < slot.Height; y++)
                    {
                        var pixel = image.GetPixel(slot.X + x, slot.Y + y);
                        if (pixel.R >= 128 || pixel.G >= 128 || pixel.B >= 128) continue;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x + 1);
                        ink++;
                    }
                    Require(ink > 5 && ink < slot.Width * slot.Height / 2,
                        $"Missing text ink for {combo.Text} in {stage}. Editable={editable}, density={density}.");
                    return (right - left, right, slot.Width);
                }
            }
        }
    }

    private static Bitmap RenderComboField(Form form, ComboBox combo)
    {
        var area = combo.Parent!.RectangleToScreen(combo.Bounds);
        using var client = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        using (var graphics = Graphics.FromImage(client))
        {
            nint dc = graphics.GetHdc();
            try { Require(PrintWindow(form.Handle, dc, 1), "Could not render the Designer Sample client area."); }
            finally { graphics.ReleaseHdc(dc); }
        }
        return client.Clone(form.RectangleToClient(area), client.PixelFormat);
    }

    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint command);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool PrintWindow(nint window, nint dc, uint flags);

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
        Require(heading.Text == "معلومات المستند" && IsLeftOf(document, title), "Arabic Backstage content should support LTR independently.");
        ribbon.RightToLeft = RightToLeft.Yes;
        Require(IsLeftOf(title, document) && title.RightToLeft == RightToLeft.Yes, "The authored Backstage table and editor must follow its localization callback.");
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

        static bool IsLeftOf(Control left, Control right) =>
            left.RectangleToScreen(left.ClientRectangle).Right <= right.PointToScreen(Point.Empty).X;
    }

    private sealed class SampleText { public string Value { get; set; } = ""; }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(control => Descendants(control).Prepend(control));
}
