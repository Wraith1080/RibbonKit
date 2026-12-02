using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>Applies ribbon appearance colors to standard controls inside application-owned content.</summary>
public static class RibbonContentTheming
{
    /// <summary>Paints a frame around application-owned content, including connections indicated by the paint context. The optional radius is in logical pixels and defaults to the theme radius.</summary>
    public static void DrawFrame(RibbonRenderer renderer, RibbonPaintContext context, RibbonFill fill, Color border, int? cornerRadius = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        int radius = RibbonLayoutEngine.Scale(cornerRadius ?? context.Theme.CornerRadius, context.DeviceDpi);
        if (context.IsBottomEdgeConnected)
            RibbonHeaderBodyRenderer.DrawOpenBottomTab(renderer, context, radius, fill, border, 1);
        else if (!context.HeaderBodyConnectionBounds.IsEmpty)
            RibbonHeaderBodyRenderer.DrawBody(renderer, context, radius, fill, border, 1);
        else
            renderer.PaintRounded(context, radius, fill, border, 1);
    }

    /// <summary>Paints the antialiased ribbon radio indicator within the supplied device-pixel bounds.</summary>
    public static void DrawRadioIndicator(RibbonRenderer renderer, RibbonPaintContext context, bool selected, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        RibbonCommandContentRenderer.DrawRadio(renderer, context, selected, enabled);
    }

    /// <summary>Paints one button of an application-owned numeric spinner within the supplied device-pixel bounds.</summary>
    public static void DrawSpinButton(RibbonRenderer renderer, RibbonPaintContext context, bool up, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        var theme = context.Theme;
        var ink = enabled ? theme.EditorTextColor : theme.DisabledForeground;
        renderer.PaintFill(context, new(theme.EditorColor));
        if (enabled && (context.Hot || context.Pressed))
        {
            var fill = context.Pressed ? theme.Pressed : theme.Hover;
            renderer.PaintFill(context, fill);
            var background = RibbonAccentStateSettings.Wash(RibbonFillColors.At(fill, .5), theme.EditorColor, 1).Start;
            ink = RibbonFillColors.RelativeLuminance(background) <= .179 ? Color.White : Color.Black;
        }
        RibbonArrowPainter.DrawVertical(context.Graphics, context.Bounds, context.DeviceDpi, ink, up);
    }

    /// <summary>Applies the supplied appearance to the root and its supported descendants. Call on the control's UI thread, including before handles are created.</summary>
    /// <param name="root">The root of the control tree to style.</param>
    /// <param name="appearance">The effective appearance supplied by <see cref="IRibbonAppearanceAware"/>.</param>
    /// <param name="excludeSubtree">An optional predicate that skips direct color changes on a control and its descendants. WinForms color inheritance still applies.</param>
    public static void Apply(Control root, RibbonContentAppearance appearance, Func<Control, bool>? excludeSubtree = null) =>
        Apply(root, appearance, excludeSubtree, useChrome: false);

    /// <summary>Applies ribbon colors and opts supported native controls in to themed painting on the supplied control tree.</summary>
    /// <param name="root">The existing control, container or form to style on its UI thread.</param>
    /// <param name="appearance">The effective ribbon appearance. Reapply when the theme or control tree changes.</param>
    /// <param name="excludeSubtree">An optional predicate that skips a control and its descendants.</param>
    public static void ApplyChrome(Control root, RibbonContentAppearance appearance, Func<Control, bool>? excludeSubtree = null) =>
        Apply(root, appearance, excludeSubtree, useChrome: true);

    private static void Apply(Control root, RibbonContentAppearance appearance, Func<Control, bool>? excludeSubtree, bool useChrome)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(appearance);

