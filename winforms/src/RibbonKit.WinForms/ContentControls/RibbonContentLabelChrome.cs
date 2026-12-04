using System.Drawing.Text;

namespace RibbonKit.WinForms;

// Give WinForms' label painting an alpha-capable surface and grayscale glyphs.
// LinkLabel keeps its own link runs, focus cues and input events.
internal sealed class RibbonContentLabelChrome : RibbonContentChromeWindow, IRibbonContentChrome
{
    internal RibbonContentLabelChrome(Label label) : base(label) { }

    protected override bool HandlesPaint => RibbonContentMaterialBackground.UsesMaterialText((Label)Control);

    public void SetAppearance(RibbonContentAppearance appearance) => Control.Invalidate();

    protected override Action<Graphics>? GetTransparentMaterialPaint(Rectangle bounds) => graphics => Draw(graphics, bounds);

    protected override void Draw(Graphics graphics, Rectangle bounds)
    {
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        NativePainter.DrawControl(Control, graphics, bounds);
    }
}
