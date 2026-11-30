using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class BackstageInfoControl : UserControl, IRibbonAppearanceAware, IRibbonLocalizationAware
{
    public BackstageInfoControl()
    {
        InitializeComponent();
        titleTextBox.BorderStyle = ownerTextBox.BorderStyle = notesTextBox.BorderStyle = BorderStyle.FixedSingle;
        clearNotesButton.FlatStyle = resetNotesButton.FlatStyle = FlatStyle.Flat;
    }
    public void OnRibbonLocalizationChanged(RibbonContentLocalization localization)
    {
        pageLayout.RightToLeft = localization.RightToLeft;
        bool arabic = localization.UICulture.TwoLetterISOLanguageName == "ar";
        headingLabel.Text = arabic ? "معلومات المستند" : "Document information";
        titleLabel.Text = arabic ? "المستند" : "Document";
        ownerLabel.Text = arabic ? "المالك" : "Owner";
        notesLabel.Text = arabic ? "ملاحظات" : "Notes";
    }

    internal TextBox NotesEditor => notesTextBox;
    private void ClearNotesButton_Click(object? sender, EventArgs e) => notesTextBox.Clear();
    private void ResetNotesButton_Click(object? sender, EventArgs e) => notesTextBox.Text = "Application page notes";

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => RibbonContentTheming.Apply(this, appearance);
}
