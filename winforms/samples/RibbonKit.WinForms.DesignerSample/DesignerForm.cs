using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm : RibbonForm
{
    public DesignerForm()
    {
        InitializeComponent();
        _sampleAppearance = new(ribbon, this);
        RibbonKit.WinForms.Samples.SampleAppearance.ConfigureQuickAccessIconSelector(ribbon, qatIconSelector);
        SynchronizeInputMode();
        SynchronizeThemeGallery();
        ConfigurePopup(selectDropdown, "Select options");
        ConfigurePopup(pasteSplitButton, "Paste options");
        ConfigurePopup(applicationOpen, "Open options");
        pasteSplitButton.Click += (_, _) => statusLabel.Text = "Paste primary action";
        ribbon.Backstage.DocumentName = "Sample document";
        ribbon.Backstage.DocumentStatus = statusLabel.Text ?? "";
        statusLabel.TextChanged += (_, _) => ribbon.Backstage.DocumentStatus = statusLabel.Text ?? "";
    }
    private void ConfigurePopup(RibbonDropDownItem item, string caption)
    {
        if (item.Content is not PopupOptionsControl body) return;
        body.Heading.Text = caption;
        body.Applied += (_, _) => { statusLabel.Text = caption + ": " + body.ValueEditor.Text + " / " + body.ModeEditor.Text; item.CloseDropDown(); };
        body.Dismissed += (_, _) => item.CloseDropDown();
    }
    private void OpenControlSamples_Click(object? sender, EventArgs e)
        => RibbonKit.WinForms.Samples.ControlSamplesWindow.Open(this, ribbon);

    private void OpenMdiWorkspace_Click(object? sender, EventArgs e)
    {
        var existing = OwnedForms.OfType<MdiWorkspaceForm>().FirstOrDefault();
        if (existing is not null) { existing.Activate(); return; }
        var workspace = new MdiWorkspaceForm();
        workspace.Ribbon!.Theme = ribbon.Theme;
        workspace.Ribbon.RightToLeft = ribbon.RightToLeft;
        workspace.Ribbon.AnimationLevel = ribbon.AnimationLevel;
        workspace.Ribbon.TabContentAnimation = ribbon.TabContentAnimation;
        workspace.TitleBarColor = TitleBarColor;
        workspace.TitleBarTintOpacity = TitleBarTintOpacity;
        workspace.AeroFrameTint = AeroFrameTint;
        workspace.AeroFrameTintIntensity = AeroFrameTintIntensity;
        workspace.FrameAppearance = FrameAppearance;
        workspace.Backdrop = Backdrop;
        workspace.Show(this);
    }

    private void documentStylesGallery_ItemPreview(object? sender, RibbonGalleryPreviewEventArgs e) => statusLabel.Text = "Preview: " + e.Item.Text;
    private void documentStylesGallery_ItemPreviewCancelled(object? sender, EventArgs e) => statusLabel.Text = "Selected: " + documentStylesGallery.SelectedItem?.Text;
    private void documentStylesGallery_SelectionCommitted(object? sender, EventArgs e) => statusLabel.Text = "Selected: " + documentStylesGallery.SelectedItem?.Text;

    private void ApplicationExit_Click(object? sender, EventArgs e) => Close();
    private void ApplicationBackstage_Click(object? sender, EventArgs e) => SwitchFileMenu(RibbonFileMenuMode.Backstage);
    private void BackstageApplicationMenu_Click(object? sender, EventArgs e) => SwitchFileMenu(RibbonFileMenuMode.CommandMenu);

    private void SwitchFileMenu(RibbonFileMenuMode mode)
    {
        ribbon.FileMenuMode = mode;
        ribbon.FileMenu.ShowDropDown();
    }


    private void ApplicationCommand_Click(object? sender, EventArgs e) => statusLabel.Text = "Application Menu: " + (sender as RibbonItem)?.Text;

    private void ApplyButton_Click(object? sender, EventArgs e) => statusLabel.Text = "Applied: " + nameField.Value;
    private void FormattingLauncher_Click(object? sender, EventArgs e)
    {
        using var dialog = new FontDialog { Font = Font };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            statusLabel.Text = $"Font options: {dialog.Font.Name}, {dialog.Font.SizeInPoints:G} pt";
    }
    private void BackstageSaveCommand_Click(object? sender, EventArgs e) => statusLabel.Text = "Backstage Save: " + ((BackstageInfoControl?)infoPage.Content)?.NotesEditor.Text;
    private void BackstageOptionsCommand_Click(object? sender, EventArgs e) => statusLabel.Text = "Backstage Options";

    private void saveButton_Click(object sender, EventArgs e)
    {
        MessageBox.Show("Save QAT command clicked");
    }
}