        var theme = appearance.Theme;
        var options = theme.OptionsAppearance;
        void ApplyTo(Control control)
        {
            if (control.IsDisposed || control.Disposing || excludeSubtree?.Invoke(control) == true) return;
            if (useChrome) RibbonContentChrome.Apply(control, appearance);

            switch (control)
            {
                case RibbonThemedScrollHost scrollHost:
                    scrollHost.OnRibbonAppearanceChanged(appearance);
                    return;
                case RibbonContentFrame frame:
                    frame.SetAppearance(appearance);
                    break;
                case ListBox or ListView or TreeView:
                    SetColors(control, ListBackground(theme), theme.EditorTextColor);
                    return;
                case TextBox or ComboBox or NumericUpDown:
                    SetColors(control, theme.EditorColor, theme.EditorTextColor);
                    return;
                case ButtonBase button when button is Button or CheckBox or RadioButton:
                    ApplyButton(button);
                    return;
                case TabPage page:
                    // Opting into a page fill also selects that fill over the native tab backing.
                    SetColors(page, page.UseVisualStyleBackColor || page.BackColor.A == 255 ? appearance.BackgroundColor : null, appearance.Foreground);
                    break;
                case Form or UserControl or Panel or GroupBox or (Label and not LinkLabel):
                    SetColors(control, control.BackColor.A == 255 ? appearance.BackgroundColor : null, appearance.Foreground);
                    break;
            }

            if (!control.HasChildren) return;
            foreach (var child in control.Controls.Cast<Control>().ToArray())
                if (ReferenceEquals(child.Parent, control)) ApplyTo(child);
        }

        void ApplyButton(ButtonBase button)
        {
            bool pushButton = button is Button or CheckBox { Appearance: Appearance.Button } or RadioButton { Appearance: Appearance.Button };
            bool nativeFill = button.FlatStyle == FlatStyle.System || button.UseVisualStyleBackColor && button.FlatStyle != FlatStyle.Flat;
            Color? fill = !nativeFill && button.BackColor.A == 255
                ? pushButton ? options?.ButtonBackground?.Start ?? theme.EditorColor : appearance.BackgroundColor : null;
            var foreground = pushButton ? nativeFill ? SystemColors.ControlText : theme.Foreground : appearance.Foreground;
            SetColors(button, fill, foreground);

            if (button.FlatStyle != FlatStyle.Flat) return;
            var border = pushButton && options is { ButtonBorderColor.IsEmpty: false } ? options.ButtonBorderColor : theme.EditorBorderColor;
            var chrome = button.FlatAppearance;
            chrome.BorderColor = border.A == 255 ? border : Color.Empty;
            chrome.MouseOverBackColor = options?.ButtonHoverBackground?.Start ?? Color.Empty;
            chrome.MouseDownBackColor = options?.ButtonPressedBackground?.Start ?? Color.Empty;
            if (button is CheckBox or RadioButton) chrome.CheckedBackColor = theme.EditorColor;
        }

        ApplyTo(root);
    }

    internal static Color ListBackground(RibbonTheme theme)
    {
        var options = theme.OptionsAppearance;
        if (options?.ListBackgroundFill is { } fill) return RibbonFillColors.At(fill, .5);
        if (options is { ListBackgroundColor.IsEmpty: false }) return options.ListBackgroundColor;
        var editor = theme.EditorColor;
        return theme.IsDarkPalette && editor.ToArgb() == theme.Surface.ToArgb() && RibbonFillColors.RelativeLuminance(editor) <= .179
            ? RibbonAccentStateSettings.Wash(theme.EditorTextColor, editor, .05).Start : editor;
    }

    internal static void SetColors(Control control, Color? background, Color foreground)
    {
        if (background is { } color && control.DataBindings[nameof(Control.BackColor)] is null)
        {
            // Flat controls already use their flat paint path. Preserve their visual-style preference.
            if (control is ButtonBase { UseVisualStyleBackColor: true } button)
            {
                button.BackColor = color;
                button.UseVisualStyleBackColor = true;
            }
            else control.BackColor = color;
        }
        if (control.DataBindings[nameof(Control.ForeColor)] is null) control.ForeColor = foreground;
    }
}
