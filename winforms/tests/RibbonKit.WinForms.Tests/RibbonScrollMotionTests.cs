using System.Diagnostics;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class RibbonScrollMotionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Scroll_arrows_retarget_the_live_viewport_and_respect_reduced_motion(bool tabs) => FoundationTests.Sta(() =>
    {
        using var form = new RibbonForm { ClientSize = new(570, 480) };
        using var ribbon = new RibbonControl();
        var home = new RibbonTab { Text = "An overflowing home tab" };
        ribbon.Tabs.Add(home);
        for (int index = 0; index < 12; index++)
        {
            ribbon.Tabs.Add(new RibbonTab { Text = $"An overflowing ribbon tab {index}" });
            var group = new RibbonGroup { Text = $"Group {index}", CanResize = false };
            group.Items.Add(new RibbonButtonItem { Text = $"A wide command in group {index}" });
            home.Groups.Add(group);
        }
        form.Controls.Add(ribbon); form.Ribbon = ribbon; form.Show(); Application.DoEvents();
        ribbon.Motion.SystemPolicyOverride = true;
        ribbon.AnimationLevel = RibbonAnimationLevel.Expressive;
        var next = ribbon.Snapshot.Targets.Single(target => target.Kind == (tabs ? TargetKind.TabNext : TargetKind.BodyNext));
        var back = ribbon.Snapshot.Targets.Single(target => target.Kind == (tabs ? TargetKind.TabBack : TargetKind.BodyBack));
        var first = ribbon.Snapshot.Targets.First(target => target.Kind == (tabs ? TargetKind.Tab : TargetKind.Item)).Element;
        int X() => ribbon.Snapshot.Targets.First(target => ReferenceEquals(target.Element, first)).Bounds.X;
        int start = X();
        ribbon.Activate(next);
        ribbon.Activate(next);
        Assert.True(ribbon.IsAnimating);
        Assert.Equal(start, X());
        var clock = Stopwatch.StartNew();
        var observed = new List<int>();
        while (ribbon.IsAnimating && clock.ElapsedMilliseconds < 1500)
        {
            Application.DoEvents();
            observed.Add(start - X());
            Thread.Sleep(1);
        }
        Assert.False(ribbon.IsAnimating);
        Assert.Contains(observed, offset => offset is > 0 and < 240);
        Assert.Equal(start - 240, X());
        ribbon.Motion.SystemPolicyOverride = false;
        ribbon.Activate(back);
        Assert.False(ribbon.IsAnimating);
        Assert.Equal(start - 120, X());
        ribbon.Scroll(tabs, int.MinValue);
        Assert.Equal(start, X());
    });
}
