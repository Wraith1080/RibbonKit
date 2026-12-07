using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    // Design-server presentation only. Never assign model properties, select a
    // runtime startup tab, or raise application selection/command events here.
    private RibbonTab? _designPreviewTab;
    private bool _designPreviewBackstage;
    internal bool DesignPreviewBackstage => IsInDesignMode && _designPreviewBackstage;
    internal void SetDesignPreviewBackstage(bool open)
    {
        VerifyAccess();
        if (open && !IsInDesignMode) throw new InvalidOperationException("Backstage preview requires a designer session.");
        if (_designPreviewBackstage == open) return;
        _designPreviewBackstage = open;
        Invalidate();
    }
    internal RibbonTab? DesignPreviewTab => IsInDesignMode && _designPreviewTab is { IsDisposed: false } tab && Tabs.Contains(tab) ? tab : null;
    internal RibbonTab? DisplaySelectedTab => DesignPreviewTab ?? _selectedTab;
    internal void SetDesignPreviewTab(RibbonTab? tab)
    {
        VerifyAccess();
        if (!IsInDesignMode) throw new InvalidOperationException("Tab preview requires a designer session.");
        if (tab is not null && (!Tabs.Contains(tab) || tab.IsDisposed)) throw new ArgumentException("Preview an authored tab belonging to this ribbon.", nameof(tab));
        if (ReferenceEquals(_designPreviewTab, tab)) return;
        _designPreviewTab = tab;
        _bodyOffset = 0;
        _layoutDirty = true;
        if (DisplaySelectedTab is { } displayed && Snapshot.Targets.FirstOrDefault(target => ReferenceEquals(target.Element, displayed)) is { } header)
        {
            var viewport = Snapshot.TabViewport;
            int delta = header.Bounds.Left < viewport.Left ? header.Bounds.Left - viewport.Left
                : header.Bounds.Right > viewport.Right ? Math.Min(header.Bounds.Right - viewport.Right, header.Bounds.Left - viewport.Left) : 0;
            if (delta != 0) { _tabOffset += IsRtl ? -delta : delta; _layoutDirty = true; }
        }
        Invalidate();
    }
    private void DrawDesignEditors(Graphics graphics)
    {
        foreach (var target in _snapshot.Targets)
        {
            if (target.Element is not RibbonItem item || !RibbonEditorLayout.IsField(item, target.Size) || target.VisibleBounds.IsEmpty) continue;
            var state = graphics.Save();
            try
            {
                graphics.SetClip(target.Clip, System.Drawing.Drawing2D.CombineMode.Intersect);
                var context = new RibbonPaintContext(graphics, target.Bounds, Theme, Font, DeviceDpi) { Density = Density, RightToLeft = IsRtl };
                var field = context.Directional(RibbonEditorLayout.Field(target.Bounds, item, target.LabelWidth, Font, DeviceDpi, LayoutMode == RibbonLayoutMode.Simplified));
                string text; Rectangle textBounds;
                if (item is RibbonComboBoxItem combo)
                {
                    Painter.DrawComboBox(context, combo, field); text = combo.Value;
                    textBounds = RibbonEditorLayout.ComboText(field, DeviceDpi, Density, Theme);
                }
                else if (item is RibbonTextBoxItem input)
                {
                    Painter.DrawTextBox(context, input, field); text = input.Value;
                    textBounds = RibbonEditorLayout.TextBounds(field, DeviceDpi, Theme);
                }
                else continue;
                if (textBounds.Width <= 0 || textBounds.Height <= 0) continue;
                graphics.SetClip(field, System.Drawing.Drawing2D.CombineMode.Intersect);
                var fieldContext = context with { Bounds = field };
                Painter.DrawText(fieldContext with { Bounds = fieldContext.Directional(textBounds) }, text, item.EffectiveEnabled ? Theme.EditorTextColor : Theme.DisabledColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping);
            }
            finally { graphics.Restore(state); }
        }
    }
}
