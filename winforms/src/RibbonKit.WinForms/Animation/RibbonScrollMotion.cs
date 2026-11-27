using System.Diagnostics;

namespace RibbonKit.WinForms;

// Scroll the live layout so native editors, clipping and hit testing use the
// same position as the drawing. New input retargets from the displayed offset.
internal sealed class RibbonScrollMotion(Control surface, RibbonControl ribbon, Action<int> apply, Action completed) : IDisposable
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private int _from, _destination;
    private long _start;
    private bool _subscribed;

    internal bool IsRunning => _timer.Enabled;

    internal void Move(int offset, int amount, int limit, bool animate)
    {
        int destination = (int)Math.Clamp((long)(IsRunning && animate ? _destination : offset) + amount, 0, limit);
        if (animate && IsRunning && _destination == destination) return;
        Cancel();
        if (offset == destination) return;
        if (!animate || !CanAnimate)
        {
            apply(destination);
            return;
        }
        _from = offset;
        _destination = destination;
        _start = Stopwatch.GetTimestamp();
        if (!_subscribed) { _timer.Tick += Tick; _subscribed = true; }
        _timer.Start();
    }

    private bool CanAnimate => surface.Visible && surface.IsHandleCreated && surface.Enabled &&
        ribbon.AnimationLevel != RibbonAnimationLevel.None && ribbon.CanAnimatePopupOpening && ribbon.Motion.SystemEnabled;

    private void Tick(object? sender, EventArgs e)
    {
        if (!surface.Visible || !surface.IsHandleCreated || surface.IsDisposed) { Cancel(); return; }
        double duration = ribbon.AnimationLevel == RibbonAnimationLevel.Expressive ? 190 : 140;
        double progress = CanAnimate ? Math.Min(1, Stopwatch.GetElapsedTime(_start).TotalMilliseconds / duration) : 1;
        double eased = 1 - Math.Pow(1 - progress, 3);
        if (progress >= 1) _timer.Stop();
        apply(_from + (int)Math.Round((_destination - _from) * eased));
        if (!IsRunning) completed();
    }

    internal void Cancel() => _timer.Stop();
    public void Dispose() => _timer.Dispose();
}
