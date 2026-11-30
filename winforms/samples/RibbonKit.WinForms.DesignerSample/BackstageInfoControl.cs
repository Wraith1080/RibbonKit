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

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => RibbonContentTheming.Apply(this, appearance);
}
