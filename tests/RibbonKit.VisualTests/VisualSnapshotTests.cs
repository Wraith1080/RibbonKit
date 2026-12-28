using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace RibbonKit.VisualTests;

/// <summary>
/// The smallest end-to-end visual-regression slice: real theme tokens, shared control templates,
/// WPF layout, bitmap rendering, an approved image, and a diagnostic difference image.
/// </summary>
public sealed class VisualSnapshotTests
{
    private const int Width = 760;
    private const int Height = 170;
    // Shell snapshots capture the top of a normal Backstage host. A 170-DIP host
    // switches to the compact More menu before any of the selected rows can paint.
    private const int BackstageHostHeight = 350;
    private const double BaseDpi = 96d;
    private readonly ITestOutputHelper _output;
    private readonly SnapshotSelection _selection;

    public VisualSnapshotTests(ITestOutputHelper output)
    {
        _output = output;
        string? filter = Environment.GetEnvironmentVariable("RIBBONKIT_VISUAL_SCENES");
        _selection = new SnapshotSelection(filter);
        _output.WriteLine("Visual scene selection: {0}",
            string.IsNullOrWhiteSpace(filter) ? "full matrix" : filter);
    }

    private static readonly (RibbonTheme Theme, bool Dark, string Name)[] Themes =
    {
        (RibbonTheme.Office2007, false, "office2007-default"),
        (RibbonTheme.Office2010, false, "office2010-default"),
        (RibbonTheme.Office2013, false, "office2013-default"),
        (RibbonTheme.Office2019, false, "office2019-default"),
        (RibbonTheme.Office2024, false, "office2024-default"),
        (RibbonTheme.Office2007, true, "office2007-dark"),
        (RibbonTheme.Office2010, true, "office2010-dark"),
        (RibbonTheme.Office2013, true, "office2013-dark"),
        (RibbonTheme.Office2019, true, "office2019-dark"),
        (RibbonTheme.Office2024, true, "office2024-dark"),
    };

    private static readonly (int Percent, double Scale)[] DpiScales =
    {
        (100, 1d),
        (125, 1.25d),
        (150, 1.5d),
        (200, 2d),
    };

