using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public sealed class ContextualTabPlacementTests
{
    [Fact]
    public void Projection_reserves_ends_and_counts_only_visible_tabs() => Sta.Run(() =>
    {
        var ribbon = new Ribbon();
        var home = new RibbonTab { Header = "Home" };
        var last = Context("Last", RibbonContextualTabPlacement.Last);
        var hidden = new RibbonTab { Header = "Hidden", Visibility = Visibility.Collapsed };
        var first = Context("First", RibbonContextualTabPlacement.First);
        var customA = Context("Custom A", RibbonContextualTabPlacement.Custom, 2);
        var customB = Context("Custom B", RibbonContextualTabPlacement.Custom, 2);
        var customEnd = Context("Custom End", RibbonContextualTabPlacement.Custom, int.MaxValue);
        var view = new RibbonTab { Header = "View", ContextualPlacement = RibbonContextualTabPlacement.First };
        RibbonTab[] authored = [home, last, hidden, first, customA, customB, customEnd, view];
        foreach (var tab in authored) ribbon.Tabs.Add(tab);

        Assert.Equal(authored, ribbon.Tabs);
        Assert.Equal(new[] { first, home, hidden, customA, customB, view, customEnd, last }, ribbon.PresentedTabs);
        hidden.Visibility = Visibility.Visible;
        Assert.Equal(new[] { first, home, customA, customB, hidden, view, customEnd, last }, ribbon.PresentedTabs);
        customA.ContextualIndex = 0;
        Assert.Equal(new[] { first, customA, customB, home, hidden, view, customEnd, last }, ribbon.PresentedTabs);
        first.IsContextual = false;
        Assert.Equal(new[] { customA, home, customB, hidden, first, view, customEnd, last }, ribbon.PresentedTabs);
        foreach (var tab in authored) tab.ContextualPlacement = RibbonContextualTabPlacement.Original;
        Assert.Equal(authored, ribbon.PresentedTabs);
        Assert.Throws<ArgumentException>(() => customA.ContextualIndex = -1);
        Assert.Throws<ArgumentException>(() => customA.ContextualPlacement = (RibbonContextualTabPlacement)9);

        ribbon.Tabs.Clear();
        first.IsContextual = true;
        first.ContextualPlacement = RibbonContextualTabPlacement.First;
        Assert.Empty(ribbon.PresentedTabs);
        ribbon.Tabs.Add(first);
        ribbon.Tabs.Add(home);
        ribbon.Tabs.Move(0, 1);
        Assert.Equal(new[] { home, first }, ribbon.Tabs);
        Assert.Equal(new[] { first, home }, ribbon.PresentedTabs);
    });

    [Theory]
    [InlineData(RibbonTheme.Office2010, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, FlowDirection.LeftToRight)]
    [InlineData(RibbonTheme.WindowsXpLunaBlue, FlowDirection.RightToLeft)]
    [InlineData(RibbonTheme.Office2024, FlowDirection.RightToLeft)]
    public void Realized_merged_tab_keeps_selection_and_marker_as_it_moves(RibbonTheme theme, FlowDirection direction) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), theme);
        var motion = RibbonAnimation.GlobalLevel;
        var ribbon = new Ribbon { FlowDirection = direction };
        var home = new RibbonTab { Header = "Home" };
        var view = new RibbonTab { Header = "View" };
        var modal = new RibbonTab { Header = "Preview", Visibility = Visibility.Collapsed, IsModal = true };
        foreach (var tab in new[] { home, view, modal }) ribbon.Tabs.Add(tab);
        var contextual = Context("Chart Design", RibbonContextualTabPlacement.First);
        var source = new RibbonMergeSource();
        source.Tabs.Add(contextual);
        var window = new Window { Content = ribbon, Width = 920, Height = 380, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false };
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            window.Show(); Layout();
            Assert.True(ribbon.Merge(source));
            Layout();
            Assert.Equal(new[] { contextual, home, view }, VisibleTabs());
            Assert.Same(home, ribbon.SelectedTab);

            ribbon.SelectedTab = contextual;
            Layout();
            AssertSelectionAndIndicator();
            contextual.ContextualPlacement = RibbonContextualTabPlacement.Last;
            Layout();
            Assert.Equal(new[] { home, view, contextual }, VisibleTabs());
            AssertSelectionAndIndicator();
            contextual.ContextualIndex = 1;
            contextual.ContextualPlacement = RibbonContextualTabPlacement.Custom;
            Layout();
            Assert.Equal(new[] { home, contextual, view }, VisibleTabs());
            AssertSelectionAndIndicator();

            Assert.True(ribbon.EnterModal(modal));
            Layout();
            Assert.Equal(new[] { modal }, VisibleTabs());
            Assert.True(ribbon.ExitModal());
            Layout();
            Assert.Equal(new[] { home, contextual, view }, VisibleTabs());
            AssertSelectionAndIndicator();

            contextual.Visibility = Visibility.Collapsed;
            Layout();
            Assert.Same(home, ribbon.SelectedTab);
            Assert.Equal(new[] { home, view }, VisibleTabs());
            Assert.True(ribbon.Unmerge(source));
            Assert.DoesNotContain(contextual, ribbon.PresentedTabs);
        }
        finally
        {
            window.Close();
            RibbonAnimation.GlobalLevel = motion;
            Sta.ResetApplication();
        }

        void Layout() { Sta.Drain(); window.UpdateLayout(); Sta.Drain(); }

        RibbonTabControl TabHost() => Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));

        RibbonTab[] VisibleTabs()
        {
            var visible = TabHost().Items.OfType<RibbonTab>().Where(tab => tab.IsVisible).ToArray();
            double sign = direction == FlowDirection.LeftToRight ? 1 : -1;
            Assert.Equal(visible, visible.OrderBy(tab => sign * tab.TransformToVisual(window)
                .TransformBounds(new Rect(tab.RenderSize)).Left));
            return visible;
        }

        void AssertSelectionAndIndicator()
        {
            var host = TabHost();
            Assert.Same(contextual, ribbon.SelectedTab);
            Assert.Same(contextual, host.SelectedItem);
            Assert.Equal(ribbon.Tabs.IndexOf(contextual), ribbon.SelectedIndex);
            if (theme is RibbonTheme.Office2010 or RibbonTheme.WindowsXpLunaBlue)
            {
                var notch = Assert.IsType<Border>(host.Template.FindName("PART_ConnectNotch", host));
                var container = Assert.IsAssignableFrom<Visual>(notch.Parent);
                var tabOrigin = contextual.TransformToVisual(container).Transform(new Point());
                var notchOrigin = notch.TransformToVisual(container).Transform(new Point());
                Assert.Equal(tabOrigin.X, notchOrigin.X, 0.75);
                Assert.Equal(contextual.ActualWidth, notch.Width, 0.75);
                return;
            }
            var marker = Assert.IsType<Rectangle>(host.Template.FindName("PART_TabMarker", host));
            var parent = Assert.IsAssignableFrom<Visual>(marker.Parent);
            var headerBounds = contextual.TransformToVisual(parent).TransformBounds(new Rect(contextual.RenderSize));
            var markerBounds = marker.TransformToVisual(parent).TransformBounds(new Rect(marker.RenderSize));
            Assert.Equal(headerBounds.Left + 10, markerBounds.Left, 0.75);
        }
    });

    private static RibbonTab Context(string name, RibbonContextualTabPlacement placement, int index = 0) =>
        new() { Header = name, IsContextual = true, ContextualPlacement = placement, ContextualIndex = index };
}
