using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

// The ribbon passes its palette to this designer-editable UserControl.
public partial class PopupOptionsControl : UserControl, IRibbonAppearanceAware
{
    public PopupOptionsControl()
    {
        InitializeComponent();
        // Flat controls use the assigned colors and keep their native input and focus.
        rememberCheck.FlatStyle = FlatStyle.Flat;
        applyButton.FlatStyle = cancelButton.FlatStyle = FlatStyle.Flat;
        // Keep the text editor native and paint its outline in the same client
        // area that WinForms captures for the popup animation.
        valueEditorFrame.Paint += DrawValueEditorFrame;
        valueEditorFrame.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) valueEditor.Focus(); };
    }

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        var theme = appearance.Theme;
        var fieldBackground = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
        var fieldForeground = theme.EditorForeground.IsEmpty ? appearance.Foreground : theme.EditorForeground;
        var border = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
        BackColor = appearance.BackgroundColor;
        ForeColor = appearance.Foreground;
        valueEditorFrame.BackColor = valueEditor.BackColor = modeEditor.BackColor = fieldBackground;
        valueEditor.ForeColor = modeEditor.ForeColor = fieldForeground;
        modeEditor.BorderColor = border;
        modeEditor.Invalidate();
        valueEditorFrame.Invalidate();
        rememberCheck.FlatAppearance.BorderColor = border;
        rememberCheck.FlatAppearance.CheckedBackColor = fieldBackground;
        validationLabel.ForeColor = appearance.IsDarkBackground ? Color.LightSalmon : Color.Firebrick;

        var buttons = theme.OptionsAppearance;
        foreach (var button in new[] { applyButton, cancelButton })
        {
            button.BackColor = buttons?.ButtonBackground?.Start ?? fieldBackground;
            button.FlatAppearance.BorderColor = buttons is { ButtonBorderColor.IsEmpty: false } ? buttons.ButtonBorderColor : border;
            button.FlatAppearance.MouseOverBackColor = buttons?.ButtonHoverBackground?.Start ?? Color.Empty;
            button.FlatAppearance.MouseDownBackColor = buttons?.ButtonPressedBackground?.Start ?? Color.Empty;
        }
    }

    internal TextBox ValueEditor => valueEditor;
    internal ComboBox ModeEditor => modeEditor;
    internal Button ApplyButton => applyButton;
    internal Label Heading => heading;
    internal event EventHandler? Applied;
    internal event EventHandler? Dismissed;

    private void DrawValueEditorFrame(object? sender, PaintEventArgs e)
    {
        using var border = new Pen(modeEditor.BorderColor);
        e.Graphics.DrawRectangle(border, 0, 0, valueEditorFrame.ClientSize.Width - 1, valueEditorFrame.ClientSize.Height - 1);
    }

    private void ApplyClicked(object? sender, EventArgs e)
    {
        if (ValidateChildren()) Applied?.Invoke(this, EventArgs.Empty);
    }
    private void CancelClicked(object? sender, EventArgs e) => Dismissed?.Invoke(this, EventArgs.Empty);
    private void ValueValidating(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = string.IsNullOrWhiteSpace(valueEditor.Text);
        validationLabel.Text = e.Cancel ? "Enter a value before applying." : "";
    }
}
