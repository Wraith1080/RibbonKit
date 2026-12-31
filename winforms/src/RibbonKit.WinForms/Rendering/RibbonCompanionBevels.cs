using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// Editor arrows and hosted thumbs share lighting, independently of toolbar and list states.
internal sealed record RibbonEditorBevel(RibbonFill Button, RibbonFill Thumb, RibbonFill Hot, RibbonFill Down,
    RibbonFill Rim, Color Glyph, Color TrackBorder, RibbonFill Well, Color Mark, Color IndicatorBorder,
    Color HoverBorder, int TouchButtonWidth, int RailWidth)
{
    // A disabled combo keeps the field background already painted under the arrow.
    internal Color DrawComboButton(RibbonRenderer owner, RibbonPaintContext c, bool enabled) =>
        enabled ? DrawButton(owner, c, enabled) : c.Theme.DisabledColor;

    internal Color DrawButton(RibbonRenderer owner, RibbonPaintContext c, bool enabled, bool thumb = false)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, c.DeviceDpi);
        bool down = enabled && c.Pressed;
        var fill = !enabled ? new RibbonFill(c.Theme.EditorBackgroundFor(false)) :
            down ? Down : c.Hot ? Hot : thumb ? Thumb : Button;
        var light = !enabled ? new RibbonFill(Color.White, c.Theme.DisabledColor) :
            down ? new RibbonFill(Rim.End, Rim.Start) : Rim;
        owner.PaintRounded(c, S(2), fill, Color.White, S(1),
            lighting: new(light, Bevel: true), rimWidth: enabled ? S(1) : 0);
        if (thumb && c.Bounds.Width >= S(10) && c.Bounds.Height >= S(14))
        {
            using var shadow = new SolidBrush(light.End);
            using var highlight = new SolidBrush(light.Start);
            int x = c.Bounds.Left + (c.Bounds.Width - S(8)) / 2;
            int middle = c.Bounds.Top + (c.Bounds.Height - S(2)) / 2;
            for (int i = -1; i <= 1; i++)
            {
                int y = middle + i * S(3);
                c.Graphics.FillRectangle(shadow, x, y, S(8), S(1));
                c.Graphics.FillRectangle(highlight, x, y + S(1), S(8), S(1));
            }
        }
        return enabled ? Glyph : c.Theme.DisabledColor;
    }

    internal Color DrawIndicator(RibbonRenderer owner, RibbonPaintContext c, int radius, int stroke,
        bool enabled, bool marked)
    {
        var authored = c.Theme.CommandContent?.IndicatorBorderColor;
        var active = c.Theme.EditorAppearance is { ActiveBorderColor.IsEmpty: false } settings
            ? settings.ActiveBorderColor : IndicatorBorder;
        var border = authored is { IsEmpty: false } ink ? ink : !enabled ? c.Theme.DisabledColor :
            c.Focused || c.Pressed || marked ? active :
            c.Hot ? HoverBorder : IndicatorBorder;
        var fill = enabled ? Well : new RibbonFill(c.Theme.EditorBackgroundFor(false));
        owner.PaintRounded(c, radius, fill, border, stroke, lighting: new(DiagonalFace: true));
        return enabled ? Mark : c.Theme.DisabledColor;
    }
}

public partial class RibbonRenderer
{
    internal void PaintContentAction(RibbonPaintContext c, RibbonActionBevel bevel, RibbonFill fill, Color border)
    {
        var m = new RibbonOptionsShellMetrics(c.Theme, c.DeviceDpi);
        bevel.Draw(_rounded, c, RibbonLayoutEngine.Scale(c.Theme.OptionsButtonCornerRadius ?? 0, c.DeviceDpi),
            fill, border, m.ButtonStroke(c.Bounds, border, accent: false));
    }
}

// Content and input stay with the host. Only a pressed face reverses the bevel.
// Default-button status alone does not imply keyboard focus.
internal sealed record RibbonActionBevel(RibbonFill Focus, RibbonFill Hover, RibbonFill Down)
{
    internal void Draw(RoundedPainter painter, RibbonPaintContext c, int radius, RibbonFill fill, Color border, int stroke)
    {
        RibbonFill? rim = c.Pressed ? Down : c.Hot ? Hover : c.Focused ? Focus : null;
        int width = rim is null ? 0 : RibbonLayoutEngine.Scale(c.Pressed ? 1 : 2, c.DeviceDpi);
        painter.Draw(c.Graphics, c.Bounds, radius, fill, border, stroke, highlightWidth: width,
            lighting: new(rim, Bevel: c.Pressed));
    }
}
