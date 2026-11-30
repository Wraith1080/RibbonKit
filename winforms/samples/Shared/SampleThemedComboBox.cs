using System.ComponentModel;

namespace RibbonKit.WinForms.Samples;

// Paint the field and list rows. The native ComboBox still opens the list
// and handles focus, keyboard navigation and selection.
[ToolboxItem(false)]
public class SampleThemedComboBox : ComboBox
{
    public SampleThemedComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Color BorderColor { get; set; } = SystemColors.ControlDark;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool DrawFieldBorder { get; set; } = true;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var bounds = ClientRectangle;
        e.Graphics.Clear(BackColor);
        if (DrawFieldBorder)
        {
            using var border = new Pen(Focused ? ForeColor : BorderColor);
            e.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }

        bool rightToLeft = RightToLeft == RightToLeft.Yes;
        int buttonWidth = Math.Min(bounds.Width, SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi));
        int x = rightToLeft ? buttonWidth / 2 : bounds.Width - (buttonWidth + 1) / 2;
        int y = bounds.Height / 2;
        int halfChevron = Math.Max(2, DeviceDpi * 3 / 96);
        using var arrow = new Pen(ForeColor);
        e.Graphics.DrawLines(arrow, new Point[] { new(x - halfChevron, y - 1), new(x, y + 2), new(x + halfChevron, y - 1) });

        int inset = DrawFieldBorder ? 1 : 0;
        var textBounds = new Rectangle(rightToLeft ? buttonWidth : inset, 1, Math.Max(0, bounds.Width - buttonWidth - inset), bounds.Height - 2);
        DrawChoice(e.Graphics, GetItemText(SelectedItem), textBounds, ForeColor, padded: DrawFieldBorder);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        bool selected = e.State.HasFlag(DrawItemState.Selected);
        using var background = new SolidBrush(selected ? SystemColors.Highlight : BackColor);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (e.Index >= 0)
            DrawChoice(e.Graphics, GetItemText(Items[e.Index]), e.Bounds, selected ? SystemColors.HighlightText : ForeColor);
        e.DrawFocusRectangle();
        base.OnDrawItem(e);
    }

    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    private void DrawChoice(Graphics graphics, string? text, Rectangle bounds, Color color, bool padded = true)
    {
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        if (!padded) flags |= TextFormatFlags.NoPadding;
        if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.Right | TextFormatFlags.RightToLeft;
        TextRenderer.DrawText(graphics, text, Font, bounds, color, flags);
    }
}
