using System.Runtime.InteropServices;
using RibbonKit.WinForms;

namespace IndependentConsumer;

internal static class ControlSamplesChecks
{
    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint handle, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint handle, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint handle, int index);

    [DllImport("user32.dll")]
    private static extern bool GetComboBoxInfo(nint handle, ref ComboInfo info);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint handle, out NativeRectangle rectangle);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle { internal int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ComboInfo
    {
        internal int Size;
        internal NativeRectangle Item, Button;
        internal int State;
        internal nint Combo, Edit, List;
    }

    internal static int Verify(RibbonForm owner, string output, bool desktop = false)
    {
        Directory.CreateDirectory(output);
        try
        {
            owner.StartPosition = FormStartPosition.Manual;
            owner.Location = desktop ? Screen.PrimaryScreen!.WorkingArea.Location + new Size(100, 100) : new(-16000, -16000);
            owner.ShowInTaskbar = false;
            owner.Show();
            var ribbon = owner.Ribbon!;
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            var tab = ribbon.Tabs.Single(tab => tab.Id == "demo.controlSamples");
            ribbon.SelectedTab = tab;
            var open = tab.Groups.SelectMany(group => group.Items).Single(item => item.Id == "demo.controlSamples.open");
            open.PerformClick();
            using var window = owner.OwnedForms.Single(form => form.Name == "RibbonControlSamplesWindow");
            if (!desktop) window.Location = owner.Location;
            Application.DoEvents();

            var controls = Descendants(window).ToArray();
            var arrows = controls.OfType<ComboBox>().Single(combo => combo.Name == "ScrollArrows");
            foreach (var mode in Enum.GetValues<RibbonScrollButtonVisibility>())
            {
                arrows.SelectedIndex = (int)mode;
                if (controls.OfType<RibbonThemedScrollHost>().Any(host => host.ScrollButtonVisibility != mode))
                    throw new InvalidOperationException("The arrow chooser should set the mode on every sample scrollbar.");
            }
            arrows.SelectedIndex = (int)RibbonScrollButtonVisibility.ThemeDefault;
            Type[] expected = [typeof(UserControl), typeof(Panel), typeof(FlowLayoutPanel), typeof(TableLayoutPanel),
                typeof(GroupBox), typeof(Label), typeof(TextBox), typeof(ComboBox), typeof(NumericUpDown),
                typeof(Button), typeof(CheckBox), typeof(RadioButton), typeof(ListBox), typeof(CheckedListBox),
                typeof(ListView), typeof(TreeView), typeof(TabPage), typeof(TabControl)];
            foreach (var type in expected)
                if (!controls.Any(type.IsInstanceOfType)) throw new InvalidOperationException($"Missing {type.Name} sample.");

            using (var designWindow = (Form)Activator.CreateInstance(window.GetType())!)
            {
                var formType = designWindow.GetType();
                using var resources = formType.Assembly.GetManifestResourceStream(formType, "ControlSamplesWindow.resources");
                if (resources is null) throw new InvalidOperationException("Control Samples must carry the form's designer resource.");
                var designControls = Descendants(designWindow).ToArray();
                if (designControls.OfType<TabControl>().Single().TabCount != 2 ||
                    designControls.OfType<RibbonThemedScrollHost>().Any() || designControls.OfType<TreeView>().Count() != 1)
                    throw new InvalidOperationException("Opening the sample layout without a ribbon should show the editable native controls.");
            }

            var pages = controls.OfType<TabControl>().Single();
            var number = controls.OfType<NumericUpDown>().Single();
            var nameField = controls.OfType<TextBox>().Single(field => field.Name == "InheritedDirectionEditor");
            var choice = controls.OfType<ComboBox>().Single(field => field.Name == "ControlSampleStatus");
            var language = controls.OfType<ComboBox>().Single(field => field.Name == "RibbonLanguage");
            if (language.DrawMode != DrawMode.OwnerDrawFixed || language.Parent is not RibbonContentFrame languageFrame ||
                !languageFrame.DisplayRectangle.Contains(language.Bounds))
                throw new InvalidOperationException("The language chooser should use the same framed combo chrome as the fields tab.");
            var radios = controls.OfType<RadioButton>().ToArray();
            ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Flat;
            ribbon.DarkMode = false;
            var theme = ribbon.Theme;
            Capture("lists-2024-flat-light");
            pages.SelectedIndex = 1;
            Application.DoEvents();
            Capture("fields-2024-flat-light");
            VerifyEditorRows();
            var defaultSize = window.Size;
            window.Size = window.MinimumSize;
            Application.DoEvents();
            VerifyEditorRows();
            window.Size = defaultSize;
            pages.SelectedIndex = 0;

            ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
            ribbon.DarkMode = true;
            theme = ribbon.Theme;
            if (window.BackColor.ToArgb() != theme.Surface.ToArgb() || controls.OfType<RibbonThemedScrollHost>().Any(host => host.Theme != theme))
                throw new InvalidOperationException("The open sample window did not follow the parent's dark mode change.");
            open.PerformClick();
            if (!ReferenceEquals(window, owner.OwnedForms.Single())) throw new InvalidOperationException("Reopening should bring the same window forward.");
            if (desktop) Capture("lists-ltr");
            pages.SelectedIndex = 1;
            if (desktop) Capture("fields-initial");
            radios[1].PerformClick();
            if (radios[0].Checked || !radios[1].Checked) throw new InvalidOperationException("The themed radio buttons should retain native selection.");
            radios[0].PerformClick();
            nameField.Focus();
            number.UpButton();
            nameField.Text = "Current report";
            choice.SelectedIndex = 1;
            foreach (TabPage page in pages.TabPages)
            {
                pages.SelectedTab = page;
                Application.DoEvents();
                var scrollHosts = Descendants(page).OfType<RibbonThemedScrollHost>().ToArray();
                if (scrollHosts.Length != (page == pages.TabPages[0] ? 4 : 1) || scrollHosts.Any(host =>
                    !ReferenceEquals(host.Theme, theme) || !host.Controls.Cast<Control>().Any(child => child != host.Content.Parent && child.Visible)))
                    throw new InvalidOperationException($"Expected active themed scrollbars on {page.Text}.");
                VerifyTabJoin();
                Capture(page == pages.TabPages[0] ? "lists" : "fields");
            }
            VerifyFields(rtl: false);
            VerifyHover(rtl: false);
            ribbon.DarkMode = false;
            foreach (var (family, name) in new[] { (RibbonBuiltInTheme.Office2010Blue, "2010"), (RibbonBuiltInTheme.Office2007Blue, "2007"), (RibbonBuiltInTheme.Office2021Light, "2021") })
            {
                ribbon.BuiltInTheme = family;
                theme = ribbon.Theme;
                var editorBackground = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
                var editorForeground = theme.EditorForeground.IsEmpty ? theme.Foreground : theme.EditorForeground;
                if (window.BackColor.ToArgb() != theme.Surface.ToArgb() || nameField.BackColor.ToArgb() != editorBackground.ToArgb() ||
                    nameField.ForeColor.ToArgb() != editorForeground.ToArgb() ||
                    controls.OfType<RibbonThemedScrollHost>().Any(host => host.Theme != theme))
                    throw new InvalidOperationException($"The open sample window did not adopt the Office {name} palette.");
                if (number.Value != 3 || nameField.Text != "Current report" || choice.SelectedIndex != 1)
                    throw new InvalidOperationException("Changing the palette should preserve the native editors' values.");
                pages.SelectedIndex = 0;
                Application.DoEvents();
                Capture("lists-" + name);
                pages.SelectedIndex = 1;
                Application.DoEvents();
                VerifyTabJoin();
                VerifyHover(rtl: false);
                Capture("fields-" + name);
            }
            ribbon.Theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Flat, darkMode: true, accent: Color.Teal);
            theme = ribbon.Theme;
            if (window.BackColor.ToArgb() != theme.Surface.ToArgb() || controls.OfType<RibbonThemedScrollHost>().Any(host => host.Theme != theme))
                throw new InvalidOperationException("The open sample window did not adopt the accented Office 2024 Flat palette.");
            Application.DoEvents();
            VerifyTabJoin();
            VerifyHover(rtl: false);
            Capture("fields-2024-flat");
            ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2021Light;
            theme = ribbon.Theme;
            controls.OfType<CheckBox>().Single(check => check.Text == "Right-to-left").Checked = true;
            Application.DoEvents();
            VerifyFields(rtl: true);
            VerifyHover(rtl: true);
            Capture("fields-rtl");
            VerifyTabJoin();
            pages.SelectedIndex = 0;
            Application.DoEvents();
            if (desktop) Capture("lists-rtl");
            VerifyTabJoin();
            VerifyMirroredLists();
            var listHost = controls.OfType<RibbonThemedScrollHost>().Single(host => host.Content.GetType() == typeof(ListBox));
            if (listHost.Content.RightToLeft != RightToLeft.Yes || listHost.Content.Parent!.Left <= 0)
                throw new InvalidOperationException("The ListBox and its vertical scrollbar should follow the RTL toggle.");
            controls.OfType<CheckBox>().Single(check => check.Text == "Fewer items").Checked = true;
            Application.DoEvents();
            if (((ListBox)listHost.Content).Items.Count != 3 || listHost.Content.Parent.Left > 0)
                throw new InvalidOperationException("The scrollbar should disappear when the list fits.");
            string paint = desktop ? " and the desktop repaint" : "";
            File.WriteAllText(Path.Combine(output, "result.log"), $"PASS: Control Samples verified live palettes, preserved values, aligned fields, native combo and spinner input, editor and tab hover from native mouse messages in both directions, the tab join, mirrored tree and Details content, and five themed scrollbars{paint} at {window.DeviceDpi} DPI on .NET {Environment.Version}.");
            return 0;

            void VerifyEditorRows()
            {
                var groups = Descendants(pages.SelectedTab!).OfType<GroupBox>().ToArray();
                var inputs = groups.Single(group => group.Text == "Editors and commands");
                var notes = groups.Single(group => group.Text == "Multiline TextBox");
                var rows = Descendants(inputs).OfType<FlowLayoutPanel>().ToArray();
                if (rows.Length != 2 || rows[0].Bottom > rows[1].Top || inputs.Bottom > notes.Top || notes.ClientSize.Height <= notes.Padding.Vertical)
                    throw new InvalidOperationException("The fields tab should stack two editor rows above the multiline text box.");
                foreach (var row in rows)
                {
                    foreach (Control child in row.Controls)
                        if (!row.ClientRectangle.Contains(child.Bounds))
                            throw new InvalidOperationException($"The {row.Name} row clips {child.Name}. Control {child.Bounds}, row {row.ClientRectangle}.");
                }
            }

            void VerifyFields(bool rtl)
            {
                VerifyEditorRows();
                int frameHeight = nameField.Parent!.Height;
                foreach (var field in new Control[] { nameField, choice, number })
                {
                    var frame = field.Parent!;
                    if (frame.Height != frameHeight || field.Left != frame.Padding.Left || frame.Width - field.Right != frame.Padding.Right ||
                        Math.Abs(field.Top - (frame.Height - field.Bottom)) > 1)
                        throw new InvalidOperationException($"The {field.GetType().Name} should have even insets within its field. Field {field.Bounds}, frame {frame.Size}.");
                }
                var edit = number.Controls.OfType<TextBox>().Single();
                var spinner = number.Controls.Cast<Control>().Single(child => !ReferenceEquals(child, edit));
                int minWidth = (int)Math.Round(21 * number.DeviceDpi / 96d);
                if (Math.Abs(edit.Top - (number.Height - edit.Bottom)) > 1 || spinner.Width < minWidth || spinner.Height != number.Height ||
                    (rtl ? spinner.Right != edit.Left : spinner.Left != edit.Right))
                    throw new InvalidOperationException($"The spinner should be larger and mirror around a centered numeric editor. Number {number.Bounds}, edit {edit.Bounds}, spinner {spinner.Bounds}, RTL {rtl}.");
                decimal value = number.Value;
                ClickSpinner(spinner.Height / 4);
                if (number.Value != value + 1) throw new InvalidOperationException("The expanded upper spinner area should increase the value.");
                ClickSpinner(3 * spinner.Height / 4);
                if (number.Value != value) throw new InvalidOperationException("The expanded lower spinner area should decrease the value.");
                nameField.Focus();
                int selected = choice.SelectedIndex;
                nint arrow = (choice.Height / 2 << 16) | (rtl ? 5 : choice.Width - 5);
                SendMessage(choice.Handle, 0x0201, 1, arrow);
                SendMessage(choice.Handle, 0x0202, 0, arrow);
                if (!choice.DroppedDown) throw new InvalidOperationException("Clicking the themed combo must open its native list.");
                if (desktop)
                {
                    var frame = choice.Parent!.RectangleToScreen(choice.Parent.ClientRectangle);
                    var info = new ComboInfo { Size = Marshal.SizeOf<ComboInfo>() };
                    if (!GetComboBoxInfo(choice.Handle, ref info) || !GetWindowRect(info.List, out var list) ||
                        list.Top < frame.Bottom && list.Bottom > frame.Top)
                        throw new InvalidOperationException("The open list must clear the outer themed combo frame.");
                }
                choice.DroppedDown = false;
                if (choice.SelectedIndex != selected) throw new InvalidOperationException("Opening and dismissing the combo must retain its selection.");
                nameField.Focus();

                void ClickSpinner(int y)
                {
                    nint point = (y << 16) | (spinner.Width - 2);
                    SendMessage(spinner.Handle, 0x0201, 1, point);
                    SendMessage(spinner.Handle, 0x0202, 0, point);
                }
            }

            void VerifyHover(bool rtl)
            {
                var textFrame = nameField.Parent!;
                var spin = number.Controls.Cast<Control>().Single(child => child is not TextBox);
                var frameBorder = new Point(textFrame.Width / 2, 0);
                var comboWell = new Point(rtl ? 6 : choice.Width - 7, choice.Height / 4);
                var up = new Point(spin.Width / 4, spin.Height / 4);
                var down = new Point(spin.Width / 4, spin.Height * 3 / 4);
                var otherTab = pages.GetTabRect(0);
                var tabHit = new Point(otherTab.Left + 5, otherTab.Top + otherTab.Height / 2);
                var tabPixel = rtl ? new Point(pages.Width - 1 - tabHit.X, tabHit.Y) : tabHit;
                int selectedChoice = choice.SelectedIndex;
                decimal copies = number.Value;

                pages.Focus();
                Leave(nameField);
                Leave(choice);
                Leave(spin);
                Leave(pages);
                var fieldIdle = Pixel(textFrame, frameBorder);
                var comboIdle = Pixel(choice, comboWell);
                var upIdle = Pixel(spin, up);
                var downIdle = Pixel(spin, down);
                var tabIdle = Pixel(pages, tabPixel);

                Move(nameField, new(nameField.Width / 2, nameField.Height / 2));
                var fieldHot = Pixel(textFrame, frameBorder);
                if (fieldHot == fieldIdle) throw new InvalidOperationException("Hovering native text should highlight its frame.");
                nameField.Focus();
                var focused = Pixel(textFrame, frameBorder);
                Leave(nameField);
                if (focused == fieldIdle || focused == fieldHot || Pixel(textFrame, frameBorder) != focused)
                    throw new InvalidOperationException("Focus should take precedence over editor hover.");
                pages.Focus();
                if (Pixel(textFrame, frameBorder) != fieldIdle) throw new InvalidOperationException("Leaving the text field should restore its idle frame.");

                Move(choice, comboWell);
                var comboHot = Pixel(choice, comboWell);
                if (comboHot == comboIdle) throw new InvalidOperationException("Hovering a closed combo should highlight its arrow well.");
                choice.DroppedDown = true;
                var comboOpen = Pixel(choice, comboWell);
                if (comboOpen == comboHot || comboOpen == comboIdle)
                    throw new InvalidOperationException("The open combo should show a distinct arrow well.");
                choice.DroppedDown = false;
                Leave(choice);
                if (Pixel(choice, comboWell) != comboIdle) throw new InvalidOperationException("Closing and leaving the combo should restore its idle arrow well.");
                Move(choice, comboWell);
                choice.Enabled = false;
                var disabled = Pixel(choice, comboWell);
                Leave(choice);
                if (disabled == comboHot || Pixel(choice, comboWell) != disabled)
                    throw new InvalidOperationException("Disabling a hovered combo should clear its highlight.");
                choice.Enabled = true;

                Move(spin, up);
                if (Pixel(spin, up) == upIdle || Pixel(spin, down) != downIdle)
                    throw new InvalidOperationException("Hovering the top spinner button should highlight only that half.");
                Move(spin, down);
                if (Pixel(spin, up) != upIdle || Pixel(spin, down) == downIdle)
                    throw new InvalidOperationException("Moving down the spinner should transfer hover to the lower half.");
                Leave(spin);
                if (Pixel(spin, up) != upIdle || Pixel(spin, down) != downIdle)
                    throw new InvalidOperationException("Leaving the spinner should restore both buttons.");

                if (ribbon.BuiltInTheme is RibbonBuiltInTheme.Office2007Blue or RibbonBuiltInTheme.Office2010Blue)
                {
                    var radio = radios[1];
                    var center = new Point((int)Math.Round(10 * radio.DeviceDpi / 96d), radio.Height / 2);
                    Leave(radio);
                    var idle = Pixel(radio, center);
                    Move(radio, center);
                    if (Pixel(radio, center) == idle || radio.Checked)
                        throw new InvalidOperationException("Hovering the legacy radio should fill its circle while it remains unchecked.");
                    Leave(radio);
                    if (Pixel(radio, center) != idle) throw new InvalidOperationException("Leaving the legacy radio should clear its hover fill.");
                }

                Move(pages, tabHit);
                if (Pixel(pages, tabPixel) == tabIdle)
                    throw new InvalidOperationException($"Hovering a tab header should highlight the header. RTL {rtl}.");
                VerifyTabJoin();
                Leave(pages);
                if (Pixel(pages, tabPixel) != tabIdle || pages.SelectedIndex != 1 || choice.SelectedIndex != selectedChoice || number.Value != copies)
                    throw new InvalidOperationException("Leaving the tab header should restore its paint and preserve native values and selection.");

                static Color Pixel(Control control, Point point)
                {
                    using var image = new Bitmap(control.Width, control.Height);
                    control.DrawToBitmap(image, new(Point.Empty, image.Size));
                    return image.GetPixel(point.X, point.Y);
                }

                static void Move(Control control, Point point) => SendMessage(control.Handle, 0x0200, 0, (point.Y << 16) | point.X);
                static void Leave(Control control) => SendMessage(control.Handle, 0x02A3, 0, 0);
            }

            void VerifyMirroredLists()
            {
                var tree = controls.OfType<TreeView>().Single();
                var details = controls.OfType<ListView>().Single();
                const int extendedStyle = -20, mirroredLayout = 0x00400000; // WS_EX_LAYOUTRTL
                foreach (var control in new Control[] { tree, details })
                {
                    if ((GetWindowLong(control.Handle, extendedStyle) & mirroredLayout) == 0 || control.Parent!.Left <= 0)
                        throw new InvalidOperationException($"{control.GetType().Name} must mirror both its native content and themed scrollbar.");
                }
                var node = tree.Nodes[0].Bounds;
                var columns = details.Items[0].SubItems;
                if (ScreenRight(tree, node) < tree.RectangleToScreen(tree.ClientRectangle).Right - tree.Width / 2 ||
                    ScreenRight(details, columns[0].Bounds) <= ScreenRight(details, columns[1].Bounds))
                    throw new InvalidOperationException("The root node and first Details column should start at the right edge in RTL.");

                static int ScreenRight(Control control, Rectangle bounds) => Math.Max(
                    control.PointToScreen(bounds.Location).X, control.PointToScreen(new(bounds.Right, bounds.Top)).X);
            }

            void VerifyTabJoin()
            {
                using var image = new Bitmap(pages.Width, pages.Height);
                pages.DrawToBitmap(image, new(Point.Empty, image.Size));
                var header = pages.GetTabRect(pages.SelectedIndex);
                int join = pages.DisplayRectangle.Top - 3;
                int x = header.Left + header.Width / 2;
                // GetTabRect uses the native layout coordinates. The bitmap contains the mirrored output.
                if (pages.RightToLeftLayout) x = pages.Width - 1 - x;
                int surface = theme.Surface.ToArgb();
                if (image.GetPixel(x, join - 1).ToArgb() != surface || image.GetPixel(x, join).ToArgb() != surface ||
                    image.GetPixel(pages.Width / 2, join).ToArgb() == surface)
                    throw new InvalidOperationException($"The selected tab should open into the page while the remaining border stays visible. Tab {header}, join {join}, RTL {pages.RightToLeftLayout}.");
            }

            void Capture(string name)
            {
                var size = desktop ? window.ClientSize : window.Size;
                using var image = new Bitmap(size.Width, size.Height);
                if (desktop)
                {
                    // Drain window messages and allow the compositor to present the new client frame.
                    for (int frame = 0; frame < 4; frame++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(25);
                    }
                    DwmFlush();
                    var location = window.PointToScreen(Point.Empty);
                    var corners = new[] { new Point(6, 6), new(size.Width - 7, 6), new(6, size.Height - 7), new(size.Width - 7, size.Height - 7) };
                    if (corners.Any(point => GetAncestor(WindowFromPoint(location + (Size)point), 2) != window.Handle))
                        throw new InvalidOperationException("The sample window must be unobstructed for the desktop check.");
                    using var graphics = Graphics.FromImage(image);
                    graphics.CopyFromScreen(location, Point.Empty, size);
                }
                else window.DrawToBitmap(image, new(Point.Empty, size));
                image.Save(Path.Combine(output, name + ".png"));
                if (desktop) VerifyDesktopPaint(image);
            }

            void VerifyDesktopPaint(Bitmap image)
            {
                var origin = window.PointToScreen(Point.Empty);
                var tabClient = pages.RectangleToScreen(pages.ClientRectangle);
                var page = Rectangle.Inflate(pages.DisplayRectangle, 3, 3);
                int left = pages.RightToLeftLayout ? pages.Width - page.Right : page.Left;
                int right = left + page.Width - 1;
                int y = tabClient.Top - origin.Y + page.Top + page.Height / 2;
                int x = tabClient.Left - origin.X;
                int border = theme.Border.ToArgb();
                if (image.GetPixel(x + left, y).ToArgb() != border || image.GetPixel(x + right, y).ToArgb() != border ||
                    image.GetPixel(x + left - 1, y).ToArgb() != theme.Surface.ToArgb() || image.GetPixel(x + right + 1, y).ToArgb() != theme.Surface.ToArgb())
                    throw new InvalidOperationException($"Both desktop tab edges should use the palette border with a clear outer margin. RTL {pages.RightToLeftLayout}.");

                if (!number.Visible) return;
                foreach (var control in radios.Cast<Control>().Append(number))
                {
                    var bounds = control.RectangleToScreen(control.ClientRectangle);
                    using var reference = new Bitmap(bounds.Width, bounds.Height);
                    using (var graphics = Graphics.FromImage(reference)) graphics.Clear(control.BackColor);
                    control.DrawToBitmap(reference, new(Point.Empty, reference.Size));
                    int fill = control.BackColor.ToArgb();
                    for (int row = 1; row < reference.Height - 1; row++)
                    for (int column = 1; column < reference.Width - 1; column++)
                    {
                        // Compare blank pixels with clearance from a glyph's antialiased edge.
                        if (reference.GetPixel(column, row).ToArgb() == fill && reference.GetPixel(column - 1, row).ToArgb() == fill &&
                            reference.GetPixel(column + 1, row).ToArgb() == fill && reference.GetPixel(column, row - 1).ToArgb() == fill &&
                            reference.GetPixel(column, row + 1).ToArgb() == fill &&
                            image.GetPixel(bounds.Left - origin.X + column, bounds.Top - origin.Y + row).ToArgb() != fill)
                            throw new InvalidOperationException($"Unexpected ink in the desktop background of {control.GetType().Name} at {column}, {row}.");
                    }
                }
            }
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(output, "failure.log"), error.ToString());
            return 1;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}
