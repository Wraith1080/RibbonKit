namespace RibbonKit.WinForms.Showcase;

internal sealed class MdiShowcaseForm : RibbonForm
{
    private readonly RibbonControl _ribbon = new() { Dock = DockStyle.Top, AnimationLevel = RibbonAnimationLevel.Subtle };
    private int _nextDocument;

    internal MdiShowcaseForm(RibbonForm? appearanceOwner = null)
    {
        Text = "RibbonKit MDI Workspace";
        ClientSize = new(960, 600);
        MinimumSize = new(420, 340);
        StartPosition = FormStartPosition.CenterParent;
        IsMdiContainer = true;
        MergeMdiChildCaption = true;
        Controls.Add(_ribbon);
        Ribbon = _ribbon;
        if (appearanceOwner?.Ribbon is { } ownerRibbon)
        {
            _ribbon.Theme = ownerRibbon.Theme;
            _ribbon.RightToLeft = ownerRibbon.RightToLeft;
            _ribbon.AnimationLevel = ownerRibbon.AnimationLevel;
            _ribbon.TabContentAnimation = ownerRibbon.TabContentAnimation;
            _ribbon.Backstage.NavigationBackgroundOpacity = ownerRibbon.Backstage.NavigationBackgroundOpacity;
            TitleBarColor = appearanceOwner.TitleBarColor;
            TitleBarTintOpacity = appearanceOwner.TitleBarTintOpacity;
            AeroFrameTint = appearanceOwner.AeroFrameTint;
            AeroFrameTintIntensity = appearanceOwner.AeroFrameTintIntensity;
            FrameAppearance = appearanceOwner.FrameAppearance;
            Backdrop = appearanceOwner.Backdrop;
        }
        _ribbon.FileMenu.Visible = true;
        _ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        _ribbon.Backstage.Items.Add(new RibbonBackstagePageItem
        {
            Text = "Info",
            Content = new Label { Text = "RibbonKit MDI Workspace", AutoSize = true, Location = new(24, 24) }
        });
        var window = new RibbonTab { Id = "mdi.window", Text = "Window", KeyTip = "W" };
        var documents = new RibbonGroup { Text = "Documents" };
        documents.Items.AddRange(
            Command("New Notes", "N", () => OpenDocument("Notes")),
            Command("New Report", "R", () => OpenDocument("Report")),
            Command("Open Reference", "P", () => OpenDocument("Reference")));
        var arrange = new RibbonGroup { Text = "Arrange" };
        var windowList = new RibbonDropDownItem { Text = "Switch Window", KeyTip = "S" };
        windowList.DropDownOpening += (_, e) =>
        {
            foreach (var entry in windowList.Items.ToArray()) entry.Dispose();
            foreach (var child in MdiChildren)
            {
                var entry = new RibbonRadioButtonItem { Text = child.Text, Checked = ReferenceEquals(child, ActiveMdiChild) };
                entry.Click += (_, _) =>
                {
                    if (child.IsDisposed) return;
                    if (child.WindowState == FormWindowState.Minimized) child.WindowState = FormWindowState.Normal;
                    child.Activate();
                };
                windowList.Items.Add(entry);
            }
            e.Cancel = windowList.Items.Count == 0;
        };
        arrange.Items.AddRange(
            windowList,
            Command("Cascade", "C", () => LayoutMdi(MdiLayout.Cascade)),
            Command("Tile Horizontally", "H", () => LayoutMdi(MdiLayout.TileHorizontal)),
            Command("Tile Vertically", "V", () => LayoutMdi(MdiLayout.TileVertical)));
        window.Groups.AddRange(documents, arrange);
        _ribbon.Tabs.Add(window);
        _ribbon.ThemeChanged += (_, _) =>
        {
            foreach (var child in MdiChildren)
                if (child.Controls.OfType<RibbonBackdropPanel>().FirstOrDefault() is { } document) ApplyDocumentTheme(document);
        };
        MdiChildActivate += (_, _) => _ribbon.Backstage.DocumentName = ActiveMdiChild?.Text ?? "";
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        OpenDocument("Notes");
        OpenDocument("Report");
        LayoutMdi(MdiLayout.TileVertical);
    }

    internal Form OpenDocument(string kind)
    {
        var title = $"{kind} {++_nextDocument}";
        var child = new RibbonMdiChildForm
        {
            Text = title,
            Size = new(400, 260),
            MdiParent = this,
            Icon = kind switch { "Notes" => SystemIcons.Information, "Report" => SystemIcons.Application, _ => SystemIcons.Question }
        };
        var editor = new TextBox { Name = "documentEditor", Dock = DockStyle.Fill, Multiline = true, Text = title, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None };
        var document = new RibbonBackdropPanel { Dock = DockStyle.Fill };
        document.Controls.Add(editor);
        child.Controls.Add(document);
        ApplyDocumentTheme(document);
        if (kind is "Notes" or "Report")
        {
            var source = new RibbonMergeSource();
            child.Disposed += (_, _) => source.Dispose();
            var tools = new RibbonTab { Text = kind + " Tools", KeyTip = "T" };
            var editing = new RibbonGroup { Text = "Document" };
            editing.Items.Add(Command("Append " + kind, "A", () => editor.AppendText(Environment.NewLine + kind + " updated")));
            tools.Groups.Add(editing);
            source.Tabs.Add(tools);
            var contribution = new RibbonGroupContribution { TargetTabId = "mdi.window" };
            contribution.Group.Text = kind;
            contribution.Group.Items.Add(Command("Select " + kind + " Tools", "E", () => _ribbon.SelectedTab = tools));
            source.Groups.Add(contribution);
            SetMdiMergeSource(child, source);
        }
        else
        {
            editor.ReadOnly = true;
        }
        child.Show();
        return child;
    }

    private void ApplyDocumentTheme(Control document)
    {
        var theme = _ribbon.Theme;
        RibbonContentTheming.ApplyChrome(document, new(theme, RibbonContentSurface.MdiDocument, new(theme.Surface)));
    }

    private static RibbonButtonItem Command(string text, string keyTip, Action execute)
    {
        var command = new RibbonButtonItem { Text = text, KeyTip = keyTip };
        command.Click += (_, _) => execute();
        return command;
    }
}
