namespace RibbonKit.WinForms;

/// <summary>Applies ribbon appearance colors to standard controls inside application-owned content.</summary>
public static class RibbonContentTheming
{
    /// <summary>Applies the supplied appearance to the root and its supported descendants. Call on the control's UI thread, including before handles are created.</summary>
    /// <param name="root">The root of the control tree to style.</param>
    /// <param name="appearance">The effective appearance supplied by <see cref="IRibbonAppearanceAware"/>.</param>
    /// <param name="excludeSubtree">An optional predicate that skips direct color changes on a control and its descendants. WinForms color inheritance still applies.</param>
    public static void Apply(Control root, RibbonContentAppearance appearance, Func<Control, bool>? excludeSubtree = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(appearance);

        var theme = appearance.Theme;
        var options = theme.OptionsAppearance;
        void ApplyTo(Control control)
        {
            if (control.IsDisposed || control.Disposing || excludeSubtree?.Invoke(control) == true) return;

            switch (control)
            {
                case TextBox or ComboBox or NumericUpDown or ListBox or ListView or TreeView:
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

    private static void SetColors(Control control, Color? background, Color foreground)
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
