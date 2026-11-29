using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class BackstageInfoControl : UserControl, IRibbonAppearanceAware
{
    public BackstageInfoControl()
    {
        InitializeComponent();
        titleTextBox.BorderStyle = ownerTextBox.BorderStyle = notesTextBox.BorderStyle = BorderStyle.FixedSingle;
        clearNotesButton.FlatStyle = resetNotesButton.FlatStyle = FlatStyle.Flat;
    }
    internal TextBox NotesEditor => notesTextBox;
    private void ClearNotesButton_Click(object? sender, EventArgs e) => notesTextBox.Clear();
    private void ResetNotesButton_Click(object? sender, EventArgs e) => notesTextBox.Text = "Application page notes";

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        var theme = appearance.Theme;
        var fieldBackground = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
        var fieldForeground = theme.EditorForeground.IsEmpty ? appearance.Foreground : theme.EditorForeground;
        var border = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
        BackColor = appearance.BackgroundColor;
        ForeColor = appearance.Foreground;
        // The fields are inside pageLayout and the buttons are inside actionsPanel.
        // Native editors need explicit colors; labels inherit the page colors.
        foreach (var field in new[] { titleTextBox, ownerTextBox, notesTextBox })
        {
            field.BackColor = fieldBackground;
            field.ForeColor = fieldForeground;
        }
        foreach (var button in new[] { clearNotesButton, resetNotesButton })
        {
            button.BackColor = theme.OptionsAppearance?.ButtonBackground?.Start ?? fieldBackground;
            button.ForeColor = appearance.Foreground;
            button.FlatAppearance.BorderColor = border;
        }
    }
}
