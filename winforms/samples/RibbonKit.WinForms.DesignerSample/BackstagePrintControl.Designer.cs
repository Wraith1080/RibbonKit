using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

partial class BackstagePrintControl
{
    private Panel pageViewport = null!;
    private TableLayoutPanel pageLayout = null!;
    private Label headingLabel = null!, helpLabel = null!;
    private RibbonContentFrame orientationFrame = null!;
    private ComboBox orientationComboBox = null!;
    private CheckBox colorCheckBox = null!;
    private void InitializeComponent()
    {
        pageViewport = new Panel(); pageLayout = new TableLayoutPanel(); headingLabel = new Label(); helpLabel = new Label();
        orientationFrame = new RibbonContentFrame(); orientationComboBox = new ComboBox(); colorCheckBox = new CheckBox();
        SuspendLayout(); pageViewport.SuspendLayout(); pageLayout.SuspendLayout(); orientationFrame.SuspendLayout();
        pageViewport.Name = "pageViewport"; pageViewport.Dock = DockStyle.Fill; pageViewport.AutoScroll = true;
        pageLayout.Name = "pageLayout"; pageLayout.Dock = DockStyle.Top; pageLayout.Padding = new Padding(24);
        pageLayout.AutoSize = true; pageLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pageLayout.ColumnCount = 1; pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pageLayout.RowCount = 4;
        pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headingLabel.Name = "headingLabel"; headingLabel.AutoSize = true; headingLabel.Text = "Print settings";
        helpLabel.Name = "helpLabel"; helpLabel.AutoSize = true; helpLabel.Text = "A second UserControl page. These example settings do not send a print job.";
        helpLabel.Dock = DockStyle.Fill; helpLabel.Margin = new Padding(3, 10, 3, 18);
        orientationFrame.Name = "orientationFrame"; orientationFrame.Dock = DockStyle.Fill; orientationFrame.AutoSize = true;
        orientationFrame.AutoSizeMode = AutoSizeMode.GrowAndShrink; orientationFrame.Padding = new Padding(5, 3, 5, 3);
        orientationFrame.MaximumSize = new Size(300, 0); orientationFrame.TabIndex = 0;
        orientationComboBox.Name = "orientationComboBox"; orientationComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        orientationComboBox.Items.AddRange(new object[] { "Portrait", "Landscape" }); orientationComboBox.SelectedIndex = 0;
        orientationComboBox.Dock = DockStyle.Top; orientationComboBox.AccessibleName = "Orientation";
        orientationFrame.Controls.Add(orientationComboBox);
        colorCheckBox.Name = "colorCheckBox"; colorCheckBox.AutoSize = true; colorCheckBox.Text = "Print in color"; colorCheckBox.Checked = true; colorCheckBox.TabIndex = 1;
        pageLayout.Controls.Add(headingLabel, 0, 0); pageLayout.Controls.Add(helpLabel, 0, 1);
        pageLayout.Controls.Add(orientationFrame, 0, 2); pageLayout.Controls.Add(colorCheckBox, 0, 3);
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Size = new Size(640, 420);
        pageViewport.Controls.Add(pageLayout);
        Controls.Add(pageViewport); Name = "BackstagePrintControl";
        orientationFrame.ResumeLayout(false); pageLayout.ResumeLayout(false); pageLayout.PerformLayout();
        pageViewport.ResumeLayout(false); ResumeLayout(false);
    }
}
