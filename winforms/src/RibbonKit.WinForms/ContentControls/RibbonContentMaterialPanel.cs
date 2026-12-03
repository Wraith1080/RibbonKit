using System.Runtime.CompilerServices;

namespace RibbonKit.WinForms;

// Keep ordinary panel layout and Paint events in WinForms. A transparent panel
// delegates its background to its parent, which ultimately clears the material.
internal sealed class RibbonContentMaterialPanel
{
    private static readonly ConditionalWeakTable<Panel, RibbonContentMaterialPanel> Panels = new();
    private readonly Panel _panel;
    private Color _solidColor;

    private RibbonContentMaterialPanel(Panel panel)
    {
        _panel = panel;
        panel.ParentChanged += (_, _) => RefreshTree(panel);
        panel.BackgroundImageChanged += (_, _) => RefreshTree(panel);
    }

    internal static bool Apply(Panel panel, Color solidColor)
    {
        if (!IsStandardPanel(panel)) return false;
        if (panel.BackColor.A != 255 && !Panels.TryGetValue(panel, out _)) return false;

        var background = Panels.GetValue(panel, static owner => new(owner));
        background._solidColor = solidColor;
        background.Refresh();
        return true;
    }

    private static bool IsStandardPanel(Panel panel)
    {
        var type = panel.GetType();
        return type == typeof(Panel) || type == typeof(FlowLayoutPanel) || type == typeof(TableLayoutPanel);
    }

    internal static bool HasMaterialBehind(Control? parent) => parent switch
    {
        RibbonForm { HasWindowBackdrop: true } => true,
        Panel { BackColor.A: 0, BackgroundImage: null } panel when IsStandardPanel(panel) => HasMaterialBehind(panel.Parent),
        _ => false
    };

    internal static void Refresh(Control control)
    {
        if (control is Panel panel && Panels.TryGetValue(panel, out var background))
            background.Refresh();
    }

    private static void RefreshTree(Control root)
    {
        Refresh(root);
        foreach (Control child in root.Controls) RefreshTree(child);
    }

    private void Refresh()
    {
        var color = _panel.BackgroundImage is null && HasMaterialBehind(_panel.Parent) ? Color.Transparent : _solidColor;
        if (_panel.BackColor != color && _panel.DataBindings[nameof(Control.BackColor)] is null) _panel.BackColor = color;
    }
}
