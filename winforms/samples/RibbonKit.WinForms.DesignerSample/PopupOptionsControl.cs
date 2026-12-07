using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

// The ribbon passes its palette to this designer-editable UserControl.
public partial class PopupOptionsControl : UserControl, IRibbonAppearanceAware, IRibbonLocalizationAware
{
    private Color _editorBorder = SystemColors.ControlDark;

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

    public void OnRibbonLocalizationChanged(RibbonContentLocalization localization) => RightToLeft = localization.RightToLeft;

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        RibbonContentTheming.ApplyChrome(this, appearance, control => ReferenceEquals(control, validationLabel));
        var theme = appearance.Theme;
        // The application still owns the custom editor outlines and validation ink.
        valueEditorFrame.BackColor = valueEditor.BackColor;
        _editorBorder = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
        valueEditorFrame.Invalidate();
        validationLabel.ForeColor = appearance.IsDarkBackground ? Color.LightSalmon : Color.Firebrick;
    }

    internal TextBox ValueEditor => valueEditor;
    internal ComboBox ModeEditor => modeEditor;
    internal Button ApplyButton => applyButton;
    internal Label Heading => heading;
    internal event EventHandler? Applied;
    internal event EventHandler? Dismissed;

    private void DrawValueEditorFrame(object? sender, PaintEventArgs e)
    {
        using var border = new Pen(_editorBorder);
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
