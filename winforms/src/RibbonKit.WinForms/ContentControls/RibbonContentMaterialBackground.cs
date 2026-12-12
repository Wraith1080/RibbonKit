using System.Runtime.CompilerServices;

namespace RibbonKit.WinForms;

// Keep the native container and label paint paths. Transparent backgrounds
// delegate to the parent until they reach the material surface.
internal sealed class RibbonContentMaterialBackground
{
    private static readonly ConditionalWeakTable<Control, RibbonContentMaterialBackground> Backgrounds = new();
    private readonly Control _control;
    private Color? _solidColor;
    private bool? _compatibleTextRendering;

    private RibbonContentMaterialBackground(Control control)
    {
        _control = control;
        control.ParentChanged += (_, _) => RefreshTree(control);
        control.BackgroundImageChanged += (_, _) => RefreshTree(control);
    }

    internal static bool Apply(Control control, Color solidColor)
    {
        if (control is Panel panel && !IsStandardPanel(panel)) return false;
        bool opaque = control.BackColor.A == 255;
        if (!opaque && control is not Label && !Backgrounds.TryGetValue(control, out _)) return false;

        var background = Backgrounds.GetValue(control, static owner => new(owner));
        if (opaque || background._solidColor is not null) background._solidColor = solidColor;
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
        GroupBox { BackColor.A: 0, BackgroundImage: null, FlatStyle: not FlatStyle.System } group => HasMaterialBehind(group.Parent),
        _ => false
    };

    internal static bool UsesMaterialText(Label label)
    {
        if (SystemInformation.HighContrast || label.FlatStyle == FlatStyle.System) return false;
        for (var parent = label.Parent; parent is not null; parent = parent.Parent)
        {
            // Backstage pages are opaque even over material. Keep the label's
            // native text rendering and measurements through backdrop changes.
            if (parent is RibbonBackstageSurface.PageSlot) return false;
            if (parent is Form) return parent is RibbonForm { HasWindowBackdrop: true };
        }
        return false;
    }

    internal static bool HasTransparentGroupBehind(Control? parent) => parent switch
    {
        GroupBox { BackColor.A: 0, BackgroundImage: null, FlatStyle: not FlatStyle.System } => true,
        Panel { BackColor.A: 0, BackgroundImage: null } panel when IsStandardPanel(panel) => HasTransparentGroupBehind(panel.Parent),
        _ => false
    };

    internal static void Refresh(Control control)
    {
        if (Backgrounds.TryGetValue(control, out var background))
            background.Refresh();
    }

    private static void RefreshTree(Control root)
    {
        Refresh(root);
        foreach (Control child in root.Controls) RefreshTree(child);
    }

    private void Refresh()
    {
        bool customPaint = !SystemInformation.HighContrast && _control is not (GroupBox { FlatStyle: FlatStyle.System } or Label { FlatStyle: FlatStyle.System });
        bool transparent = _control.BackgroundImage is null && customPaint &&
            (_control is GroupBox || HasMaterialBehind(_control.Parent) ||
             _control is Label && HasTransparentGroupBehind(_control.Parent));
        if (_solidColor is { } solid && _control.DataBindings[nameof(Control.BackColor)] is null)
        {
            var color = transparent ? Color.Transparent : solid;
            if (_control.BackColor != color) _control.BackColor = color;
        }
        if (_control is not Label label) return;
        // GDI text on a DWM client can clear glyph alpha. WinForms' GDI+
        // renderer retains the Label and LinkLabel's own layout and states.
        if (UsesMaterialText(label))
        {
            _compatibleTextRendering ??= label.UseCompatibleTextRendering;
            if (!label.UseCompatibleTextRendering) label.UseCompatibleTextRendering = true;
        }
        else if (_compatibleTextRendering is { } original)
        {
            _compatibleTextRendering = null;
            if (label.UseCompatibleTextRendering != original) label.UseCompatibleTextRendering = original;
        }
    }
}
