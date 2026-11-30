using System.ComponentModel;
using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

// A normal designer-editable UserControl: no gallery layout or commands here.
public partial class GalleryStyleTileControl : UserControl
{
    private Color _borderColor = Color.LightGray;
    private int _borderWidth = 1;
    private readonly Color _lightPaperColor;
    private RibbonGalleryPresenterContext? _context;
    private RibbonContentAppearance? _appearance;
    private RibbonGalleryTile? _item;
    private bool _hot, _pressed, _rtl;

    public GalleryStyleTileControl()
    {
        InitializeComponent();
        _lightPaperColor = paperPanel.BackColor;
        titleLabel.BackColor = Color.Transparent;
        DoubleBuffered = true;
    }

    [Category("Appearance"), DefaultValue("Heading 1")]
    public string Caption
    {
        get => titleLabel.Text;
        set => titleLabel.Text = value;
    }

    internal void ShowItem(RibbonGalleryTile item, RibbonGalleryPresenterContext context, bool hot, bool pressed = false,
        RibbonContentAppearance? appearance = null)
    {
        _context = context; _item = item; _hot = hot; _pressed = pressed;
        _appearance = appearance;
        bool rtl = context.RightToLeft == RightToLeft.Yes;
        if (rtl != _rtl)
        {
            _rtl = rtl;
            SuspendLayout();
            paperPanel.Left = ClientSize.Width - paperPanel.Right;
            paperPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | (rtl ? AnchorStyles.Right : AnchorStyles.Left);
            titleLabel.Left = ClientSize.Width - titleLabel.Right;
            titleLabel.RightToLeft = context.RightToLeft;
            ResumeLayout(false);
        }
        Caption = item.Text;
        AccessibleName = item.Text;
        Enabled = item.Enabled;
        var theme = appearance?.Theme ?? context.Theme;
        var disabledColor = theme.DisabledForeground.IsEmpty ? SystemColors.GrayText : theme.DisabledForeground;
        BackColor = appearance?.BackgroundColor ?? theme.Surface;
        ForeColor = item.Enabled ? theme.Foreground : disabledColor;
        _borderColor = theme.Border;

        if (appearance is not null)
        {
            paperPanel.BackColor = appearance.IsDarkBackground ? theme.Background : _lightPaperColor;
            previewLabel.ForeColor = theme.SecondaryText;
            accentBar.BackColor = theme.Accent;
        }
        Invalidate(true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        if (_context is not { } c || _item is not { } item) return;
        c.Renderer.DrawGalleryTileState(new(e.Graphics, ClientRectangle, _appearance?.Theme ?? c.Theme, Font, DeviceDpi, Hot: _hot, Pressed: _pressed) { Density = c.Density }, item, ReferenceEquals(c.Gallery.SelectedItem, item));
    }

    // Theme-owned state paint stays separate from the ordinary designer-editable
    // paper artwork and labels in GalleryStyleTileControl.Designer.cs.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        bool selected = _context is { } c && ReferenceEquals(c.Gallery.SelectedItem, _item);
        if (!selected && !_hot && !_pressed)
        {
            using var border = new Pen(_borderColor, _borderWidth);
            e.Graphics.DrawRectangle(border, 1, 1, Math.Max(0, Width - 3), Math.Max(0, Height - 3));
        }
        if (_context is { } context && ReferenceEquals(context.FocusedItem, _item))
            context.Renderer.DrawFocus(new(e.Graphics, ClientRectangle, _appearance?.Theme ?? context.Theme, Font, DeviceDpi) { Density = context.Density });
    }
}
