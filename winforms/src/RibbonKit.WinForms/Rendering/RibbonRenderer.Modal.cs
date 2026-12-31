using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    internal void DrawMdiCaptionButton(RibbonPaintContext context, RibbonMdiAction action)
    {
        if (context.Theme.LunaWindow is { } window && !SystemInformation.HighContrast)
        {
            int hit = action switch { RibbonMdiAction.Minimize => 8, RibbonMdiAction.Restore => 9, _ => 20 };
            (_mdiFaces ??= new()).DrawInSlot(context, window, hit, action == RibbonMdiAction.Restore);
            if (context.Focused) DrawFocus(context);
            return;
        }
        context = context with { Bounds = RibbonHeaderButtonLayout.PaintBounds(context.Bounds, context.Theme, context.DeviceDpi, square: true) };
        int size = Math.Min(RibbonLayoutEngine.Scale(9, context.DeviceDpi), Math.Min(context.Bounds.Width, context.Bounds.Height) - 2);
        if (size <= 1) return;
        var state = context.Graphics.Save();
        try
        {
            context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
            DrawHeaderUtilityState(context);
            var glyph = new Rectangle(context.Bounds.X + (context.Bounds.Width - size) / 2,
                context.Bounds.Y + (context.Bounds.Height - size) / 2, size, size);
            using var pen = new Pen(context.Theme.Foreground);
            var graphics = context.Graphics;
            switch (action)
            {
                case RibbonMdiAction.Minimize:
                    graphics.DrawLine(pen, glyph.Left, glyph.Bottom - 1, glyph.Right - 1, glyph.Bottom - 1);
                    break;
                case RibbonMdiAction.Restore:
                    int offset = Math.Max(2, size / 3);
                    graphics.DrawRectangle(pen, glyph.Left, glyph.Top + offset, size - offset - 1, size - offset - 1);
                    graphics.DrawLines(pen, [new(glyph.Left + offset, glyph.Top + offset), new(glyph.Left + offset, glyph.Top),
                        new(glyph.Right - 1, glyph.Top), new(glyph.Right - 1, glyph.Bottom - offset - 1), new(glyph.Right - offset - 1, glyph.Bottom - offset - 1)]);
                    break;
                case RibbonMdiAction.Close:
                    graphics.DrawLine(pen, glyph.Left, glyph.Top, glyph.Right - 1, glyph.Bottom - 1);
                    graphics.DrawLine(pen, glyph.Right - 1, glyph.Top, glyph.Left, glyph.Bottom - 1);
                    break;
            }
            if (context.Focused) DrawFocus(context);
        }
        finally { context.Graphics.Restore(state); }
    }

    /// <summary>Paints the modal close command with shared theme states and library-measured header bounds.</summary>
    public virtual void DrawModalClose(RibbonPaintContext context, string text)
    {
        context = context with { Bounds = RibbonHeaderButtonLayout.PaintBounds(context.Bounds, context.Theme, context.DeviceDpi) };
        if (context.Bounds.Width <= 0 || context.Bounds.Height <= 0) return;
        var clip = context.Graphics.Save();
        try
        {
            context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
            DrawHeaderUtilityState(context);
            int S(int value) => RibbonLayoutEngine.Scale(value, context.DeviceDpi);
            var glyph = new Rectangle(context.Bounds.Left + S(6), context.Bounds.Top + (context.Bounds.Height - S(8)) / 2, S(8), S(8));
            var state = context.Graphics.Save();
            try
            {
                context.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(context.Theme.Foreground, Math.Max(1, 1.5f * context.DeviceDpi / 96)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                context.Graphics.DrawLine(pen, glyph.Left, glyph.Top, glyph.Right - 1, glyph.Bottom - 1);
                context.Graphics.DrawLine(pen, glyph.Right - 1, glyph.Top, glyph.Left, glyph.Bottom - 1);
            }
            finally { context.Graphics.Restore(state); }
            int left = glyph.Right + S(6);
            var label = Rectangle.FromLTRB(left, context.Bounds.Top, Math.Max(left, context.Bounds.Right - S(4)), context.Bounds.Bottom);
            if (label.Width > 0) DrawText(context with { Bounds = label }, text,
                context.Theme.Foreground, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            if (context.Focused) DrawFocus(context);
        }
        finally { context.Graphics.Restore(clip); }
    }
}
