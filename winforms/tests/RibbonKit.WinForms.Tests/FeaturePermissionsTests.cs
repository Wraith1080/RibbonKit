using System.ComponentModel;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class FeaturePermissionsTests
{
    private const string AppId = "feature-permissions";

    [Fact]
    public void Permissions_are_independent_default_true_and_designer_bindable() => FoundationTests.Sta(() =>
    {
        using var fixture = new Fixture();
        using var another = new RibbonControl();
        string[] names = [nameof(RibbonControl.IsSimplifiedRibbonEnabled), nameof(RibbonControl.CanUserCustomizeRibbon), nameof(RibbonControl.CanUserCustomizeQuickAccess),
            nameof(RibbonControl.CanUserRepositionQuickAccess), nameof(RibbonControl.CanUserToggleQuickAccessVisibility),
            nameof(RibbonControl.CanUserMinimizeRibbon), nameof(RibbonControl.CanUserChangeLayoutMode), nameof(RibbonControl.CanUserChangeDensity)];
        var properties = TypeDescriptor.GetProperties(fixture.Ribbon);
        foreach (string name in names)
        {
            var property = properties[name]!;
            Assert.True((bool)property.GetValue(fixture.Ribbon)!);
            Assert.Equal(true, ((DefaultValueAttribute)property.Attributes[typeof(DefaultValueAttribute)]!).Value);
            Assert.True(((BindableAttribute)property.Attributes[typeof(BindableAttribute)]!).Bindable);
            Assert.False(property.ShouldSerializeValue(fixture.Ribbon));
            int changes = 0;
            EventHandler handler = (_, _) => changes++;
            property.AddValueChanged(fixture.Ribbon, handler);
            property.SetValue(fixture.Ribbon, false);
            Assert.Equal(1, changes);
            Assert.True((bool)property.GetValue(another)!);
            Assert.All(names.Where(other => other != name), other => Assert.True((bool)properties[other]!.GetValue(fixture.Ribbon)!));
            property.ResetValue(fixture.Ribbon);
            property.RemoveValueChanged(fixture.Ribbon, handler);
        }
    });

    [Fact]
    public void Unavailable_simplified_layout_retains_the_latest_host_request_and_blocks_stale_menu_actions() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        var ribbon = f.Ribbon;
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        using var stale = ribbon.CreateCustomizationMenu(f.Second);
        var choices = stale.Items.OfType<RibbonButtonItem>().Where(item => item.Id is "ToggleSimplifiedRibbon" or "ToggleSimplifiedPin").ToArray();
        Assert.Equal(2, choices.Length);
        int changes = 0;
        ribbon.LayoutModeChanged += (_, _) => changes++;

        ribbon.IsSimplifiedRibbonEnabled = false;
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);
        Assert.Equal(1, changes);
        using var menu = ribbon.CreateCustomizationMenu(f.Second);
        Assert.DoesNotContain(menu.Items, item => item.Id is "ToggleSimplifiedRibbon" or "ToggleSimplifiedPin");
        foreach (var choice in choices) choice.PerformClick();
        Assert.Empty(ribbon.Simplified.Preferences.Tabs);
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);

        ribbon.CanUserChangeLayoutMode = false;
        ribbon.IsSimplifiedRibbonEnabled = true;
        Assert.Equal(RibbonLayoutMode.Simplified, ribbon.LayoutMode);
        ribbon.IsSimplifiedRibbonEnabled = false;
        ribbon.LayoutMode = RibbonLayoutMode.Classic;
        ribbon.IsSimplifiedRibbonEnabled = true;
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);
        Assert.Equal(3, changes);

        ribbon.IsSimplifiedRibbonEnabled = false;
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);
        ribbon.IsSimplifiedRibbonEnabled = true;
        Assert.Equal(RibbonLayoutMode.Simplified, ribbon.LayoutMode);
        Assert.Equal(4, changes);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Disabling_simplified_closes_nested_popups_and_returns_focus_to_a_usable_target(bool minimized) => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        using var host = new Form { Size = new(900, 600), ShowInTaskbar = false };
        var ribbon = f.Ribbon;
        host.Controls.Add(ribbon);
        host.Show();
        Application.DoEvents();
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        ribbon.IsMinimized = minimized;
        if (minimized) ribbon.Activate(ribbon.Snapshot.Targets.Single(t => t.Element == f.Tab));
        var body = ribbon.Popups.Top;
        ribbon.Activate((body?.Targets ?? ribbon.Snapshot.Targets).Single(t => t.Element == ribbon.Simplified.More), body);
        var more = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        var group = Assert.IsType<RibbonQuickAccessGroupReference>(Assert.Single(more.Targets, t => t.Element is RibbonQuickAccessGroupReference).Element);
        ribbon.Activate(more.Targets.Single(t => t.Element == group), more);
        var flyout = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        Assert.Same(f.First.Parent, flyout.GroupSource);
        flyout.FocusElement(f.First);

        ribbon.IsSimplifiedRibbonEnabled = false;
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);
        Assert.Equal(minimized, ribbon.IsMinimized);
        Assert.False(ribbon.Popups.HasOpen);
        Assert.True(group.IsDisposed);
        Assert.Same(minimized ? (RibbonElement)f.Tab : f.First, ribbon.FocusedElement);
        Assert.Same(f.Reference, Assert.Single(ribbon.QuickAccessItems));

        ribbon.IsSimplifiedRibbonEnabled = true;
        Assert.Equal(RibbonLayoutMode.Simplified, ribbon.LayoutMode);
        Assert.False(ribbon.Popups.HasOpen);
    });

    [Fact]
    public void Capability_preserves_simplified_drafts_and_host_restore_while_classic_import_skips_them() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        var ribbon = f.Ribbon;
        string json = f.Profile();
        var profile = RibbonCustomizationSerializer.Deserialize(json, AppId);
        profile.Simplified!.Tabs.Add(new() { TabId = f.Tab.Id, Commands = [new() { CommandId = f.Second.Id }] });
        json = RibbonCustomizationSerializer.Serialize(profile);
        using var simplified = ribbon.CommandCatalog.BeginUserCustomization(AppId, RibbonCustomizationTarget.Simplified);
        simplified.ImportJson(json);
        ribbon.IsSimplifiedRibbonEnabled = false;
        Assert.False(simplified.Apply());
        Assert.Equal(f.Second.Id, Assert.Single(Assert.Single(simplified.Draft.Simplified!.Tabs).Commands).CommandId);

        using var classic = ribbon.CommandCatalog.BeginUserCustomization(AppId, RibbonCustomizationTarget.Ribbon);
        classic.ImportJson(json);
        Assert.True(classic.Apply());
        Assert.Equal("Imported", f.Tab.DisplayText);
        Assert.Empty(ribbon.Simplified.Preferences.Tabs);

        using var hostRestore = ribbon.CommandCatalog.BeginCustomization(AppId);
        hostRestore.ImportJson(json);
        Assert.True(hostRestore.Apply());
        Assert.Equal(f.Second.Id, Assert.Single(Assert.Single(ribbon.Simplified.Preferences.Tabs).Commands).CommandId);
        Assert.Equal(RibbonLayoutMode.Classic, ribbon.LayoutMode);
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        ribbon.IsSimplifiedRibbonEnabled = true;
        Assert.Contains(ribbon.Snapshot.Targets, t => ReferenceEquals(t.Element, f.Second));
    });

    [Fact]
    public void Menus_hide_locked_actions_and_stale_buttons_cannot_apply_them() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        var ribbon = f.Ribbon;
        ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        using var stale = ribbon.CreateCustomizationMenu(f.Second);
        using var staleQat = ribbon.CreateCustomizationMenu(f.Reference);
        ribbon.CanUserCustomizeRibbon = false;
        ribbon.CanUserCustomizeQuickAccess = false;
        ribbon.CanUserRepositionQuickAccess = false;
        ribbon.CanUserToggleQuickAccessVisibility = false;
        ribbon.CanUserChangeLayoutMode = false;
        foreach (var button in stale.Items.Concat(staleQat.Items).OfType<RibbonButtonItem>()) button.PerformClick();
        Assert.Same(f.Reference, Assert.Single(ribbon.QuickAccessItems));
        Assert.Equal(RibbonQuickAccessPosition.TabRow, ribbon.QuickAccessPosition);
        Assert.True(ribbon.QuickAccessVisible);
        Assert.Equal(RibbonLayoutMode.Simplified, ribbon.LayoutMode);
        Assert.Empty(ribbon.Simplified.Preferences.Tabs);
        Assert.Equal(DialogResult.None, ribbon.ShowRibbonCustomization());
        Assert.Equal(DialogResult.None, ribbon.ShowQuickAccessCustomization());
        Assert.False(ribbon.ProcessCustomizationKey(Keys.Apps));
        Assert.False(ribbon.ProcessCustomizationKey(Keys.Shift | Keys.F10));

        ribbon.CanUserToggleQuickAccessVisibility = true;
        using var visibility = ribbon.CreateCustomizationMenu(f.Reference);
        var hide = Assert.IsType<RibbonButtonItem>(Assert.Single(visibility.Items));
        Assert.Equal("ToggleQuickAccess", hide.Id);
        hide.PerformClick();
        Assert.False(ribbon.QuickAccessVisible);
        ribbon.CanUserCustomizeQuickAccess = true;
        using var add = ribbon.CreateCustomizationMenu(f.Second);
        add.Items.OfType<RibbonButtonItem>().Single(item => item.Id == "AddToQuickAccess").PerformClick();
        Assert.Equal(2, ribbon.QuickAccessItems.Count);
        Assert.False(ribbon.QuickAccessVisible);
    });

    [Fact]
    public void Minimize_permission_covers_chevron_double_click_and_shortcut_while_preserving_host_state() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        var ribbon = f.Ribbon;
        var chevron = ribbon.Snapshot.Targets.Single(target => target.Kind == TargetKind.Minimize);
        ribbon.CanUserMinimizeRibbon = false;
        Assert.DoesNotContain(ribbon.Snapshot.Targets, target => target.Kind == TargetKind.Minimize);
        ribbon.Activate(chevron);
        ribbon.DoubleClickTab(f.Tab);
        Assert.False(ribbon.SendCommandKey(Keys.Control | Keys.F1));
        Assert.False(ribbon.IsMinimized);
        ribbon.IsMinimized = true;
        ribbon.Activate(chevron);
        Assert.True(ribbon.IsMinimized);
        ribbon.CanUserMinimizeRibbon = true;
        Assert.True(ribbon.SendCommandKey(Keys.Control | Keys.F1));
        Assert.False(ribbon.IsMinimized);
    });

    [Theory]
    [InlineData(RibbonLayoutMode.Classic)]
    [InlineData(RibbonLayoutMode.Simplified)]
    public void Open_dialog_hides_the_ribbon_page_and_keeps_the_draft_for_reenable(RibbonLayoutMode mode) => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        using var host = new Form { Width = 900, Height = 600 };
        host.Controls.Add(f.Ribbon);
        host.Show();
        f.Ribbon.LayoutMode = mode;
        using var dialog = new RibbonQuickAccessCustomizationForm(f.Ribbon, AppId);
        var qatPage = Assert.Single(dialog.Pages, page => page.Name == "QuickAccessOptionsPage");
        var ribbonPage = dialog.ActiveRibbonPage;
        dialog.SelectedPage = ribbonPage;
        dialog.Show(host);
        var editor = mode == RibbonLayoutMode.Classic ? (Control)dialog.RibbonEditor : dialog.SimplifiedEditor;
        var session = mode == RibbonLayoutMode.Classic ? dialog.RibbonEditor.Session : dialog.SimplifiedEditor.Session;
        session.Draft.Ribbon!.Tabs[0].Label = "Draft rename";
        var action = Find<Button>(editor, mode == RibbonLayoutMode.Classic ? "NewRibbonTab" : "SimplifiedNew");
        var apply = Find<Button>(dialog, "ApplyCustomization");
        var navigation = Find<ListBox>(dialog, "OptionsNavigation");
        Assert.True(action.Enabled);
        f.Ribbon.CanUserCustomizeRibbon = false;
        Assert.Same(qatPage, Assert.Single(dialog.Pages));
        Assert.Same(qatPage, Assert.Single(navigation.Items.Cast<RibbonOptionsPage>()));
        Assert.Same(qatPage, dialog.SelectedPage);
        Assert.Null(ribbonPage.Parent);
        Assert.False(action.Enabled);
        Assert.True(apply.Enabled);
        Assert.False(session.Apply());
        Assert.Equal("Home", f.Tab.DisplayText);
        Assert.Equal("Draft rename", session.Draft.Ribbon.Tabs[0].Label);
        f.Ribbon.CanUserCustomizeRibbon = true;
        Assert.Same(qatPage, dialog.SelectedPage);
        Assert.Same(ribbonPage, dialog.Pages[0]);
        dialog.SelectedPage = ribbonPage;
        Assert.True(action.Enabled);
        apply.PerformClick();
        Assert.Equal("Draft rename", f.Tab.DisplayText);
        dialog.SelectedPage = qatPage;
        f.Ribbon.CanUserCustomizeQuickAccess = false;
        Assert.Same(ribbonPage, Assert.Single(dialog.Pages));
        Assert.Same(ribbonPage, dialog.SelectedPage);
        Assert.False(Find<Button>(dialog.Editor, "RemoveCommand").Enabled);
        Assert.False(Find<Button>(dialog.Editor, "ResetCustomization").Enabled);
        Assert.True(apply.Enabled);
        f.Ribbon.CanUserCustomizeRibbon = false;
        Assert.Empty(dialog.Pages);
        Assert.Null(dialog.SelectedPage);
        Assert.False(apply.Enabled);
        Find<Button>(dialog, "AcceptCustomization").PerformClick();
        Assert.Equal(DialogResult.OK, dialog.DialogResult);
        Assert.Same(f.Reference, Assert.Single(f.Ribbon.QuickAccessItems));
    });

    [Fact]
    public void Dialog_created_with_ribbon_customization_disabled_keeps_application_pages_and_tracks_the_active_layout() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        f.Ribbon.CanUserCustomizeRibbon = false;
        using var dialog = new RibbonQuickAccessCustomizationForm(f.Ribbon, AppId);
        var qatPage = Assert.Single(dialog.Pages);
        var applicationPage = new RibbonOptionsPage { Text = "Feature availability" };
        dialog.Pages.Insert(0, applicationPage);
        dialog.SelectedPage = applicationPage;
        f.Ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        var navigation = Find<ListBox>(dialog, "OptionsNavigation");
        Assert.Equal(new[] { applicationPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Same(applicationPage, dialog.SelectedPage);

        f.Ribbon.CanUserCustomizeRibbon = true;
        Assert.Equal(new[] { applicationPage, dialog.ActiveRibbonPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Equal("CustomizeSimplifiedOptionsPage", dialog.Pages[1].Name);
        Assert.Same(applicationPage, dialog.SelectedPage);

        f.Ribbon.CanUserCustomizeRibbon = false;
        f.Ribbon.LayoutMode = RibbonLayoutMode.Classic;
        Assert.Equal(new[] { applicationPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        f.Ribbon.CanUserCustomizeRibbon = true;
        Assert.Equal(new[] { applicationPage, dialog.ActiveRibbonPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Equal("CustomizeRibbonOptionsPage", dialog.Pages[1].Name);
        Assert.Same(applicationPage, dialog.SelectedPage);
    });

    [Fact]
    public void Open_dialog_hides_the_quick_access_page_without_losing_its_draft_or_other_toolbar_actions() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        using var host = new Form { Width = 900, Height = 600 };
        host.Controls.Add(f.Ribbon);
        host.Show();
        using var dialog = new RibbonQuickAccessCustomizationForm(f.Ribbon, AppId);
        var qatPage = Assert.IsAssignableFrom<RibbonOptionsPage>(dialog.SelectedPage);
        var ribbonPage = dialog.ActiveRibbonPage;
        dialog.Show(host);
        var session = dialog.Editor.Session;
        session.Draft.QuickAccess.Add(new() { CommandId = f.Second.Id });
        var navigation = Find<ListBox>(dialog, "OptionsNavigation");

        f.Ribbon.CanUserCustomizeQuickAccess = false;
        Assert.Same(ribbonPage, Assert.Single(navigation.Items.Cast<RibbonOptionsPage>()));
        Assert.Same(ribbonPage, dialog.SelectedPage);
        Assert.Null(qatPage.Parent);
        Assert.False(qatPage.ApplyChanges());
        Assert.Same(f.Reference, Assert.Single(f.Ribbon.QuickAccessItems));
        using var menu = f.Ribbon.CreateCustomizationMenu(f.Reference);
        Assert.Contains(menu.Items, item => item.Id == "MoveQuickAccess");
        Assert.Contains(menu.Items, item => item.Id == "ToggleQuickAccess");

        f.Ribbon.CanUserCustomizeQuickAccess = true;
        Assert.Equal(new[] { ribbonPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Same(ribbonPage, dialog.SelectedPage);
        Assert.Equal(f.Second.Id, session.Draft.QuickAccess[1].CommandId);
        dialog.SelectedPage = qatPage;
        Find<Button>(dialog, "ApplyCustomization").PerformClick();
        Assert.Equal(2, f.Ribbon.QuickAccessItems.Count);

        session.Draft.QuickAccess.Clear();
        f.Ribbon.CanUserCustomizeQuickAccess = false;
        Find<Button>(dialog, "CancelCustomization").PerformClick();
        Assert.Equal(2, session.Draft.QuickAccess.Count);
        Assert.Equal(2, f.Ribbon.QuickAccessItems.Count);
    });

    [Fact]
    public void Quick_access_page_starts_hidden_and_restores_after_ribbon_with_application_pages_present() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        f.Ribbon.CanUserCustomizeQuickAccess = false;
        using var dialog = new RibbonQuickAccessCustomizationForm(f.Ribbon, AppId);
        var ribbonPage = Assert.Single(dialog.Pages);
        Assert.Same(ribbonPage, dialog.SelectedPage);
        var applicationPage = new RibbonOptionsPage { Text = "Feature availability" };
        dialog.Pages.Insert(0, applicationPage);
        dialog.SelectedPage = applicationPage;
        var navigation = Find<ListBox>(dialog, "OptionsNavigation");
        Assert.Equal(new[] { applicationPage, ribbonPage }, navigation.Items.Cast<RibbonOptionsPage>());

        f.Ribbon.CanUserCustomizeRibbon = false;
        Assert.Same(applicationPage, Assert.Single(navigation.Items.Cast<RibbonOptionsPage>()));
        f.Ribbon.CanUserCustomizeQuickAccess = true;
        var qatPage = Assert.Single(dialog.Pages, page => page.Name == "QuickAccessOptionsPage");
        f.Ribbon.CanUserCustomizeRibbon = true;
        Assert.Equal(new[] { applicationPage, ribbonPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Same(applicationPage, dialog.SelectedPage);

        f.Ribbon.CanUserCustomizeRibbon = false;
        f.Ribbon.CanUserCustomizeQuickAccess = false;
        f.Ribbon.CanUserCustomizeRibbon = true;
        f.Ribbon.CanUserCustomizeQuickAccess = true;
        Assert.Equal(new[] { applicationPage, ribbonPage, qatPage }, navigation.Items.Cast<RibbonOptionsPage>());
        Assert.Same(applicationPage, dialog.SelectedPage);
    });

    [Theory]
    [InlineData(RibbonCustomizationTarget.Ribbon, true, false, false)]
    [InlineData(RibbonCustomizationTarget.Simplified, false, true, false)]
    [InlineData(RibbonCustomizationTarget.Ribbon, false, false, true)]
    public void Whole_profile_import_applies_only_unlocked_qat_fields(RibbonCustomizationTarget target, bool membership, bool placement, bool visibility) =>
        FoundationTests.Sta(() =>
        {
            using var f = new Fixture();
            var ribbon = f.Ribbon;
            string json = f.Profile();
            using var session = ribbon.CommandCatalog.BeginUserCustomization(AppId, target);
            session.ImportJson(json);
            // Locks also apply to an import staged before policy changed.
            ribbon.CanUserCustomizeQuickAccess = membership;
            ribbon.CanUserRepositionQuickAccess = placement;
            ribbon.CanUserToggleQuickAccessVisibility = visibility;
            Assert.True(session.Apply());
            Assert.Equal("Imported", f.Tab.DisplayText);
            if (membership) Assert.Same(f.Second, Assert.IsType<RibbonQuickAccessReference>(Assert.Single(ribbon.QuickAccessItems)).Source);
            else Assert.Same(f.Reference, Assert.Single(ribbon.QuickAccessItems));
            Assert.Equal(placement ? RibbonQuickAccessPosition.BelowRibbon : RibbonQuickAccessPosition.TabRow, ribbon.QuickAccessPosition);
            Assert.Equal(!visibility, ribbon.QuickAccessVisible);
        });

    [Fact]
    public void Reset_and_user_import_keep_locked_membership_while_host_can_restore_all_settings() => FoundationTests.Sta(() =>
    {
        using var f = new Fixture();
        var ribbon = f.Ribbon;
        string json = f.Profile();
        using var restore = ribbon.CommandCatalog.BeginCustomization(AppId);
        ribbon.CanUserCustomizeRibbon = ribbon.CanUserCustomizeQuickAccess = ribbon.CanUserToggleQuickAccessVisibility = false;
        restore.ImportJson(json);
        Assert.True(restore.Apply());
        Assert.Equal("Imported", f.Tab.DisplayText);
        Assert.False(ribbon.QuickAccessVisible);
        var importedReference = Assert.Single(ribbon.QuickAccessItems);
        using var user = ribbon.CommandCatalog.BeginUserCustomization(AppId, RibbonCustomizationTarget.QuickAccess);
        user.Reset();
        Assert.Equal(f.Second.Id, Assert.Single(user.Draft.QuickAccess).CommandId);
        Assert.True(user.Apply());
        Assert.Same(importedReference, Assert.Single(ribbon.QuickAccessItems));
        Assert.False(ribbon.QuickAccessVisible);
        Assert.Equal(RibbonQuickAccessPosition.TabRow, ribbon.QuickAccessPosition);
    });

    private static T Find<T>(Control parent, string name) where T : Control => (T)parent.Controls.Find(name, true).Single();

    private sealed class Fixture : IDisposable
    {
        internal readonly TestRibbon Ribbon = new() { Width = 900, AnimationLevel = RibbonAnimationLevel.None, BindingContext = new() };
        internal readonly RibbonTab Tab = new() { Id = "home", Text = "Home" };
        internal readonly RibbonButtonItem First = new() { Id = "first", Text = "First" };
        internal readonly RibbonButtonItem Second = new() { Id = "second", Text = "Second" };
        internal readonly RibbonQuickAccessReference Reference;
        internal Fixture()
        {
            var group = new RibbonGroup { Id = "commands", Text = "Commands" };
            group.Items.AddRange(First, Second);
            Tab.Groups.Add(group);
            Ribbon.Tabs.Add(Tab);
            Reference = new() { Source = First };
            Ribbon.QuickAccessItems.Add(Reference);
            Ribbon.CommandCatalog.CaptureDefaults();
        }
        internal string Profile()
        {
            using var editor = Ribbon.CommandCatalog.BeginCustomization(AppId, RibbonCustomizationTarget.Simplified);
            editor.Draft.Ribbon!.Tabs[0].Label = "Imported";
            var state = RibbonCustomizationSerializer.Deserialize(editor.ExportJson(), AppId);
            state.QuickAccess = [new() { Id = "qat.imported", CommandId = Second.Id }];
            state.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
            state.QuickAccessVisible = false;
            return RibbonCustomizationSerializer.Serialize(state);
        }
        public void Dispose() => Ribbon.Dispose();
    }

    private sealed class TestRibbon : RibbonControl
    {
        internal bool SendCommandKey(Keys key) { var message = new Message(); return ProcessCmdKey(ref message, key); }
        internal void DoubleClickTab(RibbonTab tab)
        {
            var bounds = Snapshot.Targets.Single(target => target.Element == tab).VisibleBounds;
            OnMouseDown(new(MouseButtons.Left, 2, bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2, 0));
            OnMouseUp(new(MouseButtons.Left, 2, bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2, 0));
        }
    }
}
