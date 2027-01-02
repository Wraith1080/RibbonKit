using System.CodeDom;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using RibbonKit.WinForms.Design;
using RibbonKit.WinForms.Design.Client;
using RibbonKit.WinForms.Design.Protocol;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class DesignerThemeTests
{
    [Fact]
    public void Defaults_reset_and_direct_assignments_preserve_application_theme_precedence() => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl(); var property = TypeDescriptor.GetProperties(ribbon)[nameof(ribbon.BuiltInTheme)]!;
        Assert.Null(ribbon.BuiltInTheme); Assert.Same(RibbonThemes.Office2024Light, ribbon.Theme); Assert.False(property.ShouldSerializeValue(ribbon));
        var custom = RibbonThemes.Office2024Light with { Accent = Color.DarkMagenta, Background = Color.Beige };
        ribbon.Theme = custom; ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Same(RibbonThemes.Office2024Light, ribbon.Theme); Assert.True(property.ShouldSerializeValue(ribbon));
        property.ResetValue(ribbon); Assert.Null(ribbon.BuiltInTheme); Assert.Same(custom, ribbon.Theme); Assert.False(property.ShouldSerializeValue(ribbon));
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        // Even assignment of the current effective value establishes application ownership.
        ribbon.Theme = ribbon.Theme; Assert.Null(ribbon.BuiltInTheme); Assert.Same(RibbonThemes.Office2024Light, ribbon.Theme);
        Assert.Throws<ArgumentOutOfRangeException>(() => ribbon.BuiltInTheme = (RibbonBuiltInTheme)12);
        Assert.Throws<ArgumentOutOfRangeException>(() => ribbon.Theme = custom with { BodyHeight = -1 });
        Assert.Same(RibbonThemes.Office2024Light, ribbon.Theme);
    });

    [Theory]
    [InlineData(false, RibbonBuiltInTheme.Office2024Light)] [InlineData(true, RibbonBuiltInTheme.Office2024Light)]
    [InlineData(false, RibbonBuiltInTheme.Office2019Light)] [InlineData(true, RibbonBuiltInTheme.Office2019Light)]
    [InlineData(false, RibbonBuiltInTheme.Office2013Light)] [InlineData(true, RibbonBuiltInTheme.Office2013Light)]
    [InlineData(false, RibbonBuiltInTheme.Office2010Blue)] [InlineData(true, RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(false, RibbonBuiltInTheme.Office2007Blue)] [InlineData(true, RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(false, RibbonBuiltInTheme.Office2024Flat)] [InlineData(true, RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(false, RibbonBuiltInTheme.Office2021Light)] [InlineData(true, RibbonBuiltInTheme.Office2021Light)]
    [InlineData(false, RibbonBuiltInTheme.WindowsXpLunaBlue)] [InlineData(true, RibbonBuiltInTheme.WindowsXpLunaBlue)]
    public void Explicit_selection_serializes_as_an_enum_and_default_or_reset_omits_assignment(bool customApplicationTheme, RibbonBuiltInTheme selectedTheme) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl();
        if (customApplicationTheme) ribbon.Theme = ribbon.Theme with { Accent = Color.DarkMagenta };
        Assert.Empty(Serialize(ribbon).OfType<CodeAssignStatement>());
        ribbon.BuiltInTheme = selectedTheme;
        var assignment = Assert.Single(Serialize(ribbon).OfType<CodeAssignStatement>());
        Assert.Equal(nameof(ribbon.BuiltInTheme), Assert.IsType<CodePropertyReferenceExpression>(assignment.Left).PropertyName);
        Assert.Equal(selectedTheme.ToString(), Assert.IsType<CodeFieldReferenceExpression>(assignment.Right).FieldName);
        ribbon.BuiltInTheme = null; Assert.Empty(Serialize(ribbon).OfType<CodeAssignStatement>());
        Assert.Equal(customApplicationTheme ? Color.DarkMagenta : RibbonThemes.Office2024Light.Accent, ribbon.Theme.Accent);
    });

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Root_choice_is_detached_and_cancel_or_unchanged_accept_preserves_the_custom_value(bool acceptUnchanged) => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        var custom = ribbon.Theme with { Accent = Color.DarkMagenta }; ribbon.Theme = custom;
        var draft = RibbonDesignSnapshot.Deserialize(RibbonDesignCommitter.Read(ribbon, host).Serialize());
        using var dialog = new RibbonEditorDialog(draft, value => { RibbonDesignCommitter.Apply(ribbon, host, value); return null; });
        var tree = (TreeView)dialog.Controls.Find("StructureTree", true).Single(); _ = tree.Handle;
        var choice = (ComboBox)dialog.Controls.Find("BuiltInTheme", true).Single();
        Assert.Equal(Enum.GetValues<RibbonBuiltInTheme>().Length + 1, choice.Items.Count); Assert.Equal(0, choice.SelectedIndex); Assert.Equal("Custom application theme", draft.ApplicationTheme);
        choice.SelectedIndex = 1; Assert.Equal("Office2024Light", draft.BuiltInTheme);
        Assert.Null(ribbon.BuiltInTheme); Assert.Same(custom, ribbon.Theme); Assert.Equal(0, host.Transactions);
        if (acceptUnchanged) { choice.SelectedIndex = 0; dialog.AcceptDraft(); }
        else dialog.DialogResult = DialogResult.Cancel;
        Assert.Same(custom, ribbon.Theme); Assert.Null(ribbon.BuiltInTheme); Assert.Equal(0, host.Transactions);
    });

    [Fact]
    public void Theme_and_command_changes_commit_once_and_preserve_authored_owners_and_startup_state() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        var selected = ribbon.SelectedTab; var group = ribbon.Tabs[0].Groups[0]; var command = group.Items[0]; var file = ribbon.FileMenu;
        var contextual = new RibbonTab { Text = "Context", Visible = false, IsContextual = true, ContextualColor = Color.DarkCyan }; ribbon.Tabs.Add(contextual);
        var draft = RibbonDesignCommitter.Read(ribbon, host); draft.BuiltInTheme = "Office2024Light";
        draft.Nodes.Single(node => node.Kind == "Button").Properties.Single(property => property.Name == "Text").Value = "Updated";
        Assert.True(RibbonDesignCommitter.Apply(ribbon, host, draft)); Assert.Equal(1, host.Committed);
        Assert.Equal(RibbonBuiltInTheme.Office2024Light, ribbon.BuiltInTheme); Assert.Same(command, group.Items[0]); Assert.Equal("Updated", command.Text);
        Assert.Same(selected, ribbon.SelectedTab); Assert.Same(file, ribbon.FileMenu); Assert.False(file.Visible);
        Assert.False(contextual.Visible); Assert.Equal(Color.DarkCyan, contextual.ContextualColor);
        Assert.False(RibbonDesignCommitter.Apply(ribbon, host, RibbonDesignCommitter.Read(ribbon, host))); Assert.Equal(1, host.Transactions);
    });

    [Theory]
    [InlineData("unknown")] [InlineData("custom-change")] [InlineData("selection-change")]
    public void Invalid_or_stale_theme_drafts_do_not_start_a_transaction(string kind) => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        var draft = RibbonDesignCommitter.Read(ribbon, host);
        if (kind == "unknown") draft.BuiltInTheme = "Dark";
        if (kind == "custom-change") ribbon.Theme = ribbon.Theme with { Accent = Color.DarkMagenta };
        if (kind == "selection-change") ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Light;
        Assert.Throws<ArgumentException>(() => RibbonDesignCommitter.Apply(ribbon, host, draft)); Assert.Equal(0, host.Transactions);
    });

    [Theory] [InlineData(RibbonBuiltInTheme.Office2024Light)] [InlineData(RibbonBuiltInTheme.Office2019Light)] [InlineData(RibbonBuiltInTheme.Office2010Blue)] [InlineData(RibbonBuiltInTheme.Office2007Blue)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonBuiltInTheme.WindowsXpLunaBlue)]
    public void Framework_undo_redo_restores_the_custom_theme_and_noop_accept_creates_no_unit(RibbonBuiltInTheme selectedTheme) => FoundationTests.Sta(() =>
    {
        using var surface = new DesignSurface(typeof(Form)); var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        var ribbon = (RibbonControl)host.CreateComponent(typeof(RibbonControl), "ribbon");
        var custom = ribbon.Theme with { Background = Color.Beige }; ribbon.Theme = custom;
        ((IServiceContainer)surface.GetService(typeof(IServiceContainer))!).AddService(typeof(ComponentSerializationService), new CodeDomComponentSerializationService(host));
        using var undo = new UndoRecorder(host);
        var draft = RibbonDesignCommitter.Read(ribbon, host); draft.BuiltInTheme = selectedTheme.ToString();
        Assert.True(RibbonDesignCommitter.Apply(ribbon, host, draft)); Assert.Equal(1, undo.Count);
        undo.Toggle(0); Assert.Null(ribbon.BuiltInTheme); Assert.Same(custom, ribbon.Theme);
        undo.Toggle(0); Assert.Equal(selectedTheme, ribbon.BuiltInTheme);
        Assert.Same(selectedTheme switch
        {
            RibbonBuiltInTheme.Office2007Blue => RibbonThemes.Office2007Blue,
            RibbonBuiltInTheme.Office2010Blue => RibbonThemes.Office2010Blue,
            RibbonBuiltInTheme.Office2019Light => RibbonThemes.Office2019Light,
            RibbonBuiltInTheme.Office2024Flat => RibbonThemes.Office2024Flat,
            RibbonBuiltInTheme.Office2021Light => RibbonThemes.Office2021Light,
            RibbonBuiltInTheme.WindowsXpLunaBlue => RibbonThemes.WindowsXpLunaBlue,
            _ => RibbonThemes.Office2024Light
        }, ribbon.Theme);
        Assert.False(RibbonDesignCommitter.Apply(ribbon, host, RibbonDesignCommitter.Read(ribbon, host))); Assert.Equal(1, undo.Count);
        draft = RibbonDesignCommitter.Read(ribbon, host); draft.BuiltInTheme = ""; RibbonDesignCommitter.Apply(ribbon, host, draft);
        Assert.Same(custom, ribbon.Theme); Assert.Equal(2, undo.Count);
    });

    [Theory]
    [InlineData(null, false)] [InlineData(RibbonBuiltInTheme.Office2024Light, false)]
    [InlineData(null, true)] [InlineData(RibbonBuiltInTheme.Office2024Light, true)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat, true)]
    [InlineData(RibbonBuiltInTheme.Office2019Light, true)]
    [InlineData(RibbonBuiltInTheme.Office2021Light, true)]
    [InlineData(RibbonBuiltInTheme.WindowsXpLunaBlue, true)]
    [InlineData(RibbonBuiltInTheme.Office2013Light, true)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue, true)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue, true)]
    public void Both_previews_use_the_draft_palette_without_commands_or_native_page_paint(RibbonBuiltInTheme? builtIn, bool dark) => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        using var body = new PaintCounter(); var page = new RibbonBackstagePageItem { Text = "Info", Content = body };
        ribbon.Backstage.Items.Add(page); ribbon.Backstage.FooterItems.Add(new RibbonMenuSeparatorItem());
        ribbon.Backstage.FooterItems.Add(new RibbonButtonItem { Text = "Exit" });
        ribbon.Theme = ribbon.Theme with { Background = Color.Beige, BackstageNavigationBackground = Color.Pink,
            TipAppearance = new() { ScreenTipTitleBold = false, KeyTipInset = 2, KeyTipBorderWidth = 3, BackstageKeyTipRightClearance = 20 } };
        var renderer = new PaletteRecorder(); ribbon.Renderer = renderer;
        ribbon.DarkMode = dark;
        var expected = builtIn is { } family ? RibbonThemes.GetPalette(family, dark) : ribbon.Theme;
        int clicks = 0, selections = 0; ((RibbonButtonItem)ribbon.Tabs[0].Groups[0].Items[0]).Click += (_, _) => clicks++;
        ribbon.SelectedTabChanged += (_, _) => selections++;
        var draft = RibbonDesignCommitter.Read(ribbon, host); var before = draft.Revision;
        draft.BuiltInTheme = builtIn?.ToString() ?? "";
        var result = RibbonThemePreviewRenderer.Render(ribbon, host, draft);
        if (Environment.GetEnvironmentVariable("RIBBONKIT_THEME_CAPTURE") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            string scope = builtIn switch
            {
                RibbonBuiltInTheme.Office2019Light => "2019-dark",
                RibbonBuiltInTheme.Office2021Light => "2021-dark",
                RibbonBuiltInTheme.WindowsXpLunaBlue => "luna",
                RibbonBuiltInTheme.Office2024Flat => "flat-dark",
                null => "application",
                _ => "built-in"
            };
            File.WriteAllBytes(Path.Combine(directory, scope + "-ribbon.png"), Convert.FromBase64String(result.RibbonPng));
            File.WriteAllBytes(Path.Combine(directory, scope + "-backstage.png"), Convert.FromBase64String(result.BackstagePng));
        }
        Assert.Same(expected, renderer.RibbonTheme); Assert.Same(expected, renderer.BackstageTheme);
        foreach (string png in new[] { result.RibbonPng, result.BackstagePng })
        { using var stream = new MemoryStream(Convert.FromBase64String(png)); using var image = Image.FromStream(stream); Assert.True(image.Width >= 640); }
        Assert.Equal(before, RibbonDesignCommitter.Read(ribbon, host).Revision); Assert.Null(ribbon.BuiltInTheme);
        Assert.Null(body.Parent); Assert.Equal(0, body.Paints); Assert.Equal(0, clicks); Assert.Equal(0, selections);
        Assert.Equal(0, host.Transactions); Assert.False(ribbon.IsBackstageOpen); Assert.False(ribbon.FileMenu.Visible);
    });

    [Theory]
    [InlineData(1f)] [InlineData(1.25f)] [InlineData(1.5f)] [InlineData(2f)]
    public void Root_theme_actions_fit_at_small_and_large_synthetic_scales(float scale) => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        using var dialog = new RibbonEditorDialog(RibbonDesignCommitter.Read(ribbon, host), _ => null, draft => RibbonThemePreviewRenderer.Render(ribbon, host, draft));
        _ = dialog.Handle; dialog.Scale(new SizeF(scale, scale));
        foreach (var logical in new[] { new Size(780, 520), new Size(1100, 760) })
        {
            dialog.ClientSize = new((int)(logical.Width * scale), (int)(logical.Height * scale)); Layout(dialog);
            var group = dialog.Controls.Find("RibbonTheme", true).Single();
            var choice = dialog.Controls.Find("BuiltInTheme", true).Single(); var button = dialog.Controls.Find("PreviewTheme", true).Single();
            var animation = dialog.Controls.Find("AnimationLevel", true).Single();
            var contentStyle = dialog.Controls.Find("TabContentAnimation", true).Single();
            Assert.True(group.Height > 60 * scale); Assert.True(button.Enabled);
            Assert.True(choice.Width >= 250 * scale); Assert.True(button.Bottom <= button.Parent!.ClientSize.Height);
            Assert.True(button.Right <= button.Parent.ClientSize.Width); Assert.True(button.Top >= choice.Bottom);
            Assert.True(animation.Top >= choice.Bottom); Assert.True(animation.Bottom <= button.Top); Assert.True(animation.Width >= 250 * scale);
            Assert.True(contentStyle.Top >= animation.Bottom); Assert.True(contentStyle.Bottom <= button.Top); Assert.True(contentStyle.Width >= 250 * scale);
            var backdrop = (ComboBox)dialog.Controls.Find("Backdrop", true).Single();
            var windowRow = Assert.IsType<TableLayoutPanel>(backdrop.Parent);
            Assert.Same(contentStyle.Parent, windowRow.Parent);
            Assert.True(windowRow.Top >= contentStyle.Bottom);
            Assert.True(backdrop.Width >= 250 * scale);
            var transparent = dialog.Controls.Find("TransparentBackstage", true).Single();
            Assert.True(transparent.Top >= windowRow.Bottom); Assert.True(transparent.Bottom <= button.Top); Assert.True(transparent.Right <= transparent.Parent!.ClientSize.Width);
        }
        if (scale == 1 && Environment.GetEnvironmentVariable("RIBBONKIT_THEME_CAPTURE") is { Length: > 0 } directory)
        {
            dialog.Show(); Application.DoEvents();
            Directory.CreateDirectory(directory); using var pixels = new Bitmap(dialog.Width, dialog.Height);
            dialog.DrawToBitmap(pixels, new(Point.Empty, pixels.Size)); pixels.Save(Path.Combine(directory, "ribbon-root-editor.png"));
            dialog.Hide();
        }
    });

    [Fact]
    public void Preview_window_contains_both_inert_scrollable_presentations() => FoundationTests.Sta(() =>
    {
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        using var editor = new RibbonEditorDialog(RibbonDesignCommitter.Read(ribbon, host), _ => null, draft => RibbonThemePreviewRenderer.Render(ribbon, host, draft));
        using var preview = editor.CreateThemePreview();
        var tabs = Assert.IsType<TabControl>(preview.Controls.Find("ThemePreviewTabs", true).Single());
        Assert.Equal(new[] { "Ribbon", "Backstage" }, tabs.TabPages.Cast<TabPage>().Select(page => page.Text));
        Assert.All(tabs.TabPages.Cast<TabPage>(), page => { Assert.True(page.AutoScroll); Assert.IsType<PictureBox>(Assert.Single(page.Controls.Cast<Control>())); });
        var direction = Assert.IsType<CheckBox>(preview.Controls.Find("ThemePreviewRtl", true).Single());
        var picture = Assert.IsType<PictureBox>(tabs.TabPages[0].Controls[0]);
        var initialImage = picture.Image;
        direction.Checked = true;
        Assert.NotSame(initialImage, picture.Image);
        Assert.False(ribbon.IsRtl);
        if (Environment.GetEnvironmentVariable("RIBBONKIT_THEME_CAPTURE") is { Length: > 0 } directory)
        {
            preview.Show(); Application.DoEvents();
            for (int index = 0; index < tabs.TabPages.Count; index++)
            {
                tabs.SelectedIndex = index; Application.DoEvents();
                using var pixels = new Bitmap(preview.Width, preview.Height); preview.DrawToBitmap(pixels, new(Point.Empty, pixels.Size));
                pixels.Save(Path.Combine(directory, "preview-window-" + index + ".png"));
            }
        }
        Assert.Equal(0, host.Transactions);
    });

    [Theory] [InlineData(RibbonBuiltInTheme.Office2024Light)] [InlineData(RibbonBuiltInTheme.Office2019Light)]
    public void Theme_preview_never_initializes_declared_hidden_or_disabled_native_pages(RibbonBuiltInTheme selectedTheme) => FoundationTests.Sta(() =>
    {
        NeverCreateContent.InstancesCreated = 0;
        using var host = new DesignerAuthoringTests.Host(); using var ribbon = DesignerAuthoringTests.MakeRibbon(host);
        ribbon.Site = new DesignSite(ribbon.Site!);
        ribbon.BeginInit();
        ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Hidden", Visible = false, ContentType = typeof(NeverCreateContent) });
        ribbon.Backstage.FooterItems.Add(new RibbonBackstagePageItem { Text = "Disabled", Enabled = false, ContentType = typeof(NeverCreateContent) });
        ribbon.EndInit();
        var draft = RibbonDesignCommitter.Read(ribbon, host); draft.BuiltInTheme = selectedTheme.ToString();
        RibbonThemePreviewRenderer.Render(ribbon, host, draft);
        Assert.Equal(0, NeverCreateContent.InstancesCreated); Assert.All(ribbon.Backstage.NavigationItems.OfType<RibbonBackstagePageItem>(), page => Assert.Null(page.Content));
        Assert.Equal(0, host.Transactions);
    });

    private static void Layout(Control control)
    { control.PerformLayout(); foreach (Control child in control.Controls) Layout(child); control.PerformLayout(); }

    [Theory]
    [InlineData(RibbonBuiltInTheme.Office2024Light)]
    [InlineData(RibbonBuiltInTheme.Office2024Flat)]
    [InlineData(RibbonBuiltInTheme.Office2019Light)]
    [InlineData(RibbonBuiltInTheme.Office2021Light)]
    [InlineData(RibbonBuiltInTheme.WindowsXpLunaBlue)]
    [InlineData(RibbonBuiltInTheme.Office2013Light)]
    [InlineData(RibbonBuiltInTheme.Office2010Blue)]
    [InlineData(RibbonBuiltInTheme.Office2007Blue)]
    public void CodeDom_writes_dark_mode_as_a_boolean_and_keeps_the_builtin_identity(RibbonBuiltInTheme family) => FoundationTests.Sta(() =>
    {
        using var ribbon = new RibbonControl { BuiltInTheme = family };
        Assert.Empty(Serialize(ribbon, nameof(RibbonControl.DarkMode)).OfType<CodeAssignStatement>());
        ribbon.DarkMode = true;
        var setting = Assert.Single(Serialize(ribbon, nameof(RibbonControl.DarkMode)).OfType<CodeAssignStatement>());
        Assert.Equal(nameof(RibbonControl.DarkMode), Assert.IsType<CodePropertyReferenceExpression>(setting.Left).PropertyName);
        Assert.Equal(true, Assert.IsType<CodePrimitiveExpression>(setting.Right).Value);
        var theme = Assert.Single(Serialize(ribbon).OfType<CodeAssignStatement>());
        Assert.Equal(family.ToString(), Assert.IsType<CodeFieldReferenceExpression>(theme.Right).FieldName);
    });

    [Fact]
    public void Accent_and_caption_are_detached_previewed_committed_and_undone_together() => FoundationTests.Sta(() =>
    {
        using var surface = new DesignSurface(typeof(RibbonForm));
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        var form = (RibbonForm)host.RootComponent;
        var ribbon = (RibbonControl)host.CreateComponent(typeof(RibbonControl), "ribbon");
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        var recorder = new PaletteRecorder();
        ribbon.Renderer = recorder;
        ((IServiceContainer)surface.GetService(typeof(IServiceContainer))!).AddService(typeof(ComponentSerializationService), new CodeDomComponentSerializationService(host));
        using var undo = new UndoRecorder(host);
        RibbonDesignSnapshot Read() => RibbonDesignSnapshot.Deserialize(RibbonDesignCommitter.Read(ribbon, host).Serialize());
        var draft = Read();
        using var editor = new RibbonEditorDialog(draft, _ => null);
        editor.Show(); Application.DoEvents();
        var tree = (TreeView)editor.Controls.Find("StructureTree", true).Single();
        tree.SelectedNode = tree.Nodes[0];
        var root = ((PropertyGrid)editor.Controls.Find("ComponentProperties", true).Single()).SelectedObject!;
        var properties = TypeDescriptor.GetProperties(root);
        var accent = properties["AccentColor"]!;
        Assert.Equal(Color.Empty, accent.GetValue(root));
        accent.SetValue(root, Color.Teal);
        properties["IsTitleBarAccented"]!.SetValue(root, true);
        RibbonThemePreviewRenderer.Render(ribbon, host, draft);
        Assert.Equal(Color.Teal, recorder.RibbonTheme!.Accent);
        Assert.Equal(Color.Teal, recorder.RibbonTheme.TitleBarBackground);
        Assert.True(ribbon.AccentColor.IsEmpty);
        Assert.False(ribbon.IsTitleBarAccented);
        Assert.True(RibbonDesignCommitter.Apply(ribbon, host, RibbonDesignSnapshot.Deserialize(draft.Serialize())));
        Assert.Equal(1, undo.Count);
        Assert.Equal(Color.Teal, form.CaptionColor(ribbon.Theme, false));
        Assert.True(form.TitleBarColor.IsEmpty);
        var reopened = Read();
        Assert.Equal("Teal", reopened.AccentColor);
        Assert.True(reopened.IsTitleBarAccented);
        Assert.False(RibbonDesignCommitter.Apply(ribbon, host, reopened));
        reopened.AccentColor = "Transparent";
        Assert.Throws<ArgumentException>(() => RibbonDesignCommitter.Apply(ribbon, host, reopened));
        Assert.Equal(Color.Teal, ribbon.AccentColor);
        undo.Toggle(0);
        Assert.True(ribbon.AccentColor.IsEmpty);
        Assert.False(ribbon.IsTitleBarAccented);
        undo.Toggle(0);
        Assert.Equal(Color.Teal, ribbon.AccentColor);
        Assert.True(ribbon.IsTitleBarAccented);
        accent.ResetValue(root);
        Assert.Equal("", draft.AccentColor);
    });

    [Fact]
    public void Authored_colors_serialize_reset_and_adapt_without_overwriting_form_or_palette() => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { TitleBarColor = Color.Beige };
        using var ribbon = new RibbonControl();
        form.Controls.Add(ribbon); form.Ribbon = ribbon;
        var original = ribbon.Theme with { Accent = Color.Orange };
        ribbon.Theme = original;
        ribbon.AccentColor = Color.FromArgb(31, 95, 122);
        ribbon.IsTitleBarAccented = true;
        Assert.Throws<ArgumentException>(() => ribbon.AccentColor = Color.Transparent);
        Assert.Equal(Color.Beige, form.CaptionColor(ribbon.Theme, false));
        Assert.Equal(Color.Black, form.CaptionTheme(ribbon.Theme, false).Foreground);
        form.TitleBarColor = Color.Empty;
        Assert.Equal(ribbon.AccentColor, form.CaptionColor(ribbon.Theme, false));
        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2019Light;
        ribbon.DarkMode = true;
        Assert.Equal(RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2019Light, true, ribbon.AccentColor).Accent, ribbon.Theme.Accent);
        Assert.Equal(ribbon.AccentColor, ribbon.Theme.TitleBarBackground);
        foreach (var family in new[] { RibbonBuiltInTheme.Office2007Blue, RibbonBuiltInTheme.Office2010Blue })
        {
            ribbon.BuiltInTheme = family;
            Assert.NotNull(ribbon.Theme.TitleBarBackgroundFill);
        }
        foreach (var name in new[] { nameof(ribbon.AccentColor), nameof(ribbon.IsTitleBarAccented) })
        {
            Assert.Single(Serialize(ribbon, name).OfType<CodeAssignStatement>());
            TypeDescriptor.GetProperties(ribbon)[name]!.ResetValue(ribbon);
            Assert.Empty(Serialize(ribbon, name).OfType<CodeAssignStatement>());
        }
        ribbon.BuiltInTheme = null;
        Assert.Same(original, ribbon.Theme);
    });

    private static CodeStatement[] Serialize(RibbonControl ribbon, string property = nameof(RibbonControl.BuiltInTheme))
    {
        var serialization = new DesignerSerializationManager(); using var session = serialization.CreateSession();
        var manager = (IDesignerSerializationManager)serialization; manager.SetName(ribbon, "ribbon");
        var serializer = (CodeDomSerializer)manager.GetSerializer(typeof(RibbonControl), typeof(CodeDomSerializer))!;
        var statements = serializer.SerializeMember(manager, ribbon, TypeDescriptor.GetProperties(ribbon)[property]!);
        Assert.Empty(serialization.Errors.Cast<object>()); return statements.Cast<CodeStatement>().ToArray();
    }
    private sealed class UndoRecorder(IServiceProvider services) : UndoEngine(services)
    {
        private readonly List<UndoUnit> _units = [];
        internal int Count => _units.Count;
        internal void Toggle(int index) => _units[index].Undo();
        protected override void AddUndoUnit(UndoUnit unit) => _units.Add(unit);
    }
    private sealed class PaintCounter : UserControl
    {
        internal int Paints;
        protected override void OnPaint(PaintEventArgs e) { Paints++; base.OnPaint(e); }
    }
    public sealed class NeverCreateContent : UserControl
    {
        internal static int InstancesCreated;
        public NeverCreateContent() => InstancesCreated++;
    }
    private sealed class DesignSite(ISite original) : ISite
    {
        public IComponent Component => original.Component; public IContainer? Container => original.Container;
        public bool DesignMode => true; public string? Name { get => original.Name; set => original.Name = value; }
        public object? GetService(Type serviceType) => original.GetService(serviceType);
    }
    private sealed class PaletteRecorder : RibbonOffice2024Renderer
    {
        internal RibbonTheme? RibbonTheme, BackstageTheme;
        public override void DrawSurface(RibbonPaintContext context, bool popup) { RibbonTheme = context.Theme; base.DrawSurface(context, popup); }
        public override void DrawBackstageBackground(RibbonPaintContext context, int navigationWidth) { BackstageTheme = context.Theme; base.DrawBackstageBackground(context, navigationWidth); }
    }
}
