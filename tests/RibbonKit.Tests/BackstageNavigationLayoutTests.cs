using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public sealed class BackstageNavigationLayoutTests
{
    [Theory]
    [InlineData(RibbonBackstageDesign.Modern, 200)]
    [InlineData(RibbonBackstageDesign.Classic, 220)]
    [InlineData(RibbonBackstageDesign.Classic2010, 220)]
    [InlineData(RibbonBackstageDesign.Glass2007, 210)]
    [InlineData(RibbonBackstageDesign.Classic2007, 220)]
    [InlineData(RibbonBackstageDesign.CrystalSidebar, 196)]
    public void Width_follows_design_caption_and_host_without_replacing_the_binding(RibbonBackstageDesign design, double baseline) => Sta.Run(() =>
    {
        var (host, stage) = Create(design);
        var item = new BackstageTabItem { Header = "Info", Content = new TextBlock { Text = "Content" } };
        stage.Items.Add(item);
        Layout(host, 760, 580);
        Assert.Equal(baseline, RailWidth(stage), 1);

        item.Header = new string('W', 70);
        Layout(host, 760, 580);
        Assert.Equal(320, RailWidth(stage), 1);
        item.Visibility = Visibility.Collapsed;
        Layout(host, 760, 580);
        Assert.Equal(baseline, RailWidth(stage), 1);
        item.Visibility = Visibility.Visible;

        var source = new Border { Width = 260 };
        BindingOperations.SetBinding(stage, Backstage.NavigationWidthProperty, new Binding(nameof(Border.Width)) { Source = source });
        Layout(host, 760, 580);
        Assert.Equal(260, RailWidth(stage), 1);
        stage.FlowDirection = FlowDirection.RightToLeft;
        Layout(host, 240, 580);
        Assert.InRange(RailWidth(stage), 1, 120);
        Assert.Equal(260, stage.NavigationWidth);
        Layout(host, 760, 580);
        Assert.Equal(260, RailWidth(stage), 1);
        Assert.True(BindingOperations.IsDataBound(stage, Backstage.NavigationWidthProperty));

        stage.MaximumNavigationWidth = 200;
        stage.MinimumNavigationWidth = 240;
        Layout(host, 760, 580);
        Assert.Equal(240, RailWidth(stage), 1);
    });

    [Theory]
    [InlineData(RibbonBackstageDesign.Modern)]
    [InlineData(RibbonBackstageDesign.CrystalSidebar)]
    public void Tiles_fall_back_to_rows_and_selected_overflow_page_returns_above_more(RibbonBackstageDesign design) => Sta.Run(() =>
    {
        var (host, stage) = Create(design);
        stage.NavigationItemLayout = BackstageNavigationItemLayout.IconAboveText;
        stage.NavigationWidth = 160;
        var icon = new DrawingImage(new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new Rect(0, 0, 16, 16))));
        var items = Enumerable.Range(1, 6).Select(index => new BackstageTabItem
        {
            Header = $"Page {index}", Icon = icon, Content = new TextBlock { Text = $"Content {index}" },
        }).ToArray();
        foreach (var item in items) stage.Items.Add(item);
        items[1].NavigationLayout = BackstageNavigationEntryLayout.Row;
        items[1].Icon = null;
        items[4].NavigationLayout = BackstageNavigationEntryLayout.IconAboveText;
        items[4].Icon = null;
        items[5].Placement = BackstageItemPlacement.Bottom;
        Layout(host, 760, 640);
        var more = Assert.IsType<BackstageMoreButton>(stage.Template.FindName("PART_NavigationMore", stage));
        Assert.Equal(Visibility.Visible, more.Visibility);
        Assert.True(BackstageNavigationChrome.GetIsSquare(items[0]));
        string iconPart = design == RibbonBackstageDesign.CrystalSidebar ? "NavIcon" : "NavIconHost";
        var artwork = Assert.IsAssignableFrom<FrameworkElement>(items[0].Template.FindName(iconPart, items[0]));
        double narrowIconSize = Math.Round(items[0].ActualWidth * 0.28);
        Assert.Equal(narrowIconSize, artwork.ActualWidth, 1);
        Assert.Equal(narrowIconSize, artwork.ActualHeight, 1);
        if (design == RibbonBackstageDesign.Modern)
        {
            var marker = Assert.IsType<System.Windows.Shapes.Rectangle>(items[0].Template.FindName("SelBar", items[0]));
            Assert.Equal(5, marker.Width);
            Assert.Equal(45, marker.Height);
        }
        Assert.False(BackstageNavigationChrome.GetIsSquare(items[1]));
        var row = Assert.IsType<StackPanel>(items[1].Template.FindName("NavText", items[1]));
        Assert.Equal(HorizontalAlignment.Center, row.HorizontalAlignment);
        Assert.Equal(items[1].ActualWidth / 2, row.TranslatePoint(new Point(row.ActualWidth / 2, 0), items[1]).X, 1);
        Assert.True(BackstageNavigationChrome.GetIsSquare(items[4]));
        Assert.True(items[4].IsNavigationOverflowed);
        var panel = Assert.IsType<BackstageNavPanel>(VisualTreeHelper.GetParent(items[1]));
        var divider = Assert.Single(GetDividerLines(VisualTreeHelper.GetDrawing(panel)));
        Assert.InRange(divider.StartPoint.Y, 0, more.TranslatePoint(new Point(), panel).Y - 1);

        stage.SelectedItem = items[4];
        Layout(host, 760, 640);
        Assert.False(items[4].IsNavigationOverflowed);
        Assert.Same(items[4].Content, stage.SelectedContent);
        Assert.Equal(more.TranslatePoint(new Point(), stage).Y,
            items[4].TranslatePoint(new Point(0, items[4].ActualHeight), stage).Y, 1);

        Layout(host, 760, 275);
        Assert.All(items, item => Assert.False(BackstageNavigationChrome.GetIsSquare(item)));
        Assert.All(items, item => Assert.False(BackstageNavigationChrome.GetIsCenteredRow(item)));
        Assert.Equal(Visibility.Visible, more.Visibility);
        Assert.Same(items[4], stage.SelectedItem);

        Layout(host, 760, 305);
        Assert.All(items, item => Assert.False(BackstageNavigationChrome.GetIsSquare(item)));
        Assert.Equal(Visibility.Visible, more.Visibility);
        Assert.False(items[4].IsNavigationOverflowed);

        Layout(host, 760, 1260);
        Assert.Equal(Visibility.Hidden, more.Visibility);
        Assert.All(items, item => Assert.False(item.IsNavigationOverflowed));
        divider = Assert.Single(GetDividerLines(VisualTreeHelper.GetDrawing(panel)));
        Assert.InRange(divider.StartPoint.Y, 0, items[5].TranslatePoint(new Point(), panel).Y - 1);
        items[5].Placement = BackstageItemPlacement.Top;
        Layout(host, 760, 1260);
        Assert.Empty(GetDividerLines(VisualTreeHelper.GetDrawing(panel)));

        stage.NavigationWidth = 200;
        Layout(host, 760, 1260);
        Assert.Equal(Math.Round(items[0].ActualWidth * 0.28), artwork.ActualWidth, 1);
        stage.NavigationWidth = 280;
        Layout(host, 760, 1680);
        double wideIconSize = Math.Round(items[0].ActualWidth * 0.28);
        Assert.True(wideIconSize > narrowIconSize);
        Assert.Equal(wideIconSize, artwork.ActualWidth, 1);
        Assert.Equal(wideIconSize, artwork.ActualHeight, 1);
        if (design == RibbonBackstageDesign.Modern)
        {
            var marker = Assert.IsType<System.Windows.Shapes.Rectangle>(items[0].Template.FindName("SelBar", items[0]));
            Assert.Equal(8, marker.Width);
            Assert.Equal(78, marker.Height);
        }

        stage.Design = RibbonBackstageDesign.CrystalFloating;
        Layout(host, 760, 580);
        Assert.Null(stage.Template.FindName("PART_NavigationMore", stage));
        Assert.All(items, item => Assert.False(BackstageNavigationChrome.GetIsSquare(item)));
    });

    [Theory]
    [InlineData(RibbonTheme.Office2007, RibbonBackstageDesign.Classic2007)]
    [InlineData(RibbonTheme.Office2007, RibbonBackstageDesign.Glass2007)]
    [InlineData(RibbonTheme.Office2010, RibbonBackstageDesign.Classic2010)]
    [InlineData(RibbonTheme.Office2013, RibbonBackstageDesign.Classic)]
    [InlineData(RibbonTheme.Office2019, RibbonBackstageDesign.Classic)]
    [InlineData(RibbonTheme.Office2021, RibbonBackstageDesign.Classic)]
    [InlineData(RibbonTheme.Office2024, RibbonBackstageDesign.Modern)]
    [InlineData(RibbonTheme.Office2024Flat, RibbonBackstageDesign.Modern)]
    [InlineData(RibbonTheme.CrystalLight, RibbonBackstageDesign.CrystalSidebar)]
    public void More_button_uses_the_rail_theme(RibbonTheme theme, RibbonBackstageDesign design) => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        try
        {
            ThemeManager.Apply(app, theme);
            var stage = new Backstage { Design = design };
            var host = new Grid { Children = { stage } };
            for (int index = 1; index <= 12; index++) stage.Items.Add(new BackstageTabItem { Header = $"Page {index}" });
            Layout(host, 760, 300);

            var more = Assert.IsType<BackstageMoreButton>(stage.Template.FindName("PART_NavigationMore", stage));
            Assert.Equal(Visibility.Visible, more.Visibility);
            var reference = (BackstageTabItem)stage.Items[1];
            var chrome = Assert.IsType<Border>(more.Template.FindName("Chrome", more));
            var referenceChrome = Assert.IsType<Border>(reference.Template.FindName("Chrome", reference));
            Assert.Same(reference.Template, more.Template);
            Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(chrome.Background).Color);
            Assert.Equal(referenceChrome.CornerRadius, chrome.CornerRadius);
            Assert.Equal(referenceChrome.Padding, chrome.Padding);
        }
        finally { Sta.ResetApplication(); }
    });

    [Fact]
    public void More_menu_uses_original_page_and_action() => Sta.Run(() =>
    {
        var (host, stage) = Create(RibbonBackstageDesign.Modern);
        for (int index = 1; index <= 9; index++) stage.Items.Add(new BackstageTabItem { Header = $"Page {index}" });
        var page = (BackstageTabItem)stage.Items[8];
        page.Content = new TextBox { Text = "Original page" };
        int invoked = 0;
        var action = new BackstageTabItem { Header = "Action", IsButton = true, Placement = BackstageItemPlacement.Bottom };
        action.Click += (_, _) => invoked++;
        stage.Items.Add(action);
        stage.SelectedIndex = 0;
        host.Children.Remove(stage);
        var document = new Border();
        var decorator = new AdornerDecorator { Child = document };
        host.Children.Add(decorator);
        var adorner = new BackstageAdorner(document, stage, host);
        var window = new PopupTestWindow { Content = host, Width = 700, Height = 360,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            decorator.AdornerLayer.Add(adorner);
            window.UpdateLayout();
            Sta.Drain();
            var more = Assert.IsType<BackstageMoreButton>(stage.Template.FindName("PART_NavigationMore", stage));
            Assert.True(more.IsVisible);
            Assert.True(page.IsNavigationOverflowed);
            var selected = stage.SelectedItem;
            var popup = OpenMore();
            Assert.True(popup.StaysOpen);
            Assert.Equal(PlacementMode.Custom, popup.Placement);
            Assert.Same(more, popup.PlacementTarget);
            var card = PopupCard(popup);
            Assert.True(card.UseLayoutRounding);
            Assert.Equal(TextFormattingMode.Display, TextOptions.GetTextFormattingMode(card));
            Assert.Equal(ClearTypeHint.Enabled, RenderOptions.GetClearTypeHint(card));
            Assert.Null(card.Effect);
            Assert.Null(Assert.IsType<Grid>(card.Parent).Effect);
            Assert.True(BackstageNavigationChrome.GetIsActive(more));
            var chrome = Assert.IsType<Border>(more.Template.FindName("Chrome", more));
            Assert.Same(more.FindResource("RibbonKit.Brushes.Backstage.Modern.ItemSelected"), chrome.Background);
            more.InvokeAction();
            Sta.Drain();
            Assert.False(popup.IsOpen);
            Assert.False(BackstageNavigationChrome.GetIsActive(more));
            Assert.Same(selected, stage.SelectedItem);
            popup = OpenMore();
            window.NotifyDeactivated();
            Sta.Drain();
            Assert.False(popup.IsOpen);
            Assert.False(BackstageNavigationChrome.GetIsActive(more));
            popup = OpenMore();
            stage.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            {
                RoutedEvent = Mouse.PreviewMouseDownEvent,
            });
            Sta.Drain();
            Assert.False(popup.IsOpen);
            Assert.False(BackstageNavigationChrome.GetIsActive(more));
            ActivateEntry("Page 9");
            Assert.Same(page, stage.SelectedItem);
            Assert.Same(page.Content, stage.SelectedContent);
            Assert.False(page.IsNavigationOverflowed);
            ActivateEntry("Action");
            Assert.Equal(1, invoked);
            Assert.Same(page, stage.SelectedItem);

            void ActivateEntry(string header)
            {
                var menu = Assert.IsType<StackPanel>(Assert.IsType<ScrollViewer>(PopupCard(OpenMore()).Child).Content);
                var entry = Assert.Single(menu.Children.OfType<RibbonMenuItem>(), item => Equals(header, item.Header));
                entry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.UpdateLayout();
                Sta.Drain();
            }

            Popup OpenMore()
            {
                more.InvokeAction();
                Sta.Drain();
                var field = typeof(Backstage).GetField("_navigationPopup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var result = Assert.IsType<Popup>(field?.GetValue(stage));
                Assert.True(result.IsOpen);
                return result;
            }
        }
        finally { window.Close(); Sta.Drain(); }
    });

    private static Border PopupCard(Popup popup) =>
        Assert.IsType<Border>(Assert.IsType<Grid>(Assert.IsType<PopupBorder>(popup.Child).Child).Children[1]);

    private sealed class PopupTestWindow : Window
    {
        internal void NotifyDeactivated() => OnDeactivated(EventArgs.Empty);
    }

    [Fact]
    public void Navigation_width_parses_auto_and_explicit_xaml_values() => Sta.Run(() =>
    {
        Backstage Read(string width) => (Backstage)XamlReader.Parse($"<Backstage xmlns='clr-namespace:RibbonKit.Controls;assembly=RibbonKit' NavigationWidth='{width}' />");
        Assert.True(double.IsNaN(Read("Auto").NavigationWidth));
        Assert.Equal(240, Read("240").NavigationWidth);
    });

    private static (Grid Host, Backstage Stage) Create(RibbonBackstageDesign design)
    {
        var host = new Grid();
        foreach (string dictionary in new[] { "Office2024.xaml", "Tokens.Office2024.xaml", "Tokens.Crystal.Light.xaml" })
            host.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"/RibbonKit;component/Themes/{dictionary}", UriKind.Relative) });
        var stage = new Backstage { Design = design };
        host.Children.Add(stage);
        return (host, stage);
    }

    private static double RailWidth(Backstage stage) =>
        Assert.IsType<ColumnDefinition>(stage.Template.FindName("NavColumnDef", stage)).ActualWidth;

    private static System.Collections.Generic.IEnumerable<LineGeometry> GetDividerLines(Drawing? drawing) => drawing switch
    {
        GeometryDrawing { Geometry: LineGeometry line } => [line],
        DrawingGroup group => group.Children.SelectMany(GetDividerLines),
        _ => [],
    };

    private static void Layout(Grid host, double width, double height)
    {
        host.Measure(new Size(width, height));
        host.Arrange(new Rect(0, 0, width, height));
        host.UpdateLayout();
        Sta.Drain();
    }
}
