using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

partial class BackstageInfoControl
{
    private Panel pageViewport = null!;
    private TableLayoutPanel pageLayout = null!;
    private Label headingLabel = null!, helpLabel = null!, titleLabel = null!, ownerLabel = null!, notesLabel = null!;
    private RibbonContentFrame titleFrame = null!, ownerFrame = null!, notesFrame = null!;
    private TextBox titleTextBox = null!, ownerTextBox = null!, notesTextBox = null!;
    private FlowLayoutPanel actionsPanel = null!;
    private Button clearNotesButton = null!, resetNotesButton = null!;
    private void InitializeComponent()
    {
        pageViewport = new Panel(); pageLayout = new TableLayoutPanel();
        headingLabel = new Label(); helpLabel = new Label(); titleLabel = new Label(); ownerLabel = new Label(); notesLabel = new Label();
        titleFrame = new RibbonContentFrame(); ownerFrame = new RibbonContentFrame(); notesFrame = new RibbonContentFrame();
        titleTextBox = new TextBox(); ownerTextBox = new TextBox(); notesTextBox = new TextBox();
        actionsPanel = new FlowLayoutPanel(); clearNotesButton = new Button(); resetNotesButton = new Button();
        SuspendLayout(); pageViewport.SuspendLayout(); pageLayout.SuspendLayout(); actionsPanel.SuspendLayout();
        titleFrame.SuspendLayout(); ownerFrame.SuspendLayout(); notesFrame.SuspendLayout();
        pageViewport.Name = "pageViewport"; pageViewport.Dock = DockStyle.Fill; pageViewport.AutoScroll = true;
        pageLayout.Name = "pageLayout"; pageLayout.Dock = DockStyle.Top; pageLayout.Padding = new Padding(24);
        pageLayout.AutoSize = true; pageLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        pageLayout.ColumnCount = 2; pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pageLayout.RowCount = 6;
        pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); pageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headingLabel.Name = "headingLabel"; headingLabel.Text = "Document information"; headingLabel.AutoSize = true;
        headingLabel.Margin = new Padding(3, 0, 3, 10); pageLayout.Controls.Add(headingLabel, 0, 0); pageLayout.SetColumnSpan(headingLabel, 2);
        helpLabel.Name = "helpLabel"; helpLabel.Text = "This page is a normal UserControl. Edit its layout in BackstageInfoControl.cs → View Designer.";
        helpLabel.AutoSize = true; helpLabel.Dock = DockStyle.Fill; helpLabel.Margin = new Padding(3, 0, 3, 18);
        pageLayout.Controls.Add(helpLabel, 0, 1); pageLayout.SetColumnSpan(helpLabel, 2);
        titleLabel.Name = "titleLabel"; titleLabel.Text = "Document"; titleLabel.AutoSize = true; titleLabel.Anchor = AnchorStyles.Left;
        pageLayout.Controls.Add(titleLabel, 0, 2);
        titleFrame.Name = "titleFrame"; titleFrame.Dock = DockStyle.Fill; titleFrame.AutoSize = true;
        titleFrame.AutoSizeMode = AutoSizeMode.GrowAndShrink; titleFrame.Padding = new Padding(5, 3, 5, 3); titleFrame.TabIndex = 0;
        titleTextBox.Name = "titleTextBox"; titleTextBox.Text = "Quarterly report";
        titleTextBox.BorderStyle = BorderStyle.None; titleTextBox.Dock = DockStyle.Top;
        titleFrame.Controls.Add(titleTextBox);
        pageLayout.Controls.Add(titleFrame, 1, 2);
        ownerLabel.Name = "ownerLabel"; ownerLabel.Text = "Owner"; ownerLabel.AutoSize = true; ownerLabel.Anchor = AnchorStyles.Left;
        pageLayout.Controls.Add(ownerLabel, 0, 3);
        ownerFrame.Name = "ownerFrame"; ownerFrame.Dock = DockStyle.Fill; ownerFrame.AutoSize = true;
        ownerFrame.AutoSizeMode = AutoSizeMode.GrowAndShrink; ownerFrame.Padding = new Padding(5, 3, 5, 3); ownerFrame.TabIndex = 1;
        ownerTextBox.Name = "ownerTextBox"; ownerTextBox.Text = "Example author";
        ownerTextBox.BorderStyle = BorderStyle.None; ownerTextBox.Dock = DockStyle.Top;
        ownerFrame.Controls.Add(ownerTextBox);
        pageLayout.Controls.Add(ownerFrame, 1, 3);
        notesLabel.Name = "notesLabel"; notesLabel.Text = "Notes"; notesLabel.AutoSize = true; notesLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        notesLabel.Margin = new Padding(3, 8, 12, 3); pageLayout.Controls.Add(notesLabel, 0, 4);
        notesFrame.Name = "notesFrame"; notesFrame.Dock = DockStyle.Fill; notesFrame.MinimumSize = new Size(0, 160);
        notesFrame.Padding = new Padding(5, 4, 5, 4); notesFrame.TabIndex = 2;
        notesTextBox.Name = "notesTextBox"; notesTextBox.Multiline = true; notesTextBox.ScrollBars = ScrollBars.Vertical;
        notesTextBox.Text = "Application page notes"; notesTextBox.BorderStyle = BorderStyle.None; notesTextBox.Dock = DockStyle.Fill;
        notesFrame.Controls.Add(notesTextBox);
        pageLayout.Controls.Add(notesFrame, 1, 4);
        actionsPanel.Name = "actionsPanel"; actionsPanel.AutoSize = true; actionsPanel.Dock = DockStyle.Fill;
        actionsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink; actionsPanel.Margin = new Padding(0, 12, 0, 0); actionsPanel.TabIndex = 3;
        clearNotesButton.Name = "clearNotesButton"; clearNotesButton.Text = "Clear notes"; clearNotesButton.AutoSize = true; clearNotesButton.TabIndex = 0;
        resetNotesButton.Name = "resetNotesButton"; resetNotesButton.Text = "Restore example"; resetNotesButton.AutoSize = true; resetNotesButton.TabIndex = 1;
        clearNotesButton.Click += ClearNotesButton_Click; resetNotesButton.Click += ResetNotesButton_Click;
        actionsPanel.Controls.Add(clearNotesButton); actionsPanel.Controls.Add(resetNotesButton);
        pageLayout.Controls.Add(actionsPanel, 0, 5); pageLayout.SetColumnSpan(actionsPanel, 2);
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Size = new Size(640, 420);
        pageViewport.Controls.Add(pageLayout);
        Controls.Add(pageViewport); Name = "BackstageInfoControl";
        titleFrame.ResumeLayout(false); ownerFrame.ResumeLayout(false); notesFrame.ResumeLayout(false);
        actionsPanel.ResumeLayout(false); actionsPanel.PerformLayout(); pageLayout.ResumeLayout(false); pageLayout.PerformLayout();
        pageViewport.ResumeLayout(false); ResumeLayout(false);
    }
}