    [Fact]
    public void Every_approved_office_theme_variant_and_dpi_matches_its_snapshot() =>
        SnapshotThread.Run(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            RibbonAnimation.RespectSystemReduceMotion = false;

            try
            {
                Assert.All(Themes, variant =>
                    Assert.True(ThemeManager.SupportsDarkMode(variant.Theme)));
                Assert.True(ThemeManager.SupportsDarkMode(RibbonTheme.CrystalLight));
                AssertDarkBackdropRoundTrip(application);

                foreach ((RibbonTheme theme, bool dark, string name) in Themes)
                {
                    ThemeManager.Apply(application, theme);
                    ThemeManager.SetDarkMode(application, dark);

                    foreach ((int percent, double scale) in DpiScales)
                    {
                        AssertSnapshot($"{name}-{percent}", scale);
                    }
                }

                // Use the same disconnected rendering as the theme matrix. The runtime
                // theme test separately verifies caption paint in a real RibbonWindow.
                ThemeManager.Apply(application, RibbonTheme.Office2021);
                ThemeManager.SetDarkMode(application, false);
                ThemeManager.SetAccentedTitleBar(application, true);
                AssertSnapshot("office2021-colored-ribbon-100", 1d,
                    sceneFactory: direction => CreateOffice2021RibbonScene(direction), height: 245);
                AssertSnapshot("office2021-colored-ribbon-rtl-150", 1.5d, FlowDirection.RightToLeft,
                    direction => CreateOffice2021RibbonScene(direction), 245);
                AssertSnapshot("office2021-colored-minimized-100", 1d,
                    sceneFactory: direction => CreateOffice2021RibbonScene(direction, minimized: true));
                AssertSnapshot("office2021-colored-message-100", 1d,
                    sceneFactory: direction => CreateOffice2021RibbonScene(direction, withMessage: true), height: 245);
                AssertSnapshot("office2021-colored-qat-below-100", 1d,
                    sceneFactory: direction => CreateOffice2021RibbonScene(direction, withLowerQat: true), height: 245);
                AssertSnapshot("office2021-colored-classic-backstage-100", 1d,
                    sceneFactory: direction => CreateClassicBackstageShellScene(direction, "Document information", 360), height: 360);
                ThemeManager.SetAccentedTitleBar(application, false);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot("office2021-dark-ribbon-100", 1d,
                    sceneFactory: direction => CreateOffice2021RibbonScene(direction), height: 245);
                AssertSnapshot("office2021-dark-minimized-rtl-150", 1.5d, FlowDirection.RightToLeft,
                    direction => CreateOffice2021RibbonScene(direction, minimized: true));
                AssertSnapshot("office2021-dark-qat-below-minimized-rtl-150", 1.5d, FlowDirection.RightToLeft,
                    direction => CreateOffice2021RibbonScene(direction, minimized: true, withLowerQat: true));

                // Office 2010 has generation-specific glass states that the neutral matrix scene
                // cannot expose: its File button is hidden without Backstage/ApplicationMenu, and
                // an ordinary RibbonButton cannot be forced into the read-only IsMouseOver state
                // in this disconnected visual tree. An open File button plus a checked toggle
                // exercise the same state gradients deterministically at the smallest useful DPI.
                ThemeManager.Apply(application, RibbonTheme.Office2010);
                ThemeManager.SetDarkMode(application, false);
                AssertSnapshot(
                    "office2010-button-states-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010ButtonStateScene);
                AssertSnapshot(
                    "office2010-merged-backstage-tabs-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010MergedBackstageTabScene);
                AssertSnapshot(
                    "office2010-backstage-shell-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010BackstageShellScene);
                AssertSnapshot(
                    "office2010-message-bar-connected-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateMessageBarStackScene,
                    270);

                ThemeManager.Apply(application, RibbonTheme.Office2007);
                ThemeManager.SetDarkMode(application, false);
                AssertSnapshot(
                    "office2007-backstage-shell-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010BackstageShellScene);
                AssertSnapshot(
                    "office2007-message-bar-connected-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateMessageBarStackScene,
                    270);
                AssertOrbApplicationMenuKeepsRibbonLayoutStable();
                AssertSnapshot(
                    "office2007-orb-application-menu-message-bar-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOrbApplicationMenuMessageBarScene,
                    360);
                AssertApplicationButtonMarginResourceSurvivesOrbRoundTrip();

                ThemeManager.Apply(application, RibbonTheme.Office2024);
                ThemeManager.SetDarkMode(application, false);
                AssertSnapshot(
                    "office2024-input-controls-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateInputControlsScene);
                AssertSnapshot(
                    "office2024-rtl-input-controls-100",
                    1d,
                    FlowDirection.RightToLeft,
                    CreateInputControlsScene);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot(
                    "office2024-dark-input-controls-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateInputControlsScene);
                ThemeManager.SetDarkMode(application, false);
                AssertSnapshot(
                    "office2024-backstage-shell-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateModernBackstageShellScene);
                AssertSnapshot(
                    "office2024-message-bar-stack-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateMessageBarStackScene,
                    270);
                AssertSnapshot(
                    "office2024-application-menu-message-bar-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateApplicationMenuMessageBarScene,
                    360);

                ThemeManager.Apply(application, RibbonTheme.Office2010);
                ThemeManager.SetAccent(application, Color.FromRgb(0x0B, 0x8A, 0x4A));
                ThemeManager.SetAccentedTitleBar(application, true);
                AssertSnapshot(
                    "office2010-colored-titlebar-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateColoredTitleBarScene);
                ThemeManager.SetAccentedTitleBar(application, false);
                ThemeManager.ClearAccent(application);

                ThemeManager.Apply(application, RibbonTheme.Office2007);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot(
                    "office2007-dark-application-menu-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateApplicationMenuScene);
                AssertSnapshot(
                    "office2007-dark-backstage-shell-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010BackstageShellScene);

                ThemeManager.Apply(application, RibbonTheme.Office2010);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot(
                    "office2010-dark-application-menu-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateApplicationMenuScene);
                AssertSnapshot(
                    "office2010-dark-backstage-shell-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateOffice2010BackstageShellScene);

                ThemeManager.Apply(application, RibbonTheme.Office2013);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot(
                    "office2013-dark-classic-backstage-100",
                    1d,
                    FlowDirection.LeftToRight,
                    CreateClassicBackstageShellScene);

                // Smallest deterministic RTL slice: isolate FlowDirection from localization and
                // DPI variables while exercising the same real tokens/templates as the matrix.
                ThemeManager.Apply(application, RibbonTheme.Office2024);
                ThemeManager.SetDarkMode(application, false);
                AssertSnapshot("office2024-rtl-100", 1d, FlowDirection.RightToLeft);
                AssertSnapshot(
                    "office2024-rtl-qat-customize-100",
                    1d,
                    FlowDirection.RightToLeft,
                    CreateQuickAccessCustomizeScene);
                AssertSnapshot(
                    "office2024-rtl-bidirectional-backstage-100",
                    1d,
                    FlowDirection.RightToLeft,
                    CreateBidirectionalBackstageScene);
                AssertSnapshot(
                    "office2024-rtl-message-bar-stack-100",
                    1d,
                    FlowDirection.RightToLeft,
                    CreateMessageBarStackScene,
                    270);

                // Library-only Crystal QAT scenes; no Showcase palette or part patching.
                foreach (bool dark in new[] { false, true })
                {
                    // The full matrix initializes a native window in Crystal light scenes.
                    // Disconnected dark fixtures need the same WPF window/DPI initialization
                    // when a focused selection omits those earlier connected scenes.
                    if (dark && _selection.IsFocused)
                        InitializeWindowRendering();
                    ThemeManager.Apply(application, RibbonTheme.CrystalLight);
                    ThemeManager.SetDarkMode(application, dark);
                    string palette = dark ? "crystal-dark" : "crystal-light";
                    AssertSnapshot($"{palette}-qat-below-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction), height: 270);
                    AssertSnapshot($"{palette}-qat-below-200", 2d,
                        sceneFactory: direction => CreateQatScene(direction), height: 270);
                    AssertSnapshot($"{palette}-qat-minimized-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction, minimized: true), height: 270);
                    AssertSnapshot($"{palette}-qat-message-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction, message: true), height: 270);
                    AssertSnapshot($"{palette}-qat-minimized-message-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction, minimized: true, message: true), height: 270);
                    AssertSnapshot($"{palette}-qat-rtl-100", 1d, FlowDirection.RightToLeft,
                        direction => CreateQatScene(direction), 270);
                    AssertSnapshot($"{palette}-qat-tab-overflow-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction, tabRow: true), height: 270);
                    AssertSnapshot($"{palette}-message-stack-100", 1d,
                        sceneFactory: direction => CreateCrystalMessageScene(direction), height: 350);
                    AssertSnapshot($"{palette}-message-stack-200", 2d,
                        sceneFactory: direction => CreateCrystalMessageScene(direction), height: 350);
                    AssertSnapshot($"{palette}-message-stack-rtl-100", 1d, FlowDirection.RightToLeft,
                        direction => CreateCrystalMessageScene(direction), 350);
                    AssertSnapshot($"{palette}-message-minimized-100", 1d,
                        sceneFactory: direction => CreateCrystalMessageScene(direction, minimized: true), height: 350);
                    foreach (string state in new[] { "default", "split", "dropdown", "narrow", "minimized" })
                        AssertSnapshot($"{palette}-application-menu-{state}-100", 1d,
                            sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, state), height: 400);
                    AssertSnapshot($"{palette}-application-menu-default-200", 2d,
                        sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, "default"), height: 400);
                    AssertSnapshot($"{palette}-application-menu-rtl-100", 1d, FlowDirection.RightToLeft,
                        direction => CreateCrystalApplicationMenuScene(direction, "split"), 400);
                    AssertSnapshot($"{palette}-utility-scrollbars-100", 1d,
                        sceneFactory: CreateCrystalUtilityScene, height: 350);
                    AssertSnapshot($"{palette}-utility-scrollbars-200", 2d,
                        sceneFactory: CreateCrystalUtilityScene, height: 350);
                    AssertSnapshot($"{palette}-utility-scrollbars-rtl-100", 1d, FlowDirection.RightToLeft,
                        CreateCrystalUtilityScene, 350);
                    AssertSnapshot($"{palette}-contextual-100", 1d,
                        sceneFactory: direction => CreateCrystalContextualScene(direction, dark), height: 270);
                    AssertSnapshot($"{palette}-contextual-200", 2d,
                        sceneFactory: direction => CreateCrystalContextualScene(direction, dark), height: 270);
                    AssertSnapshot($"{palette}-contextual-rtl-100", 1d, FlowDirection.RightToLeft,
                        direction => CreateCrystalContextualScene(direction, dark), 270);
                    AssertSnapshot($"{palette}-tint-purple-100", 1d,
                        sceneFactory: direction => CreateCrystalContextualScene(direction, dark, Colors.Purple), height: 270);
                }
                // Append after the established scenes: their native-window initialization
                // affects WPF's disconnected text rendering, including focused runs.
                foreach (RibbonTheme theme in new[] { RibbonTheme.Office2013, RibbonTheme.Office2019, RibbonTheme.Office2024 })
                foreach (bool dark in new[] { false, true })
                {
                    ThemeManager.Apply(application, theme);
                    ThemeManager.SetDarkMode(application, dark);
                    string name = $"{theme.ToString().ToLowerInvariant()}-glass-{(dark ? "dark" : "light")}";
                    AssertSnapshot(name + "-100", 1d, sceneFactory: CreateOfficeGlassScene);
                    AssertSnapshot(name + "-narrow-rtl-200", 2d, FlowDirection.RightToLeft,
                        direction => CreateOfficeGlassScene(direction, narrow: true));
                }
                ThemeManager.Apply(application, RibbonTheme.Office2019);
                ThemeManager.SetDarkMode(application, true);
                AssertSnapshot("office2019-glass-dark-gray-100", 1d,
                    sceneFactory: direction => CreateOfficeGlassGrayScene(direction, narrow: false));
                AssertSnapshot("office2019-glass-dark-gray-narrow-rtl-200", 2d, FlowDirection.RightToLeft,
                    direction => CreateOfficeGlassGrayScene(direction, narrow: true));
                foreach (bool dark in new[] { false, true })
                {
                    ThemeManager.Apply(application, RibbonTheme.Office2024Flat);
                    ThemeManager.SetDarkMode(application, dark);
                    string palette = dark ? "office2024-flat-dark" : "office2024-flat-light";
                    foreach ((int percent, double scale) in DpiScales)
                        AssertSnapshot($"{palette}-{percent}", scale);
                    AssertSnapshot($"{palette}-states-100", 1d,
                        sceneFactory: CreateFlat2024StateScene, height: 270);
                    AssertSnapshot($"{palette}-states-rtl-200", 2d, FlowDirection.RightToLeft,
                        CreateFlat2024StateScene, 270);
                    AssertSnapshot($"{palette}-split-hover-100", 1d,
                        sceneFactory: CreateSplitHoverScene, height: 270);
                    AssertSnapshot($"{palette}-qat-below-100", 1d,
                        sceneFactory: direction => CreateQatScene(direction), height: 270);
                    AssertSnapshot($"{palette}-qat-below-rtl-200", 2d, FlowDirection.RightToLeft,
                        direction => CreateQatScene(direction), 270);
                    AssertSnapshot($"{palette}-message-bar-connected-100", 1d,
                        sceneFactory: CreateFlat2024MessageBarScene, height: 270);
                    AssertSnapshot($"{palette}-application-menu-100", 1d,
                        sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, "default"), height: 400);
                    AssertSnapshot($"{palette}-application-menu-split-100", 1d,
                        sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, "split"), height: 400);
                    AssertSnapshot($"{palette}-application-menu-pressed-100", 1d,
                        sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, "pressed"), height: 400);
                    AssertSnapshot($"{palette}-backstage-100", 1d,
                        sceneFactory: CreateFlat2024BackstageScene, height: 350);
                    AssertSnapshot($"{palette}-backstage-rtl-200", 2d, FlowDirection.RightToLeft,
                        CreateFlat2024BackstageScene, 350);
                    AssertSnapshot($"{palette}-backstage-caption-plain-100", 1d,
                        sceneFactory: CreateFlat2024BackstageWindowScene, height: 390);
                    ThemeManager.SetAccentedTitleBar(application, true);
                    try
                    {
                        AssertSnapshot($"{palette}-backstage-caption-colored-100", 1d,
                            sceneFactory: CreateFlat2024BackstageWindowScene, height: 390);
                    }
                    finally { ThemeManager.SetAccentedTitleBar(application, false); }
                }
                // Append join refinements after established scenes to preserve their WPF initialization.
                foreach ((RibbonTheme theme, bool dark, string name) in Themes.Where(variant =>
                    variant.Theme is RibbonTheme.Office2007 or RibbonTheme.Office2010))
                {
                    ThemeManager.Apply(application, theme);
                    ThemeManager.SetDarkMode(application, dark);
                    AssertSnapshot($"{name}-split-hover-100", 1d,
                        sceneFactory: CreateSplitHoverScene, height: 270);
                    AssertSnapshot($"{name}-split-hover-rtl-125", 1.25d, FlowDirection.RightToLeft,
                        CreateSplitHoverScene, 270);
                }
                foreach (bool dark in new[] { false, true })
                {
                    ThemeManager.Apply(application, RibbonTheme.Office2024Flat);
                    ThemeManager.SetDarkMode(application, dark);
                    string palette = dark ? "office2024-flat-dark" : "office2024-flat-light";
                    AssertSnapshot($"{palette}-split-hover-rtl-125", 1.25d, FlowDirection.RightToLeft,
                        CreateSplitHoverScene, 270);
                }
                foreach (bool dark in new[] { false, true })
                {
                    ThemeManager.Apply(application, RibbonTheme.Office2013);
                    ThemeManager.SetDarkMode(application, dark);
                    string palette = dark ? "office2013-dark" : "office2013-default";
                    AssertSnapshot($"{palette}-tab-hover-100", 1d, sceneFactory: direction => CreateTabHoverScene(direction));
                    AssertSnapshot($"{palette}-tab-hover-rtl-150", 1.5d, FlowDirection.RightToLeft, direction => CreateTabHoverScene(direction));
                    foreach (var theme in new[] { RibbonTheme.Office2024, RibbonTheme.Office2024Flat })
                    {
                        ThemeManager.Apply(application, theme);
                        string name = $"{theme.ToString().ToLowerInvariant()}-glass-{(dark ? "dark" : "light")}-tab-hover";
                        AssertSnapshot(name + "-100", 1d, sceneFactory: direction => CreateTabHoverScene(direction, glass: true));
                        AssertSnapshot(name + "-rtl-200", 2d, FlowDirection.RightToLeft,
                            direction => CreateTabHoverScene(direction, glass: true));
                    }
                    foreach (var theme in new[] { RibbonTheme.Office2007, RibbonTheme.Office2010, RibbonTheme.Office2013, RibbonTheme.Office2019, RibbonTheme.Office2024 })
                    {
                        ThemeManager.Apply(application, theme);
                        string name = $"{theme.ToString().ToLowerInvariant()}-{(dark ? "dark" : "light")}-application-menu-page";
                        AssertSnapshot(name + "-100", 1d,
                            sceneFactory: direction => CreateCrystalApplicationMenuScene(direction, "split"), height: 400);
                        if (theme == RibbonTheme.Office2024)
                            AssertSnapshot(name + "-rtl-150", 1.5d, FlowDirection.RightToLeft,
                                direction => CreateCrystalApplicationMenuScene(direction, "split"), 400);
                    }
                }
                _selection.EnsureAllPatternsMatched();
                _output.WriteLine("Completed {0} selected visual scenes: {1}",
                    _selection.SelectedScenes.Count, string.Join(", ", _selection.SelectedScenes));
            }
            finally
            {
                ThemeManager.SetDarkMode(application, false);
                application.Shutdown();
            }
        });

    private static void InitializeWindowRendering()
    {
        var window = new Window
        {
            Width = 1, Height = 1, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false,
        };
        try
        {
            window.Show();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        }
        finally { window.Close(); }
    }

    private static void AssertDarkBackdropRoundTrip(Application application)
    {
        ThemeManager.Apply(application, RibbonTheme.Office2024);
        ThemeManager.SetDarkMode(application, true);
        Assert.Equal(Color.FromRgb(0x18, 0x18, 0x18), ResourceColor(application, "RibbonKit.Brushes.Ribbon.Background"));

        ThemeManager.SetTitleBarBackdrop(application, true);
        Assert.Equal(Colors.Transparent, ResourceColor(application, "RibbonKit.Brushes.Ribbon.Background"));

        ThemeManager.SetTitleBarBackdrop(application, false);
        Assert.Equal(Color.FromRgb(0x18, 0x18, 0x18), ResourceColor(application, "RibbonKit.Brushes.Ribbon.Background"));

        ThemeManager.SetDarkMode(application, false);
    }

    private static Color ResourceColor(Application application, string key) =>
        Assert.IsType<SolidColorBrush>(application.TryFindResource(key)).Color;

    private void AssertSnapshot(
        string snapshotName,
        double dpiScale,
        FlowDirection flowDirection = FlowDirection.LeftToRight,
        Func<FlowDirection, FrameworkElement>? sceneFactory = null,
        int height = Height)
    {
        if (!_selection.Includes(snapshotName))
            return;

        BitmapSource actual = RenderScene(dpiScale, flowDirection, sceneFactory, height);
        BitmapSource repeated = RenderScene(dpiScale, flowDirection, sceneFactory, height);

        if (!Pixels(actual).AsSpan().SequenceEqual(Pixels(repeated)))
        {
            string directory = Path.Combine(FindRepositoryRoot(), "TestResults", "visual");
            string firstPath = Path.Combine(directory, snapshotName + ".first.png");
            string repeatedPath = Path.Combine(directory, snapshotName + ".repeated.png");
            string repeatDifferencePath = Path.Combine(directory, snapshotName + ".repeat.diff.png");
            SavePng(actual, firstPath);
            SavePng(repeated, repeatedPath);
            SavePng(CreateDifference(actual, repeated), repeatDifferencePath);
            throw new XunitException(
                $"The visual scene '{snapshotName}' produced different pixels twice in one process. " +
                "The fixture must be deterministic before its approved image can be trusted." + Environment.NewLine +
                $"First: {firstPath}{Environment.NewLine}Repeated: {repeatedPath}{Environment.NewLine}Diff: {repeatDifferencePath}");
        }

        string repositoryRoot = FindRepositoryRoot();
        string sourceBaseline = Path.Combine(
            repositoryRoot,
            "tests",
            "RibbonKit.VisualTests",
            "Snapshots",
            "approved",
            snapshotName + ".png");

        if (Environment.GetEnvironmentVariable("RIBBONKIT_CAPTURE_SNAPSHOTS") == "1")
        {
            string captureDirectory = Path.Combine(repositoryRoot, "TestResults", "visual-capture");
            SavePng(actual, Path.Combine(captureDirectory, snapshotName + ".actual.png"));
            if (File.Exists(sourceBaseline))
            {
                BitmapSource approved = LoadPng(sourceBaseline);
                if (!Compare(approved, actual).Passed)
                    SavePng(CreateDifference(approved, actual),
                        Path.Combine(captureDirectory, snapshotName + ".diff.png"));
            }
            return;
        }

        if (ShouldUpdateSnapshots())
        {
            SavePng(actual, sourceBaseline);
            return;
        }

        string outputBaseline = Path.Combine(
            AppContext.BaseDirectory,
            "Snapshots",
            "approved",
            snapshotName + ".png");
        string baseline = File.Exists(outputBaseline) ? outputBaseline : sourceBaseline;

        if (!File.Exists(baseline))
        {
            throw new XunitException(
                $"Approved snapshot not found: {sourceBaseline}{Environment.NewLine}" +
                "Set RIBBONKIT_UPDATE_SNAPSHOTS=1 and rerun this project to create it.");
        }

        BitmapSource expected = LoadPng(baseline);
        SnapshotComparison comparison = Compare(expected, actual);
        if (comparison.Passed)
        {
            return;
        }

        string failureDirectory = Path.Combine(repositoryRoot, "TestResults", "visual");
        string actualPath = Path.Combine(failureDirectory, snapshotName + ".actual.png");
        string differencePath = Path.Combine(failureDirectory, snapshotName + ".diff.png");
        SavePng(actual, actualPath);
        SavePng(CreateDifference(expected, actual), differencePath);

        throw new XunitException(
            $"Visual snapshot '{snapshotName}' changed: {comparison.Message}{Environment.NewLine}" +
            $"Actual: {actualPath}{Environment.NewLine}" +
            $"Diff:   {differencePath}{Environment.NewLine}" +
            "If this change is intentional, review those images and regenerate the approved PNG.");
    }

    private static BitmapSource RenderScene(
        double dpiScale,
        FlowDirection flowDirection,
        Func<FlowDirection, FrameworkElement>? sceneFactory,
        int height)
    {
        FrameworkElement scene = (sceneFactory ?? CreateScene)(flowDirection);
        Window? captureWindow = Window.GetWindow(scene);
        try
        {
            var requestedDpi = new DpiScale(dpiScale, dpiScale);
            VisualTreeHelper.SetRootDpi((Visual?)captureWindow ?? scene, requestedDpi);
            DpiScale effectiveDpi = VisualTreeHelper.GetDpi(scene);
            if (Math.Abs(effectiveDpi.DpiScaleX - dpiScale) > 0.001
                || Math.Abs(effectiveDpi.DpiScaleY - dpiScale) > 0.001)
            {
                throw new XunitException(
                    $"The snapshot requested {BaseDpi * dpiScale:F0} DPI, but WPF assigned " +
                    $"{effectiveDpi.PixelsPerInchX:F0}×{effectiveDpi.PixelsPerInchY:F0} DPI " +
                    "to its visual root.");
            }

            var size = new Size(Width, height);

            scene.Measure(size);
            scene.Arrange(new Rect(size));
            scene.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            scene.Measure(size);
            scene.Arrange(new Rect(size));
            scene.UpdateLayout();

            int pixelWidth = checked((int)Math.Round(Width * dpiScale, MidpointRounding.AwayFromZero));
            int pixelHeight = checked((int)Math.Round(height * dpiScale, MidpointRounding.AwayFromZero));
            double dpi = BaseDpi * dpiScale;
            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(scene);
            bitmap.Freeze();
            return bitmap;
        }
        finally
        {
            if (captureWindow is not null)
            {
                captureWindow.Content = null;
                captureWindow.Close();
            }
        }
    }

    private static FrameworkElement CreateScene(FlowDirection flowDirection)
    {
        var root = new Grid
        {
            Width = Width,
            Height = Height,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
            Language = XmlLanguage.GetLanguage("en-US"),
            FlowDirection = flowDirection,
        };
        TextOptions.SetTextFormattingMode(root, TextFormattingMode.Display);
        TextOptions.SetTextHintingMode(root, TextHintingMode.Fixed);
        TextOptions.SetTextRenderingMode(root, TextRenderingMode.Grayscale);
        root.SetResourceReference(
            Panel.BackgroundProperty,
            "RibbonKit.Brushes.Window.Background");

        var ribbon = new Ribbon
        {
            Width = Width,
            VerticalAlignment = VerticalAlignment.Top,
            ApplicationButtonHeader = "File",
            QuickAccessPosition = RibbonQuickAccessPosition.TabRow,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };

        ribbon.QuickAccessItems.Add(Button(null, RibbonControlSize.Small, Icon("M2,8 L6,12 L14,3")));
        ribbon.QuickAccessItems.Add(Button(null, RibbonControlSize.Small, Icon("M3,3 L13,3 L13,13 L3,13 Z")));

        var home = new RibbonTab { Header = "Home" };
        var insert = new RibbonTab { Header = "Insert" };

        var clipboard = new RibbonGroup { Header = "Clipboard" };
        clipboard.Items.Add(Button("Paste", RibbonControlSize.Large, Icon("M4,2 L12,2 L12,5 L14,5 L14,15 L2,15 L2,5 L4,5 Z")));
        clipboard.Items.Add(new StackPanel
        {
            Children =
            {
                Button("Cut", RibbonControlSize.Medium, Icon("M3,3 L13,13 M13,3 L3,13")),
                Button("Copy", RibbonControlSize.Medium, Icon("M3,2 L11,2 L11,5 L14,5 L14,14 L6,14 L6,11 L3,11 Z")),
                Button("Format", RibbonControlSize.Medium, Icon("M3,12 L12,3 L14,5 L5,14 Z")),
            },
        });

        var editing = new RibbonGroup { Header = "Editing" };
        editing.Items.Add(new StackPanel
        {
            Children =
            {
                Button("Find", RibbonControlSize.Medium, Icon("M7,2 A5,5 0 1 1 6.99,2 M11,11 L15,15")),
                Button("Replace", RibbonControlSize.Medium, Icon("M2,5 L12,5 L9,2 M12,11 L2,11 L5,14")),
                Button(null, RibbonControlSize.Small, Icon("M2,4 L14,4 M2,8 L11,8 M2,12 L8,12")),
            },
        });

        home.Groups.Add(clipboard);
        home.Groups.Add(editing);
        insert.Groups.Add(new RibbonGroup { Header = "Illustrations" });
        ribbon.Tabs.Add(home);
        ribbon.Tabs.Add(insert);
        ribbon.SelectedTab = home;

        root.Children.Add(ribbon);
        return root;
    }

    private static FrameworkElement CreateOfficeGlassScene(FlowDirection flowDirection) =>
        CreateOfficeGlassScene(flowDirection, narrow: false);

    private static FrameworkElement CreateOfficeGlassGrayScene(FlowDirection flowDirection, bool narrow)
    {
        var root = (Grid)CreateOfficeGlassScene(flowDirection, narrow);
        root.Background = new SolidColorBrush(Color.FromRgb(0x95, 0x95, 0x95));
        return root;
    }

    private static FrameworkElement CreateTabHoverScene(FlowDirection direction, bool glass = false)
    {
        InitializeWindowRendering();
        var root = (Grid)(glass ? CreateOfficeGlassScene(direction, narrow: false) : CreateScene(direction));
        var ribbon = Assert.IsType<Ribbon>(root.Children[0]);
        var tab = ribbon.Tabs.First(item => !item.IsSelected && !item.IsContextual);
        // This scene compares vertical hover paint; use a fixed header slot so
        // disconnected font measurement cannot change its horizontal placement.
        tab.Width = 80;
        root.Measure(new Size(Width, Height)); root.Arrange(new Rect(0, 0, Width, Height)); root.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        root.UpdateLayout();
        var chrome = Assert.IsType<Border>(tab.Template.FindName("HeaderChrome", tab));
        ForceState(chrome, typeof(UIElement), "IsMouseOverPropertyKey", true);
        return root;
    }

    private static FrameworkElement CreateOfficeGlassScene(FlowDirection flowDirection, bool narrow)
    {
        var root = (Grid)CreateScene(flowDirection);
        // A fixed authored backdrop exposes translucent WPF paint deterministically.
        // Native Acrylic compositing remains a separate live review gate.
        root.Background = ThemeManager.IsDarkMode
            ? new LinearGradientBrush(Color.FromRgb(0x28, 0x39, 0x43), Color.FromRgb(0x4C, 0x39, 0x33), 0)
            : new LinearGradientBrush(Color.FromRgb(0x9C, 0xAF, 0xBD), Color.FromRgb(0xDD, 0xCD, 0xAE), 0);
        root.Resources.MergedDictionaries.Add(ThemeManager.CreateGlassOverlay(root, ThemeManager.IsDarkMode));
        var ribbon = Assert.IsType<Ribbon>(root.Children[0]);
        ribbon.ApplicationButtonShape = RibbonApplicationButtonShape.Tab;
        ribbon.Backstage = new Backstage();
        var home = Assert.IsType<RibbonTab>(ribbon.Tabs[0]);
        var split = new RibbonSplitButton { Header = "Split", Size = RibbonControlSize.Large,
            LargeIcon = Icon("M3,3 L13,3 L13,13 L3,13 Z") };
        home.Groups[1].Items.Add(split);
        if (narrow) ribbon.Width = 440;
        root.Measure(new Size(Width, Height));
        root.Arrange(new Rect(0, 0, Width, Height));
        root.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        root.UpdateLayout();
        var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
        var file = Assert.IsType<ToggleButton>(tabs.Template.FindName("PART_ApplicationButton", tabs));
        var hoverKey = (DependencyPropertyKey)typeof(UIElement).GetField("IsMouseOverPropertyKey",
            BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        file.SetValue(hoverKey, true);
        var primary = Assert.IsType<Button>(split.Template.FindName("PART_Primary", split));
        primary.SetValue(hoverKey, true);
        return root;
    }

    private static FrameworkElement CreateFlat2024StateScene(FlowDirection flowDirection)
    {
        InitializeWindowRendering();
        var root = (Grid)CreateScene(flowDirection);
        root.Height = 270;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
        var home = ribbon.Tabs[0];
        home.Groups.Clear();
        var hover = Button("Hover", RibbonControlSize.Large, Icon("M3,3 L13,3 L13,13 L3,13 Z"));
        var press = Button("Pressed", RibbonControlSize.Large, Icon("M2,8 L6,12 L14,3"));
        var toggle = new RibbonToggleButton { Header = "On", Size = RibbonControlSize.Large,
            LargeIcon = Icon("M3,8 L7,12 L14,3"), IsChecked = true };
        var checkedHover = new RibbonToggleButton { Header = "On / hover", Size = RibbonControlSize.Large,
            LargeIcon = Icon("M3,8 L7,12 L14,3"), IsChecked = true };
        var commands = new RibbonGroup { Header = "Normal buttons", CanResize = false };
        commands.Items.Add(hover);
        commands.Items.Add(press);
        commands.Items.Add(toggle);
        commands.Items.Add(checkedHover);
        home.Groups.Add(commands);
        var drop = new RibbonDropDownButton { Header = "Dropdown", Size = RibbonControlSize.Large,
            LargeIcon = Icon("M3,5 L8,10 L13,5") };
        var split = new RibbonSplitButton { Header = "Split", Size = RibbonControlSize.Large,
            LargeIcon = Icon("M4,2 L12,2 L12,5 L14,5 L14,15 L2,15 L2,5 L4,5 Z") };
        var dropdowns = new RibbonGroup { Header = "Dropdown / split hover", CanResize = false };
        dropdowns.Items.Add(drop);
        dropdowns.Items.Add(split);
        home.Groups.Add(dropdowns);
        var launcher = new RibbonGroup { Header = "Launcher pressed", ShowDialogLauncher = true, CanResize = false };
        launcher.Items.Add(Button("Options", RibbonControlSize.Large, Icon("M2,4 L14,4 M2,8 L11,8 M2,12 L8,12")));
        home.Groups.Add(launcher);
        var input = new RibbonGroup { Header = "Combo box", CanResize = false };
        var combo = new RibbonComboBox { InputWidth = 105 };
        combo.Items.Add("Unchanged");
        combo.SelectedIndex = 0;
        input.Items.Add(combo);
        home.Groups.Add(input);
        root.Measure(new Size(Width, 270));
        root.Arrange(new Rect(0, 0, Width, 270));
        root.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        root.UpdateLayout();
        ForceState(hover, typeof(UIElement), "IsMouseOverPropertyKey", true);
        ForceState(press, typeof(ButtonBase), "IsPressedPropertyKey", true);
        ForceState(checkedHover, typeof(UIElement), "IsMouseOverPropertyKey", true);
        ForceState(Assert.IsType<ToggleButton>(drop.Template.FindName("PART_Toggle", drop)),
            typeof(UIElement), "IsMouseOverPropertyKey", true);
        ForceState(Assert.IsType<Button>(split.Template.FindName("PART_Primary", split)),
            typeof(UIElement), "IsMouseOverPropertyKey", true);
        ForceState(Assert.IsType<Button>(launcher.Template.FindName("PART_DialogLauncher", launcher)),
            typeof(ButtonBase), "IsPressedPropertyKey", true);
        ForceState(combo, typeof(UIElement), "IsMouseOverPropertyKey", true);
        // UIElement's native mouse flags cannot be synthesized by changing its read-only DP.
        // Native toggle triggers use that DP; RibbonButton's code reads the real mouse flag.
        // Show the neutral hover wash explicitly in this paint fixture (live input is separate).
        Assert.IsType<Border>(hover.Template.FindName("HoverWash", hover)).Opacity = 1;
        Assert.IsType<Border>(checkedHover.Template.FindName("HoverWash", checkedHover)).Opacity = 1;
        return root;
    }

    private static FrameworkElement CreateSplitHoverScene(FlowDirection flowDirection)
    {
        InitializeWindowRendering();
        var root = (Grid)CreateScene(flowDirection);
        root.Height = 270;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var home = ribbon.Tabs[0];
        home.Groups.Clear();
        var cases = new List<(RibbonSplitButton Split, bool HoverArrow)>();
        foreach (var layout in new[] { RibbonSplitButtonLayout.Horizontal, RibbonSplitButtonLayout.Vertical })
        foreach (bool arrow in new[] { false, true })
        {
            var split = new RibbonSplitButton { Header = "Split", Layout = layout, Size = RibbonControlSize.Large,
                LargeIcon = Icon("M4,2 L12,2 L12,5 L14,5 L14,15 L2,15 L2,5 L4,5 Z") };
            var group = new RibbonGroup { Header = $"{layout} / {(arrow ? "arrow" : "primary")}", CanResize = false };
            group.Items.Add(split);
            home.Groups.Add(group);
            cases.Add((split, arrow));
        }
        root.Measure(new Size(Width, 270));
        root.Arrange(new Rect(0, 0, Width, 270));
        root.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        foreach (var item in cases)
            ForceState(Assert.IsAssignableFrom<ButtonBase>(item.Split.Template.FindName(
                item.HoverArrow ? "PART_Toggle" : "PART_Primary", item.Split)),
                typeof(UIElement), "IsMouseOverPropertyKey", true);
        return root;
    }

    private static FrameworkElement CreateOffice2010ButtonStateScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        Assert.Single(root.Children);
        var ribbon = Assert.IsType<Ribbon>(root.Children[0]);
        var home = Assert.IsType<RibbonTab>(ribbon.Tabs[0]);

        var stateGroup = new RibbonGroup { Header = "States" };
        stateGroup.Items.Add(new RibbonToggleButton
        {
            Header = "Checked",
            Size = RibbonControlSize.Large,
            Icon = Icon("M3,8 L7,12 L14,3"),
            LargeIcon = Icon("M3,8 L7,12 L14,3"),
            IsChecked = true,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        });
        stateGroup.Items.Add(new RibbonDropDownButton
        {
            Header = "Drop",
            Size = RibbonControlSize.Large,
            Icon = Icon("M3,5 L8,10 L13,5"),
            LargeIcon = Icon("M3,5 L8,10 L13,5"),
            IsDropDownOpen = true,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        });
        stateGroup.Items.Add(new RibbonSplitButton
        {
            Header = "Split",
            Size = RibbonControlSize.Large,
            Icon = Icon("M3,3 L13,3 L13,13 L3,13 Z"),
            LargeIcon = Icon("M3,3 L13,3 L13,13 L3,13 Z"),
            IsDropDownOpen = true,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        });
        home.Groups.Add(stateGroup);

        var backstage = new Backstage { Design = RibbonBackstageDesign.Classic2010 };
        backstage.Items.Add(new BackstageTabItem { Header = "Info" });
        ribbon.Backstage = backstage;
        ribbon.IsBackstageOpen = true;
        return root;
    }

    private static FrameworkElement CreateOffice2010MergedBackstageTabScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var source = new RibbonMergeSource();
        var chartDesign = new RibbonTab
        {
            Header = "Chart Design",
            IsContextual = true,
            ContextualColor = new SolidColorBrush(Color.FromRgb(0x1F, 0x7A, 0x4D)),
        };
        chartDesign.Groups.Add(new RibbonGroup { Header = "Chart" });
        source.Tabs.Add(chartDesign);

        Assert.True(ribbon.Merge(source));
        ribbon.SelectedTab = chartDesign;
        var backstage = new Backstage { Design = RibbonBackstageDesign.Classic2010 };
        backstage.Items.Add(new BackstageTabItem { Header = "Info" });
        ribbon.Backstage = backstage;
        ribbon.IsBackstageOpen = true;
        return root;
    }

    private static FrameworkElement CreateInputControlsScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var home = Assert.IsType<RibbonTab>(ribbon.Tabs[0]);

        var checks = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new RibbonCheckBox { Header = "Checked", IsChecked = true },
                new RibbonCheckBox { Header = "Unchecked" },
                new RibbonCheckBox { Header = "Indeterminate", IsThreeState = true, IsChecked = null },
            },
        };
        var radios = new StackPanel
        {
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new RibbonRadioButton { Header = "Selected", GroupName = "SnapshotDensity", IsChecked = true },
                new RibbonRadioButton { Header = "Unselected", GroupName = "SnapshotDensity" },
                new RibbonRadioButton { Header = "Disabled", GroupName = "SnapshotDensity", IsEnabled = false },
            },
        };
        var textBoxes = new StackPanel
        {
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new RibbonTextBox { Header = "Editable", InputWidth = 76, Text = "RibbonKit" },
                new RibbonTextBox { Header = "Read only", InputWidth = 76, Text = "Select me", IsReadOnly = true },
                new RibbonTextBox { Header = "Disabled", InputWidth = 76, Text = "Unavailable", IsEnabled = false },
            },
        };
        var options = new RibbonGroup { Header = "Inputs" };
        options.Items.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { checks, radios, textBoxes },
        });
        home.Groups.Add(options);
        return root;
    }

    private static FrameworkElement CreateQuickAccessCustomizeScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        root.Children.Clear();

        root.Children.Add(new RibbonQuickAccessPage
        {
            Ribbon = ribbon,
            Margin = new Thickness(8),
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        });
        return root;
    }

    private static FrameworkElement CreateBidirectionalBackstageScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Height = BackstageHostHeight;
        root.Children.Clear();
        root.Language = XmlLanguage.GetLanguage("ar-SA");

        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = "تقرير الإصدار — RibbonKit 2026",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 10),
        });
        content.Children.Add(new TextBlock
        {
            Text = "تقرير ربع سنوي — Quarterly report — ٢٠٢٦",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
        });
        content.Children.Add(new TextBlock
        {
            Text = "Report-2026-Q3.docx",
            FlowDirection = FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left,
            FontFamily = new FontFamily("Consolas"),
        });

        var backstage = new Backstage
        {
            Design = RibbonBackstageDesign.Modern,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        backstage.Items.Add(new BackstageTabItem
        {
            Header = "معلومات — Info",
            Content = content,
        });
        backstage.Items.Add(new BackstageTabItem { Header = "Recent — الأخيرة" });
        backstage.Items.Add(new BackstageTabItem { Header = "خيارات — Options" });
        backstage.SelectedIndex = 0;

        root.Children.Add(backstage);
        return root;
    }

    private static FrameworkElement CreateOffice2010BackstageShellScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Height = BackstageHostHeight;
        root.Children.Clear();

        var backstage = new Backstage
        {
            Design = RibbonBackstageDesign.Classic2010,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        backstage.Items.Add(new BackstageTabItem
        {
            Header = "Info",
            Content = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Information",
                        FontSize = 24,
                        FontWeight = FontWeights.Light,
                        Margin = new Thickness(0, 0, 0, 10),
                    },
                    new TextBlock
                    {
                        Text = "RibbonKit document",
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                    },
                },
            },
        });
        backstage.Items.Add(new BackstageTabItem { Header = "Recent" });
        backstage.Items.Add(new BackstageTabItem { Header = "New" });
        backstage.SelectedIndex = 0;

        root.Children.Add(backstage);
        return root;
    }

    private static FrameworkElement CreateClassicBackstageShellScene(FlowDirection flowDirection) =>
        CreateClassicBackstageShellScene(flowDirection, "Dark Gray Backstage", BackstageHostHeight);

    private static FrameworkElement CreateClassicBackstageShellScene(FlowDirection flowDirection, string pageHeading, int height)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Height = height;
        root.Children.Clear();

        var backstage = new Backstage
        {
            Design = RibbonBackstageDesign.Classic,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        backstage.Items.Add(new BackstageTabItem
        {
            Header = "Info",
            Content = new TextBlock
            {
                Text = pageHeading,
                FontSize = 24,
                FontWeight = FontWeights.Light,
            },
        });
        backstage.Items.Add(new BackstageTabItem { Header = "New" });
        backstage.Items.Add(new BackstageTabItem { Header = "Open" });
        backstage.SelectedIndex = 0;
        root.Children.Add(backstage);
        return root;
    }

    private static FrameworkElement CreateFlat2024BackstageScene(FlowDirection flowDirection)
    {
        InitializeWindowRendering();
        return CreateModernBackstageShellScene(flowDirection);
    }

    private static FrameworkElement CreateFlat2024MessageBarScene(FlowDirection flowDirection)
    {
        InitializeWindowRendering();
        return CreateMessageBarStackScene(flowDirection);
    }

    private static FrameworkElement CreateFlat2024BackstageWindowScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateFlat2024BackstageScene(flowDirection);
        var backstage = Assert.IsType<Backstage>(Assert.Single(root.Children));
        root.Children.Clear();
        root.Height = double.NaN;
        var ribbon = new Ribbon { Backstage = backstage };
        ribbon.Tabs.Add(new RibbonTab { Header = "Home" });
        root.Children.Add(ribbon);
        var window = new RibbonWindow
        {
            Title = "RibbonKit", TitleBarContent = new TextBlock { Text = "RibbonKit", Margin = new Thickness(12, 0, 0, 0) },
            Content = root, Width = Width, Height = 390, FlowDirection = flowDirection,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false,
            UseLayoutRounding = true, SnapsToDevicePixels = true,
        };
        try
        {
            window.Show();
            ribbon.IsBackstageOpen = true;
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
            Assert.True(backstage.ActualHeight > 200);
            return Assert.IsType<Grid>(window.Template.FindName("PhysicalWindowFrameHost", window));
        }
        catch { window.Close(); throw; }
    }

    private static FrameworkElement CreateOffice2021RibbonScene(FlowDirection flowDirection,
        bool minimized = false, bool withMessage = false, bool withLowerQat = false)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Height = double.NaN;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        root.Children.Clear();
        if (withLowerQat)
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
        else
            ribbon.QuickAccessItems.Clear();
        ribbon.Backstage = new Backstage();
        if (withMessage)
            ribbon.MessageBar = new RibbonMessageBar
            {
                Items = { new RibbonMessage { Title = "Protected View", Message = "Review before editing." } },
            };
        var title = new TextBlock
        {
            Text = "RibbonKit",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "RibbonKit.Brushes.TitleBar.Foreground");
        var caption = new Border { Child = title };
        caption.SetResourceReference(FrameworkElement.HeightProperty, "RibbonKit.Metrics.WindowFrame.CaptionHeight");
        caption.SetResourceReference(Border.BackgroundProperty, "RibbonKit.Brushes.TitleBar.Background");
        DockPanel.SetDock(caption, Dock.Top);
        root.Children.Add(new DockPanel { Children = { caption, ribbon } });
        if (minimized)
        {
            // Realize the body before setting the state so the runtime can collapse it.
            root.Measure(new Size(Width, Height));
            ribbon.IsMinimized = true;
            var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
            Assert.Equal(Visibility.Collapsed,
                Assert.IsType<Border>(tabs.Template.FindName("ContentHost", tabs)).Visibility);
        }
        return root;
    }

    private static FrameworkElement CreateModernBackstageShellScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Height = BackstageHostHeight;
        root.Children.Clear();

        var backstage = new Backstage
        {
            Design = RibbonBackstageDesign.Modern,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        backstage.Items.Add(new BackstageTabItem
        {
            Header = "Home",
            Content = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Good morning",
                        FontSize = 24,
                        FontWeight = FontWeights.Light,
                        Margin = new Thickness(0, 0, 0, 10),
                    },
                    new TextBlock
                    {
                        Text = "New document",
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                    },
                },
            },
        });
        backstage.Items.Add(new BackstageTabItem { Header = "New" });
        backstage.Items.Add(new BackstageTabItem { Header = "Open" });
        backstage.SelectedIndex = 0;

        root.Children.Add(backstage);
        return root;
    }

    private static FrameworkElement CreateColoredTitleBarScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Children.Clear();

        var titleBar = new Border
        {
            Height = 44,
            VerticalAlignment = VerticalAlignment.Top,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
            Child = new TextBlock
            {
                Text = "RibbonKit Showcase",
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        titleBar.SetResourceReference(
            Border.BackgroundProperty,
            "RibbonKit.Brushes.TitleBar.Background");
        root.Children.Add(titleBar);
        return root;
    }

    private static FrameworkElement CreateQatScene(FlowDirection flowDirection,
        bool minimized = false, bool message = false, bool tabRow = false)
    {
        // Focused selections can reach this disconnected fixture before any
        // native window initializes WPF's text and pixel-rounding behavior.
        InitializeWindowRendering();
        var root = (Grid)CreateMessageBarStackScene(flowDirection);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        ribbon.MessageBar!.Items.Clear();
        if (message)
            ribbon.MessageBar.Items.Add(new RibbonMessage { Title = "NOTICE", Message = "Review this document before editing." });
        ribbon.QuickAccessItems.Clear();
        var group = ribbon.Tabs[0].Groups[0];
        var save = Button("Save", RibbonControlSize.Small, Icon("M3,3 L13,3 L13,13 L3,13 Z"));
        var dropdown = new RibbonDropDownButton { Header = "Select", Icon = Icon("M2,8 L6,12 L14,3") };
        var split = new RibbonSplitButton { Header = "Paste", Icon = Icon("M4,2 L12,2 L12,5 L14,5 L14,15 L2,15 L2,5 L4,5 Z") };
        group.Items.Add(save);
        group.Items.Add(dropdown);
        group.Items.Add(split);
        Assert.True(ribbon.AddToQuickAccess(save));
        Assert.True(ribbon.AddToQuickAccess(dropdown));
        Assert.True(ribbon.AddToQuickAccess(split));
        if (tabRow)
        {
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TabRow;
            ribbon.QuickAccessMaxWidth = 45;
        }
        if (minimized)
            RealizeMinimizedRibbon(root, ribbon);
        return root;
    }

    private static void RealizeMinimizedRibbon(Grid root, Ribbon ribbon)
    {
        // Body collapse is synchronized on Loaded. Realize in a test window before
        // detaching for bitmap capture; setting IsMinimized in a disconnected tree
        // changes drawer triggers but leaves the body visible and is a false scene.
        root.Children.Remove(ribbon);
        var window = new Window { Content = ribbon, Width = Width, Height = 350,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            ribbon.IsMinimized = true;
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
            var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
            Assert.Equal(Visibility.Collapsed,
                Assert.IsType<Border>(tabs.Template.FindName("ContentHost", tabs)).Visibility);
            window.Content = null;
            root.Children.Add(ribbon);
        }
        finally { window.Close(); }
    }

    private static FrameworkElement CreateCrystalMessageScene(FlowDirection flowDirection, bool minimized = false)
    {
        var root = (Grid)CreateMessageBarStackScene(flowDirection);
        root.Height = 350;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TabRow;
        var second = Assert.IsType<RibbonMessage>(ribbon.MessageBar!.Items[1]);
        second.Message = "Macros have been disabled. Review the document settings and its source before allowing embedded content to run.";
        if (minimized)
            RealizeMinimizedRibbon(root, ribbon);
        return root;
    }

    private static FrameworkElement CreateMessageBarStackScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Children.Clear();
        root.Height = 270;

        var messageBar = new RibbonMessageBar
        {
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        messageBar.Items.Add(new RibbonMessage
        {
            Title = "PROTECTED VIEW",
            Message = "Files from the Internet can contain viruses. It is safer to stay in Protected View.",
            ActionContent = "Enable Editing",
        });
        messageBar.Items.Add(new RibbonMessage
        {
            Title = "SECURITY NOTICE",
            Message = "Macros have been disabled in this document.",
            ActionContent = "Review Settings",
        });

        var ribbon = new Ribbon
        {
            MessageBar = messageBar,
            QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon,
            VerticalAlignment = VerticalAlignment.Top,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        var home = new RibbonTab { Header = "Home" };
        var clipboard = new RibbonGroup { Header = "Clipboard" };
        clipboard.Items.Add(new RibbonButton { Header = "Paste", Size = RibbonControlSize.Large });
        clipboard.Items.Add(new RibbonButton { Header = "Copy", Size = RibbonControlSize.Small });
        home.Groups.Add(clipboard);
        ribbon.Tabs.Add(home);
        ribbon.Tabs.Add(new RibbonTab { Header = "Insert" });
        ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save", Size = RibbonControlSize.Small });
        ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Undo", Size = RibbonControlSize.Small });

        root.Children.Add(ribbon);
        return root;
    }

    private static FrameworkElement CreateApplicationMenuScene(FlowDirection flowDirection)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Children.Clear();

        root.Children.Add(CreateApplicationMenu());
        return root;
    }

    private static FrameworkElement CreateApplicationMenuMessageBarScene(FlowDirection flowDirection)
        => CreateApplicationMenuMessageBarScene(
            flowDirection,
            RibbonApplicationButtonShape.Tab);

    private static FrameworkElement CreateOrbApplicationMenuMessageBarScene(
        FlowDirection flowDirection)
        => CreateApplicationMenuMessageBarScene(
            flowDirection,
            RibbonApplicationButtonShape.Orb);

    private static void AssertApplicationButtonMarginResourceSurvivesOrbRoundTrip()
    {
        var root = (Grid)CreateApplicationMenuMessageBarScene(
            FlowDirection.LeftToRight,
            RibbonApplicationButtonShape.Orb);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var size = new Size(Width, 360);

        // Realize the open 2007 menu first so the real orb takes the outer-host path. Closing it
        // must preserve the button's DynamicResource expression: Office 2019/2024 both replace
        // this 2007 margin with 8,4,2,0 during a live theme switch.
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        var button = Assert.IsAssignableFrom<FrameworkElement>(
            FindDescendantByName(root, "PART_ApplicationButton"));
        Assert.Equal(new Thickness(2d, 2d, 2d, 0d), button.Margin);

        ribbon.SetCurrentValue(Ribbon.IsBackstageOpenProperty, false);
        ribbon.ApplicationButtonShape = RibbonApplicationButtonShape.Tab;
        var modernMargin = new Thickness(8d, 4d, 2d, 0d);
        ribbon.Resources["RibbonKit.Metrics.ApplicationButtonMargin"] = modernMargin;
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();

        Assert.Equal(modernMargin, button.Margin);
    }

    private static void AssertOrbApplicationMenuKeepsRibbonLayoutStable()
    {
        var root = (Grid)CreateApplicationMenuMessageBarScene(
            FlowDirection.LeftToRight,
            RibbonApplicationButtonShape.Orb);
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var size = new Size(Width, 360);

        ribbon.SetCurrentValue(Ribbon.IsBackstageOpenProperty, false);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        double closedHeight = ribbon.ActualHeight;
        double closedBodyTop = DescendantTop(ribbon, "ContentHost");
        double closedQatTop = DescendantTop(ribbon, "QatBelowHost");
        double closedMessageTop = DescendantTop(ribbon, "MessageBarHost");
        Point closedButtonOrigin = DescendantOrigin(ribbon, "PART_ApplicationButton");

        ribbon.SetCurrentValue(Ribbon.IsBackstageOpenProperty, true);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();

        Assert.Equal(closedHeight, ribbon.ActualHeight, 6);
        Assert.Equal(closedBodyTop, DescendantTop(ribbon, "ContentHost"), 6);
        Assert.Equal(closedQatTop, DescendantTop(ribbon, "QatBelowHost"), 6);
        Assert.Equal(closedMessageTop, DescendantTop(ribbon, "MessageBarHost"), 6);
        Point openButtonOrigin = DescendantOrigin(ribbon, "PART_ApplicationButton");
        Assert.Equal(closedButtonOrigin.X, openButtonOrigin.X, 6);
        Assert.Equal(closedButtonOrigin.Y, openButtonOrigin.Y, 6);
    }

    private static double DescendantTop(FrameworkElement ancestor, string descendantName)
        => DescendantOrigin(ancestor, descendantName).Y;

    private static Point DescendantOrigin(FrameworkElement ancestor, string descendantName)
    {
        var descendant = Assert.IsAssignableFrom<FrameworkElement>(
            FindDescendantByName(ancestor, descendantName));
        return descendant.TransformToAncestor(ancestor).Transform(default(Point));
    }

    private static FrameworkElement CreateApplicationMenuMessageBarScene(
        FlowDirection flowDirection,
        RibbonApplicationButtonShape applicationButtonShape)
    {
        var root = (Grid)CreateScene(flowDirection);
        root.Children.Clear();
        root.Height = 360;

        var messageBar = new RibbonMessageBar
        {
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        messageBar.Items.Add(new RibbonMessage
        {
            Title = "PROTECTED VIEW",
            Message = "Files from the Internet can contain viruses.",
            ActionContent = "Enable Editing",
        });

        RibbonApplicationMenu menu = CreateApplicationMenu();
        menu.Height = 300;

        var ribbon = new Ribbon
        {
            ApplicationMenu = menu,
            ApplicationButtonShape = applicationButtonShape,
            MessageBar = messageBar,
            QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon,
            IsBackstageOpen = true,
            VerticalAlignment = VerticalAlignment.Top,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        var home = new RibbonTab { Header = "Home" };
        var clipboard = new RibbonGroup { Header = "Clipboard" };
        clipboard.Items.Add(new RibbonButton { Header = "Paste", Size = RibbonControlSize.Large });
        clipboard.Items.Add(new RibbonButton { Header = "Copy", Size = RibbonControlSize.Small });
        home.Groups.Add(clipboard);
        ribbon.Tabs.Add(home);
        ribbon.Tabs.Add(new RibbonTab { Header = "Insert" });
        ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save", Size = RibbonControlSize.Small });
        ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Undo", Size = RibbonControlSize.Small });

        root.Children.Add(ribbon);
        return root;
    }

    private static RibbonApplicationMenu CreateApplicationMenu()
    {

        var heading = new TextBlock
        {
            Text = "Recent Documents",
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(2, 0, 0, 5),
        };
        heading.SetResourceReference(
            TextBlock.ForegroundProperty,
            "RibbonKit.Brushes.ApplicationMenu.HeadingForeground");

        var defaultPage = new StackPanel();
        defaultPage.Children.Add(heading);
        defaultPage.Children.Add(new RibbonApplicationMenuPaneItem { Content = "1  Quarterly report.docx" });
        defaultPage.Children.Add(new RibbonApplicationMenuPaneItem { Content = "2  Meeting notes.docx" });

        var footer = new StackPanel { Orientation = Orientation.Horizontal };
        footer.Children.Add(new RibbonApplicationMenuButton { Content = "Options" });
        footer.Children.Add(new RibbonApplicationMenuButton { Content = "Exit" });

        var menu = new RibbonApplicationMenu
        {
            DefaultContent = defaultPage,
            DefaultHeader = "Recent Documents",
            FooterContent = footer,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        menu.Items.Add(new RibbonApplicationMenuItem { Header = "New" });
        menu.Items.Add(new RibbonApplicationMenuItem { Header = "Open" });

        return menu;
    }


    private static FrameworkElement CreateCrystalContextualScene(FlowDirection direction, bool dark, Color? tint = null)
    {
        var root = (Grid)CreateScene(direction);
        root.Resources.MergedDictionaries.Add(ThemeManager.CreatePalette(RibbonTheme.CrystalLight, tint, dark));
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var picture = new RibbonTab { Header = "Picture Format", MinWidth = 130,
            IsContextual = true, ContextualColor = Brushes.Teal };
        var table = new RibbonTab { Header = "Table Design", MinWidth = 120,
            IsContextual = true, ContextualColor = Brushes.Purple };
        var group = new RibbonGroup { Header = "Picture tools" };
        group.Items.Add(Button("Crop", RibbonControlSize.Large, Icon("M3,1 V13 H15 M1,3 H13 V15")));
        group.Items.Add(new RibbonTextBox { Header = "Name", Text = "Keep this picture", InputWidth = 130 });
        group.Items.Add(new RibbonCheckBox { Header = "Lock aspect", IsChecked = true });
        picture.Groups.Add(group);
        table.Groups.Add(new RibbonGroup { Header = "Table tools" });
        ribbon.Tabs.Add(picture);
        ribbon.Tabs.Add(table);
        ribbon.SelectedTab = picture;
        // Keep this fixture connected through bitmap rendering so the real marker
        // placement, label measurement and RTL transform remain live.
        var captureWindow = new Window { Content = root, Width = Width + 16, Height = 310,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            captureWindow.Show();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            captureWindow.UpdateLayout();
            var chrome = Assert.IsType<Border>(table.Template.FindName("HeaderChrome", table));
            ForceState(chrome, typeof(UIElement), "IsMouseOverPropertyKey", true);
            Assert.IsType<RadialGradientBrush>(((Border)picture.Template.FindName("HeaderChrome", picture)).Background);
            var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
            var marker = Assert.IsType<System.Windows.Shapes.Rectangle>(tabs.Template.FindName("PART_TabMarker", tabs));
            Assert.IsType<DrawingBrush>(marker.Fill);
            Assert.True(marker.Width > 0 && marker.Opacity > 0);
            return root;
        }
        catch
        {
            captureWindow.Close();
            throw;
        }
    }

    private static FrameworkElement CreateCrystalUtilityScene(FlowDirection direction)
    {
        // Isolated selections may reach this disconnected fixture before any
        // native window. Settle WPF's renderer before its first measurement.
        InitializeWindowRendering();
        var root = (Grid)CreateScene(direction);
        root.Height = 350;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        ribbon.QuickAccessMaxWidth = 50;
        for (int i = 0; i < 6; i++)
            ribbon.QuickAccessItems.Add(Button(null, RibbonControlSize.Small, Icon("M2,2 L12,12 M12,2 L2,12")));
        ribbon.ShowMergedCaption(null, "Document");
        var modalRibbon = new Ribbon { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 175, 0, 0) };
        var modal = new RibbonTab { Header = "Print Preview", IsModal = true, CloseButtonText = "Close Preview" };
        modalRibbon.Tabs.Add(modal);
        modalRibbon.EnterModal(modal);
        root.Children.Add(modalRibbon);
        var samples = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 225, 0, 0) };
        var bars = new List<ScrollBar>();
        foreach (var state in new[] { "Idle", "Hover", "Pressed / drag" })
        {
            var sample = new Grid { Width = 225, Height = 100, Margin = new Thickness(8, 0, 8, 0) };
            var label = new TextBlock { Text = state, Margin = new Thickness(8), FontSize = 13 };
            label.SetResourceReference(TextBlock.ForegroundProperty, "RibbonKit.Brushes.Text.Primary");
            sample.Children.Add(label);
            foreach (var orientation in new[] { Orientation.Vertical, Orientation.Horizontal })
            {
                var bar = new ScrollBar { Orientation = orientation, Minimum = 0, Maximum = 100, Value = 32, ViewportSize = 25,
                    HorizontalAlignment = orientation == Orientation.Vertical ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
                    VerticalAlignment = orientation == Orientation.Vertical ? VerticalAlignment.Stretch : VerticalAlignment.Bottom,
                    Margin = orientation == Orientation.Vertical ? new Thickness(0, 0, 0, 14) : new Thickness(0, 0, 14, 0) };
                sample.Children.Add(bar);
                bars.Add(bar);
            }
            samples.Children.Add(sample);
        }
        root.Children.Add(samples);
        Panel.SetZIndex(samples, 100);
        root.Measure(new Size(Width, 350));
        root.Arrange(new Rect(0, 0, Width, 350));
        root.UpdateLayout();
        var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
        var minimize = Assert.IsAssignableFrom<ToggleButton>(tabs.Template.FindName("MinimizeToggle", tabs));
        ForceState(minimize, typeof(UIElement), "IsMouseOverPropertyKey", true);
        ForceState(minimize, typeof(ButtonBase), "IsPressedPropertyKey", true);
        var qat = Assert.IsType<RibbonQuickAccessToolBar>(tabs.Template.FindName("QatTabRowHost", tabs));
        var overflow = Assert.IsType<ToggleButton>(qat.Template.FindName("PART_OverflowButton", qat));
        overflow.IsChecked = true;
        foreach (string name in new[] { "PART_TabScroll", "PART_ContentScroll" })
        {
            var scroll = Assert.IsType<RibbonKit.Layout.RibbonScrollContentHost>(tabs.Template.FindName(name, tabs));
            var arrows = ((Grid)VisualTreeHelper.GetParent(scroll)).Children.OfType<RepeatButton>().ToArray();
            Assert.Equal(2, arrows.Length);
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i].Visibility = Visibility.Visible;
                arrows[i].ApplyTemplate();
                ForceState(arrows[i], typeof(UIElement), "IsMouseOverPropertyKey", i == 1);
            }
        }
        foreach (var caption in UtilityDescendants<Button>(tabs).Where(b => b.Command == ribbon.MergedCaptionCommand))
            ForceState(caption, typeof(UIElement), "IsMouseOverPropertyKey", true);
        var modalTabs = Assert.IsType<RibbonTabControl>(modalRibbon.Template.FindName("TabControlHost", modalRibbon));
        var close = Assert.IsType<Button>(modalTabs.Template.FindName("PART_ModalClose", modalTabs));
        ForceState(close, typeof(UIElement), "IsMouseOverPropertyKey", true);
        for (int i = 0; i < bars.Count; i++)
        {
            var thumb = Assert.IsType<Thumb>(bars[i].Template.FindName("Thumb", bars[i]));
            if (i >= 2) ForceState(thumb, typeof(UIElement), "IsMouseOverPropertyKey", true);
            if (i >= 4) ForceState(thumb, typeof(Thumb), "IsDraggingPropertyKey", true);
            var arrow = Assert.IsType<RepeatButton>(bars[i].Template.FindName("IncreaseButton", bars[i]));
            if (i >= 2) ForceState(arrow, typeof(UIElement), "IsMouseOverPropertyKey", true);
            if (i >= 4) ForceState(arrow, typeof(ButtonBase), "IsPressedPropertyKey", true);
        }
        return root;
    }

    private static void ForceState(DependencyObject owner, Type type, string name, bool value) =>
        owner.SetValue(Assert.IsType<DependencyPropertyKey>(type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)), value);

    private static IEnumerable<T> UtilityDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in UtilityDescendants<T>(child)) yield return nested;
        }
    }

    private static FrameworkElement CreateCrystalApplicationMenuScene(FlowDirection direction, string state)
    {
        InitializeWindowRendering();
        var root = (Grid)CreateApplicationMenuMessageBarScene(direction, RibbonApplicationButtonShape.Tab);
        root.Height = 400;
        if (state == "narrow") root.Width = 420;
        var ribbon = Assert.IsType<Ribbon>(Assert.Single(root.Children));
        var menu = Assert.IsType<RibbonApplicationMenu>(ribbon.ApplicationMenu);
        var savePane = new StackPanel();
        savePane.Children.Add(new RibbonApplicationMenuPaneItem { Content = "Document", Description = "Save a copy in this format." });
        savePane.Children.Add(new RibbonApplicationMenuPaneItem { Content = "Template", IsEnabled = false });
        var split = new RibbonApplicationMenuItem { Header = "Save As", IsSplit = true,
            PaneHeader = "Save a copy", Content = savePane };
        var print = new RibbonApplicationMenuItem { Header = "Print", IsSplit = false,
            PaneHeader = "Print options", Content = new RibbonApplicationMenuPaneItem { Content = "Quick Print" } };
        menu.Items.Add(split);
        menu.Items.Add(new RibbonApplicationMenuSeparator());
        menu.Items.Add(print);
        if (state == "minimized") RealizeMinimizedRibbon(root, ribbon);
        ribbon.IsBackstageOpen = true;
        root.Measure(new Size(root.Width, root.Height));
        root.Arrange(new Rect(0, 0, root.Width, root.Height));
        root.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        if (state is "split" or "dropdown")
        {
            var item = state == "split" ? split : print;
            var arrow = Assert.IsType<Button>(item.Template.FindName("PART_Arrow", item));
            arrow.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Same(item, menu.ActiveItem);
        }
        Assert.True(ribbon.IsApplicationMenuOpen);
        if (state == "pressed")
        {
            var item = Assert.IsType<RibbonApplicationMenuItem>(menu.Items[0]);
            ForceState(Assert.IsType<Button>(item.Template.FindName("PART_Primary", item)),
                typeof(ButtonBase), "IsPressedPropertyKey", true);
        }
        Assert.Equal((CornerRadius)menu.FindResource("RibbonKit.Metrics.ApplicationMenuCornerRadius"),
            Assert.IsType<Border>(menu.Template.FindName("Frame", menu)).CornerRadius);
        return root;
    }

    private static DependencyObject? FindDescendantByName(
        DependencyObject root,
        string name)
    {
        if (root is FrameworkElement element && element.Name == name)
        {
            return element;
        }

        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int index = 0; index < count; index++)
        {
            DependencyObject? match = FindDescendantByName(
                VisualTreeHelper.GetChild(root, index),
                name);
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }

    private static RibbonButton Button(string? header, RibbonControlSize size, ImageSource icon) =>
        new()
        {
            Header = header,
            Size = size,
            Icon = icon,
            LargeIcon = icon,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };

    private static ImageSource Icon(string geometryData)
    {
        var geometry = Geometry.Parse(geometryData);
        RibbonTheme theme = ThemeManager.CurrentTheme ?? RibbonTheme.Office2024;
        bool lightGlyph = ThemeManager.IsDarkMode
            && theme is RibbonTheme.Office2013 or RibbonTheme.Office2019 or RibbonTheme.Office2024 or RibbonTheme.Office2024Flat;
        Color foreground = lightGlyph
            ? Color.FromRgb(0xD0, 0xD0, 0xD0)
            : Color.FromRgb(0x44, 0x54, 0x6A);
        var pen = new Pen(new SolidColorBrush(foreground), 1.35)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        var drawing = new GeometryDrawing(null, pen, geometry);
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    private static SnapshotComparison Compare(BitmapSource expected, BitmapSource actual)
    {
        if (expected.PixelWidth != actual.PixelWidth || expected.PixelHeight != actual.PixelHeight)
        {
            return new SnapshotComparison(
                false,
                $"expected {expected.PixelWidth}x{expected.PixelHeight}, " +
                $"rendered {actual.PixelWidth}x{actual.PixelHeight}");
        }

        byte[] expectedPixels = Pixels(expected);
        byte[] actualPixels = Pixels(actual);
        long absoluteDifference = 0;
        int significantPixels = 0;
        int pixelCount = expected.PixelWidth * expected.PixelHeight;

        for (int offset = 0; offset < expectedPixels.Length; offset += 4)
        {
            int greatestChannelDifference = 0;
            for (int channel = 0; channel < 4; channel++)
            {
                int difference = Math.Abs(expectedPixels[offset + channel] - actualPixels[offset + channel]);
                absoluteDifference += difference;
                greatestChannelDifference = Math.Max(greatestChannelDifference, difference);
            }

            if (greatestChannelDifference > 8)
            {
                significantPixels++;
            }
        }

        double significantRatio = (double)significantPixels / pixelCount;
        double meanChannelDifference = (double)absoluteDifference / (pixelCount * 4);
        bool passed = significantRatio <= 0.001 && meanChannelDifference <= 0.05;
        return new SnapshotComparison(
            passed,
            $"{significantPixels:N0} significant pixels ({significantRatio:P3}); " +
            $"mean channel difference {meanChannelDifference:F4}");
    }

    private static BitmapSource CreateDifference(BitmapSource expected, BitmapSource actual)
    {
        if (expected.PixelWidth != actual.PixelWidth || expected.PixelHeight != actual.PixelHeight)
        {
            return actual;
        }

        byte[] left = Pixels(expected);
        byte[] right = Pixels(actual);
        byte[] difference = new byte[left.Length];
        for (int offset = 0; offset < left.Length; offset += 4)
        {
            for (int channel = 0; channel < 3; channel++)
            {
                difference[offset + channel] = (byte)Math.Min(
                    byte.MaxValue,
                    Math.Abs(left[offset + channel] - right[offset + channel]) * 6);
            }

            difference[offset + 3] = byte.MaxValue;
        }

        BitmapSource bitmap = BitmapSource.Create(
            expected.PixelWidth,
            expected.PixelHeight,
            expected.DpiX,
            expected.DpiY,
            PixelFormats.Bgra32,
            null,
            difference,
            expected.PixelWidth * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource LoadPng(string path)
    {
        using var stream = File.OpenRead(path);
        BitmapFrame frame = BitmapFrame.Create(
            stream,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad);
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Pbgra32, null, 0d);
        converted.Freeze();
        return converted;
    }

    private static void SavePng(BitmapSource bitmap, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private static byte[] Pixels(BitmapSource bitmap)
    {
        int stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    private static bool ShouldUpdateSnapshots()
    {
        string? value = Environment.GetEnvironmentVariable("RIBBONKIT_UPDATE_SNAPSHOTS");
        return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RibbonKit.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"Could not find RibbonKit.sln above {AppContext.BaseDirectory}.");
    }

    private sealed record SnapshotComparison(bool Passed, string Message);

    private static class SnapshotThread
    {
        // The full matrix renders every scene twice and now includes real caption windows.
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);

        public static void Run(Action body)
        {
            ExceptionDispatchInfo? failure = null;
            var thread = new Thread(() =>
            {
                IntPtr previousDpi = IntPtr.Zero;
                try
                {
                    // Canonicalize only this owned capture thread. Otherwise native window
                    // metrics and pixel-fitted glyphs retain the machine's desktop DPI,
                    // despite SetRootDpi selecting an explicit snapshot scale.
                    previousDpi = SetThreadDpiAwarenessContext(new IntPtr(-1));
                    if (previousDpi == IntPtr.Zero)
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    body();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
                finally
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                    if (previousDpi != IntPtr.Zero) SetThreadDpiAwarenessContext(previousDpi);
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();

            if (!thread.Join(Timeout))
            {
                throw new TimeoutException(
                    $"The visual snapshot did not finish within {Timeout.TotalSeconds:0} seconds.");
            }

            failure?.Throw();
        }
    }
}
