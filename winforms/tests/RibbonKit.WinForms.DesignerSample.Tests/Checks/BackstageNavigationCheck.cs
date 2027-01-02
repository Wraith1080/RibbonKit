using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    internal void VerifyBackstageNavigation()
    {
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new(-16000, -16000); Show();
        Require(ribbon.Backstage.Items.Contains(backstageMainSeparator) &&
            ribbon.Backstage.FooterItems.Take(2).SequenceEqual(new RibbonItem[] { backstageFooterSeparator, backstageOptionsCommand }), "Generated navigation declarations");
        ribbon.IsBackstageOpen = true; Application.DoEvents();
        var options = ChildControls(this).Single(control => control is IButtonControl && control.Text == "Options");
        var info = ChildControls(this).Single(control => control is IButtonControl && control.Text == "Info");
        Require(!ReferenceEquals(options.Parent, info.Parent), "Bottom section has its own native viewport");
        Require(options.Parent!.Bottom > info.Parent!.Bottom && options.Bottom <= options.Parent.ClientSize.Height, "Bottom command visible below main viewport");
        var rules = ChildControls(this).Where(control => control.AccessibleRole == AccessibleRole.Separator).ToArray();
        Require(rules.Length == 2 && rules.All(control => !control.CanSelect && !control.TabStop), "Decorative main and bottom separators");
        var body = (BackstageInfoControl)infoPage.Content!; body.NotesEditor.Text = "Retained during resize"; body.NotesEditor.Select(1, 5);
        var handle = body.NotesEditor.Handle; var parent = body.Parent;
        ClientSize = new(900, 270); Application.DoEvents();
        var more = ChildControls(this).Single(control => control is IButtonControl && control.Text == "More…");
        var print = ChildControls(this).Single(control => control is IButtonControl && control.Text == printPage.Text);
        Require(more.Visible && info.Visible && info.Parent is ScrollableControl { AutoScroll: false } rowNavigation &&
            !rowNavigation.VerticalScroll.Visible && !print.Visible, "Short host exposes More for ordinary rows");
        ((IButtonControl)more).PerformClick();
        ribbon.Backstage.SelectedPage = printPage; Application.DoEvents();
        Require(print.Visible && print.Bottom == more.Top, "The selected Row page appears above More");
        ribbon.Backstage.SelectedPage = infoPage;
        ClientSize = new(900, 600); Application.DoEvents();
        Require(!more.Visible && !ReferenceEquals(options.Parent, info.Parent), "Restores pinned footer");
        Require(ReferenceEquals(body.Parent, parent) && body.NotesEditor.Handle == handle && body.NotesEditor.Text == "Retained during resize"
            && body.NotesEditor.SelectionStart == 1 && body.NotesEditor.SelectionLength == 5, "Native page identity, handle and selection");
        var textOnly = new RibbonButtonItem { Text = "Text-only action" };
        ribbon.Backstage.FooterItems.Insert(1, textOnly);
        ribbon.Backstage.MinimumNavigationWidth = 80;
        ribbon.Backstage.NavigationWidth = 112;
        ribbon.Backstage.NavigationItemLayout = RibbonBackstageNavigationItemLayout.IconAboveText;
        // Leave room for the Application Menu row even when Exit becomes a full square.
        int tallHeight = (int)Math.Ceiling(850 * DeviceDpi / 96d);
        ClientSize = new(900, tallHeight);
        Application.DoEvents();
        var textButton = ChildControls(this).Single(control => control is IButtonControl && control.Text == textOnly.Text);
        var exit = ChildControls(this).Single(control => control is IButtonControl && control.Text == backstageCommand1.Text);
        Require(info.Width == info.Height && options.Width == options.Height, "Icon entries are square in main and bottom navigation");
        Require(textButton.Height < textButton.Width, "An entry without artwork remains a row");
        Require(backstageCommand1.BackstageNavigationLayout == RibbonBackstageEntryLayout.Row && exit.Height < exit.Width,
            "The designer-authored Exit entry stays a row in the square rail");
        var exitHandle = exit.Handle;
        backstageCommand1.BackstageNavigationLayout = RibbonBackstageEntryLayout.IconAboveText;
        Require(exit.Width == exit.Height && exit.Handle == exitHandle, "A live square override reflows the same navigation button");
        backstageCommand1.BackstageNavigationLayout = RibbonBackstageEntryLayout.Row;
        Require(exit.Height < exit.Width, "Restoring the row override restores the short Exit entry");
        var squareRail = info.Parent!;
        int twoTileHeight = ClientSize.Height - squareRail.Parent!.Height + squareRail.Top + 2 * info.Height + textButton.Height;
        ribbon.Backstage.MinimumVisibleSquareItems = 2;
        ClientSize = new(900, twoTileHeight); Application.DoEvents();
        Require(more.Visible && info.Width == info.Height, "Two squares stay visible when More appears");
        ribbon.Backstage.MinimumVisibleSquareItems = 3; Application.DoEvents();
        Require(info.Width > info.Height, "Raising the minimum to three switches the same rail to rows");
        ribbon.Backstage.MinimumVisibleSquareItems = 2; Application.DoEvents();
        Require(more.Visible && info.Width == info.Height, "Lowering the minimum to two restores squares and More");
        ClientSize = new(900, 270); Application.DoEvents();
        Require(more.Visible && info.Visible && info.Parent is ScrollableControl { AutoScroll: false } navigation &&
            !navigation.VerticalScroll.Visible && info.Width > info.Height, "Short host condenses tiles and exposes More without a rail scrollbar");
        Require(ReferenceEquals(body.Parent, parent) && body.NotesEditor.Handle == handle, "Tile layout preserves the native page");
        Require(!print.Visible, "Print starts in More");
        ribbon.Backstage.SelectedPage = printPage; Application.DoEvents();
        Require(print.Visible && print.Bottom == more.Top, "The selected overflow page appears above More");
        ribbon.Backstage.SelectedPage = infoPage;
        ClientSize = new(900, tallHeight); Application.DoEvents();
        Require(!more.Visible && options.Visible && info.Width == info.Height, "Tall host restores square entries and the footer");
        ((IButtonControl)options).PerformClick(); Require(!ribbon.IsBackstageOpen && statusLabel.Text == "Backstage Options", "Footer command closes Backstage before application event");
    }
}
