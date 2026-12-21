using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Reflection;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;

namespace RibbonKit.Tests;

public class LayoutAnimationTests
{
    [Theory]
    [InlineData(RibbonLayoutMode.Classic, RibbonAnimationLevel.Subtle, 0.75, 160)]
    [InlineData(RibbonLayoutMode.Classic, RibbonAnimationLevel.Expressive, 0.60, 240)]
    [InlineData(RibbonLayoutMode.Simplified, RibbonAnimationLevel.Subtle, 0.75, 160)]
    [InlineData(RibbonLayoutMode.Simplified, RibbonAnimationLevel.Expressive, 0.60, 240)]
    public void Tab_fade_is_opt_in_and_preserves_authored_presentation(
        RibbonLayoutMode mode, RibbonAnimationLevel level, double opacityFactor, int milliseconds) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), RibbonTheme.Office2024);
        var oldLevel = RibbonAnimation.GlobalLevel;
        var oldReduce = RibbonAnimation.RespectSystemReduceMotion;
        var oldOverride = RibbonAnimation.GetActionOverride(RibbonAnimationAction.TabSwitch);
        var ribbon = new Ribbon { LayoutMode = mode };
        foreach (string name in new[] { "First", "Second" })
        {
            var tab = new RibbonTab { Header = name };
            var group = new RibbonGroup { Header = "Commands" };
            var button = new RibbonButton { Header = "Apply" };
            Ribbon.SetSimplifiedPlacement(button, RibbonSimplifiedPlacement.Inline);
            group.Items.Add(button);
            tab.Groups.Add(group);
            ribbon.Tabs.Add(tab);
        }
        ribbon.SelectedTab = ribbon.Tabs[0];
        var window = new Window { Content = ribbon, Width = 850, Height = 350, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false };
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.ClearActionLevel(RibbonAnimationAction.TabSwitch);
            window.Show(); Sta.Drain(); window.UpdateLayout();
            var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
            var foreground = Assert.IsType<Border>(tabs.Template.FindName("ContentForeground", tabs));
            var body = Assert.IsAssignableFrom<FrameworkElement>(foreground.Child);
            Assert.Equal(mode, ribbon.LayoutMode);
            Assert.Equal(RibbonTabContentAnimation.SlideDown, ribbon.TabContentAnimation);
            Assert.Throws<ArgumentException>(() => ribbon.TabContentAnimation = (RibbonTabContentAnimation)99);

            RibbonAnimation.GlobalLevel = level;
            ribbon.SelectedTab = ribbon.Tabs[1];
            Assert.False(body.RenderTransform.Value.IsIdentity);
            ribbon.TabContentAnimation = RibbonTabContentAnimation.Fade;
            Assert.True(body.RenderTransform.Value.IsIdentity);

            var originalTransform = new TranslateTransform(2, 3);
            body.SetBinding(UIElement.OpacityProperty, new Binding(".") { Source = 0.8d });
            body.SetBinding(UIElement.RenderTransformProperty, new Binding(".") { Source = originalTransform });
            ribbon.SelectedTab = ribbon.Tabs[0];
            Assert.True(body.HasAnimatedProperties);
            Assert.Same(originalTransform, body.RenderTransform);
            Assert.Equal(0.8d, body.GetAnimationBaseValue(UIElement.OpacityProperty));
            var transition = Assert.IsType<RibbonDensityTransition>(typeof(Ribbon)
                .GetField("_tabContentMotion", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(ribbon));
            var clock = Assert.IsType<AnimationClock>(typeof(RibbonDensityTransition)
                .GetField("_fade", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(transition));
            var animation = Assert.IsType<DoubleAnimation>(clock.Timeline);
            Assert.Equal(0.8 * opacityFactor, animation.From);
            Assert.Equal(0.8d, animation.To);
            Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), animation.Duration.TimeSpan);
            var ease = Assert.IsType<QuadraticEase>(animation.EasingFunction);
            Assert.Equal(EasingMode.EaseOut, ease.EasingMode);

            ribbon.TabContentAnimation = RibbonTabContentAnimation.SlideDown;
            Assert.False(body.HasAnimatedProperties);
            Assert.Equal(0.8d, body.Opacity);
            Assert.True(BindingOperations.IsDataBound(body, UIElement.OpacityProperty));
            Assert.True(BindingOperations.IsDataBound(body, UIElement.RenderTransformProperty));

            ribbon.TabContentAnimation = RibbonTabContentAnimation.Fade;
            ribbon.SelectedTab = ribbon.Tabs[1];
            Assert.True(body.HasAnimatedProperties);
            RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, RibbonAnimationLevel.None);
            Assert.False(body.HasAnimatedProperties);
            ribbon.SelectedTab = ribbon.Tabs[0];
            Assert.False(body.HasAnimatedProperties);
            Assert.Equal(0.8d, body.Opacity);
        }
        finally
        {
            window.Close();
            RibbonAnimation.GlobalLevel = oldLevel;
            RibbonAnimation.RespectSystemReduceMotion = oldReduce;
            if (oldOverride is { } value) RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, value);
            else RibbonAnimation.ClearActionLevel(RibbonAnimationAction.TabSwitch);
            Sta.ResetApplication();
        }
    });

    [Theory]
    [InlineData(RibbonAnimationLevel.None, 0d, 0d)]
    [InlineData(RibbonAnimationLevel.Subtle, 120d, 6d)]
    [InlineData(RibbonAnimationLevel.Expressive, 160d, 8d)]
    public void Simplified_tab_uses_short_travel_timing_and_the_action_override(
        RibbonAnimationLevel intensity, double milliseconds, double offset) => Sta.Run(() =>
    {
        var level = RibbonAnimation.GlobalLevel;
        var reduce = RibbonAnimation.RespectSystemReduceMotion;
        var previous = RibbonAnimation.GetActionOverride(RibbonAnimationAction.TabSwitch);
        try
        {
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.Expressive;
            RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, intensity);
            var surface = new Border();
            using var transition = RibbonMotion.PlaySimplifiedTabSlide(surface);
            if (intensity == RibbonAnimationLevel.None)
            {
                Assert.Null(transition); Assert.False(surface.HasAnimatedProperties);
                Assert.True(surface.RenderTransform.Value.IsIdentity); Assert.Equal(1, surface.Opacity);
                return;
            }
            Assert.NotNull(transition);
            var clock = Assert.IsType<AnimationClock>(typeof(RibbonDensityTransition)
                .GetField("_fade", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(transition));
            var animation = Assert.IsType<DoubleAnimation>(clock.Timeline);
            Assert.Equal(milliseconds, animation.Duration.TimeSpan.TotalMilliseconds);
            var ease = Assert.IsType<CubicEase>(animation.EasingFunction);
            Assert.Equal(EasingMode.EaseOut, ease.EasingMode);
            Assert.True(ease.Ease(0.25) > 0.5);
            var transforms = Assert.IsType<TransformGroup>(surface.RenderTransform);
            Assert.Equal(-offset, Assert.IsType<TranslateTransform>(transforms.Children[1]).Y);
            Assert.Equal(intensity == RibbonAnimationLevel.Expressive ? 182 : 130,
                RibbonAnimation.GetDuration(RibbonAnimationAction.TabSwitch).TimeSpan.TotalMilliseconds);
        }
        finally
        {
            RibbonAnimation.GlobalLevel = level; RibbonAnimation.RespectSystemReduceMotion = reduce;
            if (previous is { } value) RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, value);
            else RibbonAnimation.ClearActionLevel(RibbonAnimationAction.TabSwitch);
        }
    });

    [Fact]
    public void Layout_action_is_additive_and_density_shares_its_timing() => Sta.Run(() =>
    {
        Assert.Equal(16, (int)RibbonAnimationAction.LayoutModeChange);
        Assert.Equal(15, (int)RibbonAnimationAction.DensityChange);
        var reduce = RibbonAnimation.RespectSystemReduceMotion;
        var level = RibbonAnimation.GlobalLevel;
        var previous = RibbonAnimation.GetActionOverride(RibbonAnimationAction.LayoutModeChange);
        try
        {
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.ClearActionLevel(RibbonAnimationAction.LayoutModeChange);
            foreach (var (intensity, milliseconds) in new[]
            {
                (RibbonAnimationLevel.None, 0d), (RibbonAnimationLevel.Subtle, 130d),
                (RibbonAnimationLevel.Expressive, 182d),
            })
            {
                RibbonAnimation.GlobalLevel = intensity;
                Assert.Equal(milliseconds, RibbonAnimation.GetDuration(RibbonAnimationAction.LayoutModeChange).TimeSpan.TotalMilliseconds);
            }
            RibbonAnimation.SetActionLevel(RibbonAnimationAction.LayoutModeChange, RibbonAnimationLevel.None);
            Assert.False(RibbonAnimation.IsEnabled(RibbonAnimationAction.LayoutModeChange));
            RibbonAnimation.RespectSystemReduceMotion = true;
            RibbonAnimation.SetActionLevel(RibbonAnimationAction.LayoutModeChange, RibbonAnimationLevel.Subtle);
            Assert.Equal(!RibbonAnimation.SystemReduceMotion, RibbonAnimation.IsEnabled(RibbonAnimationAction.LayoutModeChange));
        }
        finally
        {
            RibbonAnimation.GlobalLevel = level;
            RibbonAnimation.RespectSystemReduceMotion = reduce;
            if (previous is { } value) RibbonAnimation.SetActionLevel(RibbonAnimationAction.LayoutModeChange, value);
            else RibbonAnimation.ClearActionLevel(RibbonAnimationAction.LayoutModeChange);
        }
    });

    [Fact]
    public void Layout_cover_hides_before_the_first_timing_tick_without_replacing_the_binding() => Sta.Run(() =>
    {
        var surface = new Border();
        surface.SetBinding(UIElement.OpacityProperty, new Binding(".") { Source = 0.8d });
        var clock = RibbonLayoutDrawing.HideImmediately(surface);
        try
        {
            Assert.Equal(0, surface.Opacity);
            Assert.Equal(0.8d, (double)surface.GetAnimationBaseValue(UIElement.OpacityProperty));
            Assert.True(BindingOperations.IsDataBound(surface, UIElement.OpacityProperty));
        }
        finally
        {
            surface.ApplyAnimationClock(UIElement.OpacityProperty, null);
            clock.Controller?.Remove();
        }
        Assert.Equal(0.8d, surface.Opacity);
    });

    [Fact]
    public void Simplified_tab_motion_preserves_bindings_and_releases_on_policy_change() => Sta.Run(() =>
    {
        var level = RibbonAnimation.GlobalLevel;
        var reduce = RibbonAnimation.RespectSystemReduceMotion;
        var previous = RibbonAnimation.GetActionOverride(RibbonAnimationAction.TabSwitch);
        try
        {
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.Subtle;
            RibbonAnimation.ClearActionLevel(RibbonAnimationAction.TabSwitch);
            var surface = new Border();
            var original = new TranslateTransform(2, 3);
            surface.SetBinding(UIElement.RenderTransformProperty, new Binding(".") { Source = original });
            surface.SetBinding(UIElement.OpacityProperty, new Binding(".") { Source = 0.8d });
            using var transition = RibbonMotion.PlaySimplifiedTabSlide(surface);
            Assert.NotNull(transition);
            var transforms = Assert.IsType<TransformGroup>(surface.RenderTransform);
            Assert.Same(original, transforms.Children[0]);
            Assert.Equal(-6, Assert.IsType<TranslateTransform>(transforms.Children[1]).Y);
            Assert.Equal(0.8, surface.Opacity);
            RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, RibbonAnimationLevel.None);
            Assert.Same(original, surface.RenderTransform);
            Assert.False(surface.HasAnimatedProperties);
            Assert.True(BindingOperations.IsDataBound(surface, UIElement.RenderTransformProperty));
            Assert.True(BindingOperations.IsDataBound(surface, UIElement.OpacityProperty));
        }
        finally
        {
            RibbonAnimation.GlobalLevel = level;
            RibbonAnimation.RespectSystemReduceMotion = reduce;
            if (previous is { } value) RibbonAnimation.SetActionLevel(RibbonAnimationAction.TabSwitch, value);
            else RibbonAnimation.ClearActionLevel(RibbonAnimationAction.TabSwitch);
        }
    });
}
