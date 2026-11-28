namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    private RibbonDropDownItem CreateBackstageTestMenu()
    {
        const string itemPrefix = "demo.backstage.test.item.";
        const int pagesPerBatch = 16, commandsPerBatch = 4;
        int batchCount = 0;
        var icon = RibbonStockIcons.Create("document");
        var menu = new RibbonDropDownItem { Id = "demo.window.backstageTest", Text = "Backstage test items", KeyTip = "T",
            SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        var add = new RibbonButtonItem { Id = "demo.window.backstageTest.add", Text = "Add 20 test items", KeyTip = "A",
            ScreenTipDescription = "Add 16 numbered pages and four commands to exercise Backstage overflow." };
        var remove = new RibbonButtonItem { Id = "demo.window.backstageTest.remove", Text = "Remove test items", KeyTip = "R", Enabled = false };
        add.Click += (_, _) =>
        {
            ribbon.BeginUpdate();
            try
            {
                for (int index = 1; index <= pagesPerBatch; index++)
                {
                    int number = batchCount * pagesPerBatch + index;
                    var content = new Label { Text = $"Backstage test page {number}", Padding = new Padding(24), BackColor = Color.Transparent };
                    var page = new RibbonBackstagePageItem
                    {
                        Id = itemPrefix + "page." + number, Text = $"Test page {number}",
                        Icon = index % 4 == 0 ? null : icon, Content = content
                    };
                    page.Disposed += (_, _) => content.Dispose();
                    ribbon.Backstage.Items.Add(page);
                }
                for (int index = 1; index <= commandsPerBatch; index++)
                {
                    int number = batchCount * commandsPerBatch + index;
                    var command = new RibbonButtonItem
                    {
                        Id = itemPrefix + "command." + number, Text = $"Test command {number}",
                        Icon = index % 2 == 0 ? null : icon
                    };
                    command.Click += ActionClick;
                    var section = index <= 2 ? ribbon.Backstage.Items : ribbon.Backstage.FooterItems;
                    section.Add(command);
                }
            }
            finally { ribbon.EndUpdate(); }
            batchCount++;
            remove.Enabled = true;
            status.Text = $"{batchCount * (pagesPerBatch + commandsPerBatch)} Backstage test items";
        };
        remove.Click += (_, _) =>
        {
            var items = ribbon.Backstage.Items.Concat(ribbon.Backstage.FooterItems)
                .Where(item => item.Id.StartsWith(itemPrefix, StringComparison.Ordinal)).ToArray();
            ribbon.BeginUpdate();
            try { foreach (var item in items) item.Dispose(); }
            finally { ribbon.EndUpdate(); }
            batchCount = 0;
            remove.Enabled = false;
            status.Text = "Backstage test items removed";
        };
        menu.Items.AddRange(add, remove);
        return menu;
    }

    private void InitializeBackstage()
    {
        ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        // Backstage Layout properties support designer-authored widths; null keeps Auto.
        ribbon.FileMenu.ScreenTipDescription = "Open document information, print settings and commands.";
        var info = Page("Document information", "These native fields and their data belong to this application.");
        var nameLabel = new Label { Text = "Document name", AutoSize = true, Location = new(28, 115) };
        var name = new TextBox { Location = new(28, 143), Width = 280, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        name.DataBindings.Add(new Binding(nameof(TextBox.Text), formattingSource, nameof(FormattingState.Name), true, DataSourceUpdateMode.OnPropertyChanged));
        var notesLabel = new Label { Text = "Notes", AutoSize = true, Location = new(28, 190) };
        var notes = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new(28, 218), Size = new(440, 115), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Text = "Switch to Print and back: your notes stay here." };
        info.Controls.AddRange([nameLabel, name, notesLabel, notes]);
        var print = Page("Print", "Choose settings for this demonstration document.");
        print.Controls.Add(new Label { Text = "Copies", AutoSize = true, Location = new(28, 115) });
        var copies = new NumericUpDown { Minimum = 1, Maximum = 99, Value = 1, Location = new(28, 143), Width = 110 };
        print.Controls.Add(new Label { Text = "Paper size", AutoSize = true, Location = new(28, 190) });
        var paper = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new(28, 218), Width = 240 };
        paper.Items.AddRange(["A4", "Letter", "Legal"]); paper.SelectedIndex = 0;
        var preview = new Button { Text = "Preview settings", Location = new(28, 275), AutoSize = true };
        var summary = new Label { Text = "No print job has been submitted.", AutoSize = true, Location = new(28, 320) };
        preview.Click += (_, _) => summary.Text = $"Preview: {copies.Value} copies on {paper.Text}.";
        print.Controls.AddRange([copies, paper, preview, summary]);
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
        static Panel Page(string title, string description)
        {
            var panel = new Panel { AutoScroll = true, BackColor = Color.White, Size = new(540, 400) };
            var headingFont = new Font("Segoe UI", 22);
            panel.Disposed += (_, _) => headingFont.Dispose();
            panel.Controls.Add(new Label { Text = title, AutoSize = true, Font = headingFont, Location = new(24, 24) });
            panel.Controls.Add(new Label { Text = description, AutoSize = true, Location = new(28, 78) });
            return panel;
        }
    }
}
