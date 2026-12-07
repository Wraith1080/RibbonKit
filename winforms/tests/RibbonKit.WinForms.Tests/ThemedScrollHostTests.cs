using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class ThemedScrollHostTests
{
    [Theory]
    [InlineData("list", false)] [InlineData("list", true)]
    [InlineData("checked", false)]
    [InlineData("tree", true)]
    [InlineData("details", false)] [InlineData("details", true)]
    [InlineData("text", false)]
    public void Arrow_clicks_scroll_one_native_line_and_keep_selection(string kind, bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var content = CreateContent(kind, 75);
        content.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var host = new RibbonThemedScrollHost(content) { Size = new(250, 145), Theme = RibbonThemes.Office2007Blue };
        form.Controls.Add(host);
        form.Show();
        Application.DoEvents();
        var rail = host.Controls.Cast<Control>().Single(control => control != content.Parent);
        Assert.True(rail.Visible);
        var selection = Selection(content);
        var handle = content.Handle;
        int start = Position(content);

        Click(rail, 1);
        Assert.Equal(start, Position(content));
        using var image = new Bitmap(rail.Width, rail.Height);
        rail.DrawToBitmap(image, rail.ClientRectangle);
        Assert.NotEqual(image.GetPixel(rail.Width / 2, rail.Width / 2),
            image.GetPixel(rail.Width / 2, rail.Height - 1 - rail.Width / 2));
        Click(rail, rail.Height - 1);
        Assert.Equal(start + 1, Position(content));
        Click(rail, 1);
        Assert.Equal(start, Position(content));
        Assert.Equal(selection, Selection(content));
        Assert.Equal(handle, content.Handle);
    });

    [Fact]
    public void Visibility_override_follows_themes_and_cancels_a_held_arrow() => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var list = (ListBox)CreateContent("list", 75);
        using var host = new RibbonThemedScrollHost(list) { Size = new(250, 145) };
        form.Controls.Add(host);
        form.Show();
        Application.DoEvents();
        var rail = host.Controls.Cast<Control>().Single(control => control != list.Parent);
        int down = rail.Height - 1;

        Click(rail, down);
        Assert.True(list.TopIndex > 1);
        host.ScrollButtonVisibility = RibbonScrollButtonVisibility.Visible;
        int start = list.TopIndex;
        Mouse(rail, "OnMouseDown", MouseButtons.Left, down);
        Assert.Equal(start + 1, list.TopIndex);
        var deadline = Stopwatch.StartNew();
        while (list.TopIndex == start + 1 && deadline.ElapsedMilliseconds < 2000)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Assert.True(list.TopIndex > start + 1, "Holding the arrow should repeat its line scroll.");

        host.ScrollButtonVisibility = RibbonScrollButtonVisibility.Hidden;
        Assert.False(rail.Capture);
        start = list.TopIndex;
        deadline.Restart();
        while (deadline.ElapsedMilliseconds < 180)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Assert.Equal(start, list.TopIndex);

        host.Theme = RibbonThemes.Office2010Blue;
        Click(rail, down);
        Assert.True(list.TopIndex > start + 1, "An explicit Hidden setting should retain track paging in Office 2010.");
        host.ScrollButtonVisibility = RibbonScrollButtonVisibility.ThemeDefault;
        start = list.TopIndex;
        Click(rail, down);
        Assert.Equal(start + 1, list.TopIndex);
        host.Theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2010Blue, darkMode: true);
        start = list.TopIndex;
        Click(rail, down);
        Assert.Equal(start + 1, list.TopIndex);
    });

    [Theory]
    [InlineData("list", false)] [InlineData("list", true)]
    [InlineData("checked", false)] [InlineData("checked", true)]
    [InlineData("tree", false)] [InlineData("tree", true)]
    [InlineData("details", false)] [InlineData("details", true)]
    [InlineData("text", false)] [InlineData("text", true)]
    public void Companion_pages_and_drags_the_same_native_control(string kind, bool rtl) => FoundationTests.Sta(() =>
    {
        using var form = new Form { StartPosition = FormStartPosition.Manual, Location = new(-16000, -16000), ShowInTaskbar = false };
        using var content = CreateContent(kind, 75);
        content.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        using var host = new RibbonThemedScrollHost(content) { Size = new(250, 145) };
        form.Controls.Add(host);
        form.Show();
        Application.DoEvents();
        var rail = host.Controls.Cast<Control>().Single(control => control != content.Parent);
        Assert.True(rail.Visible);
        Assert.InRange(rail.Width, 1, 40);
        Assert.True(rail.Right <= content.Parent!.Left || rail.Left >= content.Parent.Right);
        if (content is ListBox or TreeView or ListView) Assert.Equal(rtl, rail.Left == 0);

        var handle = content.Handle;
        var theme = RibbonThemes.GetPalette(RibbonBuiltInTheme.Office2024Light, darkMode: true);
        RibbonContentTheming.Apply(form, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Assert.Same(theme, host.Theme);
        Assert.Equal(content is TextBox ? theme.EditorColor : RibbonContentTheming.ListBackground(theme), content.BackColor);
        Assert.Equal(theme.EditorTextColor, content.ForeColor);
        var selection = Selection(content);

        Mouse(rail, "OnMouseDown", MouseButtons.Left, rail.Height - 2);
        Mouse(rail, "OnMouseUp", MouseButtons.Left, rail.Height - 2);
        int page = Position(content);
        Assert.True(page > 0, "Clicking the track should page the native control.");
        Assert.Equal(selection, Selection(content));

        using var capture = new Bitmap(rail.Width, rail.Height);
        rail.DrawToBitmap(capture, rail.ClientRectangle);
        int thumbColor = RibbonAccentStateSettings.Wash(theme.EditorTextColor, content.BackColor, .48).Start.ToArgb();
        int thumbY = Enumerable.Range(0, rail.Height).First(y => capture.GetPixel(rail.Width / 2, y).ToArgb() == thumbColor);
        Mouse(rail, "OnMouseDown", MouseButtons.Left, thumbY + 1);
        Mouse(rail, "OnMouseMove", MouseButtons.Left, rail.Height - 1);
        Mouse(rail, "OnMouseUp", MouseButtons.Left, rail.Height - 1);
        Assert.True(Position(content) > page, "Dragging should move farther than the first page.");
        Assert.Equal(selection, Selection(content));
        Assert.Equal(handle, content.Handle);

        Populate(content, 2);
        Application.DoEvents();
        if (content is TextBox)
        {
            // A multiline edit keeps its disabled vertical gutter even when two lines fit.
            Assert.True(rail.Visible);
            rail.DrawToBitmap(capture, rail.ClientRectangle);
            Assert.All(Enumerable.Range(0, rail.Height), y => Assert.Equal(content.BackColor.ToArgb(), capture.GetPixel(rail.Width / 2, y).ToArgb()));
        }
        else Assert.False(rail.Visible);
        Populate(content, 75);
        Application.DoEvents();
        Assert.True(rail.Visible);
        Assert.Equal(handle, content.Handle);
    });

    private static Control CreateContent(string kind, int count)
    {
        Control content = kind switch
        {
            "list" => new ListBox(),
            "checked" => new CheckedListBox(),
            "tree" => new TreeView { RightToLeftLayout = true },
            "details" => new ListView { RightToLeftLayout = true, View = View.Details, ShowGroups = false },
            "text" => new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical },
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        if (content is ListView details) details.Columns.Add("Item", 130);
        Populate(content, count);
        return content;
    }

    private static void Populate(Control content, int count)
    {
        var items = Enumerable.Range(1, count).Select(index => $"Item {index}").ToArray();
        switch (content)
        {
            case ListBox list: list.Items.Clear(); list.Items.AddRange(items); list.SelectedIndex = 0; break;
            case TreeView tree: tree.Nodes.Clear(); tree.Nodes.AddRange(items.Select(text => new TreeNode(text)).ToArray()); tree.SelectedNode = tree.Nodes[0]; break;
            case ListView list: list.Items.Clear(); list.Items.AddRange(items.Select(text => new ListViewItem(text)).ToArray()); list.Items[0].Selected = true; break;
            case TextBox text: text.Lines = items; text.Select(0, 3); break;
        }
    }

    private static int Position(Control control) => control switch
    {
        ListBox list => list.TopIndex,
        TreeView tree => tree.TopNode?.Index ?? -1,
        ListView list => list.TopItem?.Index ?? -1,
        _ => (int)SendMessage(control.Handle, 0x00CE, 0, 0) // EM_GETFIRSTVISIBLELINE
    };

    private static int Selection(Control control) => control switch
    {
        ListBox list => list.SelectedIndex,
        TreeView tree => tree.SelectedNode?.Index ?? -1,
        ListView list => list.SelectedIndices.Count == 0 ? -1 : list.SelectedIndices[0],
        TextBox text => text.SelectionLength,
        _ => throw new ArgumentException(nameof(control))
    };

    private static void Click(Control control, int y)
    {
        Mouse(control, "OnMouseDown", MouseButtons.Left, y);
        Mouse(control, "OnMouseUp", MouseButtons.Left, y);
    }

    private static void Mouse(Control control, string method, MouseButtons buttons, int y)
        => typeof(Control).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(control,
            [new MouseEventArgs(buttons, 1, control.Width / 2, y, 0)]);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint hwnd, int message, nuint wParam, nint lParam);
}
