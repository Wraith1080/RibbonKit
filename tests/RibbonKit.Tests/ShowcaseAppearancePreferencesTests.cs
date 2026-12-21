using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Showcase;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public class ShowcaseAppearancePreferencesTests
{
    [Theory]
    [InlineData(RibbonQuickAccessIconAppearance.WhiteOverlay)]
    [InlineData(RibbonQuickAccessIconAppearance.ColorWithGlow)]
    [InlineData(RibbonQuickAccessIconAppearance.AdaptiveColor)]
    [InlineData(RibbonQuickAccessIconAppearance.Original)]
    [InlineData(RibbonQuickAccessIconAppearance.ForegroundTint)]
    public void Qat_icon_appearance_round_trips(RibbonQuickAccessIconAppearance appearance)
    {
        string json = ShowcaseAppearancePreferencesSerializer.Serialize(
            new ShowcaseAppearancePreferences { QuickAccessIconAppearance = appearance });
        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(appearance, restored.QuickAccessIconAppearance);
    }

    [Fact]
    public void Legacy_preferences_keep_the_white_overlay_default()
    {
        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(
            "{\"schemaVersion\":3,\"accentedTitleBar\":true}", out var restored));
        Assert.Equal(RibbonQuickAccessIconAppearance.WhiteOverlay, restored.QuickAccessIconAppearance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void File_surface_round_trips_independently_of_theme(bool useMenu)
    {
        var surface = useMenu ? ShowcaseFileSurface.ApplicationMenu : ShowcaseFileSurface.Backstage;
        foreach (var theme in Enum.GetValues<RibbonTheme>())
        {
            string json = ShowcaseAppearancePreferencesSerializer.Serialize(
                new ShowcaseAppearancePreferences { Theme = theme, FileSurface = surface });
            Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
            Assert.Equal(theme, restored.Theme);
            Assert.Equal(surface, restored.FileSurface);
        }
    }

    [Fact]
    public void Crystal_light_selection_round_trips_as_a_theme_preference()
    {
        string json = ShowcaseAppearancePreferencesSerializer.Serialize(
            new ShowcaseAppearancePreferences { Theme = RibbonTheme.CrystalLight });

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(RibbonTheme.CrystalLight, restored.Theme);
    }

    [Fact]
    public void Round_trip_preserves_every_appearance_preference()
    {
        var source = new ShowcaseAppearancePreferences
        {
            Theme = RibbonTheme.Office2010,
            Accent = "#107c41",
            DarkMode = true,
            TouchMode = true,
            MotionLevel = RibbonAnimationLevel.Expressive,
            FadeTabContent = true,
            AccentedTitleBar = true,
            QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.ColorWithGlow,
            FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero,
            UseAccentForAeroFrame = true,
            AeroFrameTintIntensity = 0.42,
            BackstageDesign = RibbonBackstageDesign.Classic2010,
            BackstageNavigationLayout = BackstageNavigationItemLayout.IconAboveText,
            BackstageNavigationWidth = 280,
            BackstageTranslucent = true,
            FileSurface = ShowcaseFileSurface.ApplicationMenu,
            Backdrop = ShowcaseBackdropPreference.Acrylic,
            GlassTreatment = true,
        };

        string json = ShowcaseAppearancePreferencesSerializer.Serialize(source);

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(ShowcaseAppearancePreferences.CurrentSchemaVersion, restored.SchemaVersion);
        Assert.Equal(RibbonTheme.Office2010, restored.Theme);
        Assert.Equal("#FF107C41", restored.Accent);
        Assert.True(restored.DarkMode);
        Assert.True(restored.TouchMode);
        Assert.Equal(RibbonAnimationLevel.Expressive, restored.MotionLevel);
        Assert.True(restored.FadeTabContent);
        Assert.True(restored.AccentedTitleBar);
        Assert.Equal(RibbonQuickAccessIconAppearance.ColorWithGlow, restored.QuickAccessIconAppearance);
        Assert.Equal(RibbonWindowFrameAppearance.Office2010Aero, restored.FrameAppearance);
        Assert.True(restored.UseAccentForAeroFrame);
        Assert.Equal(0.42, restored.AeroFrameTintIntensity);
        Assert.Equal(RibbonBackstageDesign.Classic2010, restored.BackstageDesign);
        Assert.Equal(BackstageNavigationItemLayout.IconAboveText, restored.BackstageNavigationLayout);
        Assert.Equal(280d, restored.BackstageNavigationWidth);
        Assert.True(restored.BackstageTranslucent);
        Assert.Equal(ShowcaseFileSurface.ApplicationMenu, restored.FileSurface);
        Assert.Equal(ShowcaseBackdropPreference.Acrylic, restored.Backdrop);
        Assert.True(restored.GlassTreatment);

        Assert.Contains("\"theme\": \"Office2010\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"backdrop\": \"Acrylic\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"frameAppearance\": \"Office2010Aero\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"useAccentForAeroFrame\": true", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"aeroFrameTintIntensity\": 0.42", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Defaults_match_the_factory_showcase_appearance()
    {
        var defaults = new ShowcaseAppearancePreferences();

        Assert.Equal(RibbonTheme.Office2024, defaults.Theme);
        Assert.Null(defaults.Accent);
        Assert.False(defaults.DarkMode);
        Assert.False(defaults.TouchMode);
        Assert.Equal(RibbonAnimationLevel.Subtle, defaults.MotionLevel);
        Assert.False(defaults.FadeTabContent);
        Assert.False(defaults.AccentedTitleBar);
        Assert.Equal(RibbonQuickAccessIconAppearance.WhiteOverlay, defaults.QuickAccessIconAppearance);
        Assert.Equal(RibbonWindowFrameAppearance.Default, defaults.FrameAppearance);
        Assert.False(defaults.UseAccentForAeroFrame);
        Assert.Equal(
            ShowcaseAppearancePreferences.DefaultAeroFrameTintIntensity,
            defaults.AeroFrameTintIntensity);
        Assert.Equal(RibbonBackstageDesign.Modern, defaults.BackstageDesign);
        Assert.Equal(BackstageNavigationItemLayout.Row, defaults.BackstageNavigationLayout);
        Assert.Null(defaults.BackstageNavigationWidth);
        Assert.False(defaults.BackstageTranslucent);
        Assert.Equal(ShowcaseFileSurface.Backstage, defaults.FileSurface);
        Assert.Equal(ShowcaseBackdropPreference.None, defaults.Backdrop);
        Assert.Null(defaults.GlassTreatment);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"schemaVersion\":5}")]
    [InlineData("{\"schemaVersion\":4,\"motionLevel\":99}")]
    [InlineData("{\"schemaVersion\":4,\"quickAccessIconAppearance\":99}")]
    [InlineData("{\"schemaVersion\":4,\"quickAccessIconAppearance\":\"Unknown\"}")]
    [InlineData("{\"schemaVersion\":4,\"backstageNavigationLayout\":99}")]
    [InlineData("{\"schemaVersion\":4,\"backstageNavigationWidth\":0}")]
    [InlineData("{\"schemaVersion\":1,\"theme\":\"FutureTheme\"}")]
    [InlineData("{\"schemaVersion\":2,\"frameAppearance\":\"FutureFrame\"}")]
    [InlineData("{\"schemaVersion\":3,\"aeroFrameTintIntensity\":-0.01}")]
    [InlineData("{\"schemaVersion\":3,\"aeroFrameTintIntensity\":1.01}")]
    [InlineData("{\"schemaVersion\":1,\"accent\":\"blue-ish\"}")]
    public void Invalid_or_unsupported_documents_are_rejected_without_partial_state(string? json)
    {
        Assert.False(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(new ShowcaseAppearancePreferences(), restored);
    }

    [Fact]
    public void Version_one_preferences_migrate_to_the_default_frame_appearance()
    {
        const string json = """
            {
              "schemaVersion": 1,
              "theme": "Office2007",
              "backdrop": "Acrylic"
            }
            """;

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(ShowcaseAppearancePreferences.CurrentSchemaVersion, restored.SchemaVersion);
        Assert.Equal(RibbonTheme.Office2007, restored.Theme);
        Assert.Equal(RibbonAnimationLevel.Subtle, restored.MotionLevel);
        Assert.False(restored.FadeTabContent);
        Assert.Equal(RibbonWindowFrameAppearance.Default, restored.FrameAppearance);
        Assert.False(restored.UseAccentForAeroFrame);
        Assert.Equal(
            ShowcaseAppearancePreferences.DefaultAeroFrameTintIntensity,
            restored.AeroFrameTintIntensity);
        Assert.Equal(ShowcaseBackdropPreference.Acrylic, restored.Backdrop);
    }

    [Fact]
    public void Version_two_frame_preferences_gain_the_default_tint_controls()
    {
        const string json = """
            {
              "schemaVersion": 2,
              "theme": "Office2007",
              "frameAppearance": "Office2007Aero"
            }
            """;

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(ShowcaseAppearancePreferences.CurrentSchemaVersion, restored.SchemaVersion);
        Assert.Equal(RibbonWindowFrameAppearance.Office2007Aero, restored.FrameAppearance);
        Assert.False(restored.UseAccentForAeroFrame);
        Assert.Equal(
            ShowcaseAppearancePreferences.DefaultAeroFrameTintIntensity,
            restored.AeroFrameTintIntensity);
    }

    [Fact]
    public void Glass2007_backstage_choice_round_trips_as_an_appearance_preference()
    {
        var source = new ShowcaseAppearancePreferences
        {
            BackstageDesign = RibbonBackstageDesign.Glass2007,
            BackstageTranslucent = true,
        };

        string json = ShowcaseAppearancePreferencesSerializer.Serialize(source);

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(RibbonBackstageDesign.Glass2007, restored.BackstageDesign);
        Assert.True(restored.BackstageTranslucent);
    }

    [Fact]
    public void Classic2007_backstage_choice_round_trips_without_changing_the_translucency_preference()
    {
        var source = new ShowcaseAppearancePreferences
        {
            BackstageDesign = RibbonBackstageDesign.Classic2007,
            BackstageTranslucent = true,
        };

        string json = ShowcaseAppearancePreferencesSerializer.Serialize(source);

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(RibbonBackstageDesign.Classic2007, restored.BackstageDesign);
        Assert.True(restored.BackstageTranslucent);
    }

    [Theory]
    [InlineData(RibbonBackstageDesign.CrystalSidebar)]
    [InlineData(RibbonBackstageDesign.CrystalFloating)]
    public void Crystal_backstage_layout_choice_round_trips(RibbonBackstageDesign design)
    {
        var source = new ShowcaseAppearancePreferences { BackstageDesign = design };

        string json = ShowcaseAppearancePreferencesSerializer.Serialize(source);

        Assert.True(ShowcaseAppearancePreferencesSerializer.TryDeserialize(json, out var restored));
        Assert.Equal(design, restored.BackstageDesign);
    }

    [Theory]
    [InlineData("#107c41", "#FF107C41")]
    [InlineData("#80107c41", "#80107C41")]
    [InlineData(" #D13438 ", "#FFD13438")]
    [InlineData("red", null)]
    [InlineData("#12345", null)]
    public void Accent_normalization_is_stable(string input, string? expected)
    {
        Assert.Equal(expected, ShowcaseAppearancePreferencesSerializer.NormalizeAccent(input));
    }
}
