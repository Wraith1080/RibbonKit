namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    private void InitializeBackstage()
    {
        ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        // Backstage Layout properties support designer-authored widths; null keeps Auto.
        ribbon.Backstage.NavigationWidth = 120;
        ribbon.FileMenu.ScreenTipDescription = "Open document information, print settings and commands.";
        var info = Page("Document information", "These native fields and their data belong to this application.");
        var nameLabel = new Label { Text = "Document name", AutoSize = true, Location = new(28, 115) };
        var name = new TextBox { BorderStyle = BorderStyle.None, Dock = DockStyle.Top };
        name.DataBindings.Add(new Binding(nameof(TextBox.Text), formattingSource, nameof(FormattingState.Name), true, DataSourceUpdateMode.OnPropertyChanged));
        var notesLabel = new Label { Text = "Notes", AutoSize = true, Location = new(28, 190) };
        var notes = new TextBox { BorderStyle = BorderStyle.None, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Text = "Switch to Print and back: your notes stay here." };
        var nameFrame = FieldFrame(name, new(28, 143), new(280, 26));
        var notesFrame = FieldFrame(new RibbonThemedScrollHost(notes) { Dock = DockStyle.Fill }, new(28, 218), new(440, 115));
        nameFrame.Anchor = notesFrame.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        info.Controls.AddRange([nameLabel, nameFrame, notesLabel, notesFrame]);
        var print = Page("Print", "Choose settings for this demonstration document.");
        print.Controls.Add(new Label { Text = "Copies", AutoSize = true, Location = new(28, 115) });
        var copies = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, BorderStyle = BorderStyle.None, Dock = DockStyle.Top };
        print.Controls.Add(new Label { Text = "Paper size", AutoSize = true, Location = new(28, 190) });
        var paper = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
        paper.Items.AddRange(["A4", "Letter", "Legal"]); paper.SelectedIndex = 0;
        var preview = new Button { Text = "Preview settings", Location = new(28, 275), AutoSize = true, FlatStyle = FlatStyle.Flat };
        var summary = new Label { Text = "No print job has been submitted.", AutoSize = true, Location = new(28, 320) };
        preview.Click += (_, _) => summary.Text = $"Preview: {copies.Value} copies on {paper.Text}.";
        print.Controls.AddRange([FieldFrame(copies, new(28, 143), new(110, 26)), FieldFrame(paper, new(28, 218), new(240, 28)), preview, summary]);
        var newCommand = new RibbonButtonItem { Id = "backstage.new", Text = "New", KeyTip = "N" };
        var saveCommand = new RibbonButtonItem { Id = "backstage.save", Text = "Save", KeyTip = "S" };
        // Full-color image and vector icon examples share the library's left icon slot.
        var infoImage = SystemIcons.Information.ToBitmap();
        newCommand.Click += ActionClick; saveCommand.Click += ActionClick;
        ribbon.Backstage.Items.AddRange(
            new RibbonBackstagePageItem { Id = "backstage.info", Text = "Info", KeyTip = "I", Content = info, Image = infoImage },
            newCommand, saveCommand,
            new RibbonBackstagePageItem { Id = "backstage.print", Text = "Print", KeyTip = "P", Content = print });
        string initialName = _formatting.Name, initialNotes = notes.Text;
        void UpdateDocumentContext()
        {
            ribbon.Backstage.DocumentName = _formatting.Name;
            ribbon.Backstage.DocumentStatus = _formatting.Name != initialName || notes.Text != initialNotes || document.Modified
                ? "Unsaved changes" : "Unsaved document";
        }
        _formatting.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FormattingState.Name)) UpdateDocumentContext();
        };
        notes.TextChanged += (_, _) => UpdateDocumentContext();
        document.ModifiedChanged += (_, _) => UpdateDocumentContext();
        UpdateDocumentContext();
        Disposed += (_, _) => { info.Dispose(); print.Dispose(); infoImage.Dispose(); };
        static RibbonContentFrame FieldFrame(Control field, Point location, Size size)
        {
            var frame = new RibbonContentFrame
            {
                Location = location, Size = size, Padding = new Padding(5, 3, 5, 3),
                AutoSize = field.Dock == DockStyle.Top
            };
            frame.Controls.Add(field);
            return frame;
        }
        static Panel Page(string title, string description)
        {
            var panel = new BackstageSamplePage { AutoScroll = true, BackColor = Color.White, Size = new(540, 400) };
            var headingFont = new Font("Segoe UI", 22);
            panel.Disposed += (_, _) => headingFont.Dispose();
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Font = headingFont, Location = new(24, 24) });
            panel.Controls.Add(new Label { Text = description, AutoSize = true, Location = new(28, 78) });
            return panel;
        }
    }

    private sealed class BackstageSamplePage : Panel, IRibbonAppearanceAware, IRibbonLocalizationAware
    {
        public void OnRibbonLocalizationChanged(RibbonContentLocalization localization) => RightToLeft = localization.RightToLeft;

        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => RibbonContentTheming.ApplyChrome(this, appearance);
    }
}
