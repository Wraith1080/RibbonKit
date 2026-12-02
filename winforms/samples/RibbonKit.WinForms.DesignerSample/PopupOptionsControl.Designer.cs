namespace RibbonKitDesignerConsumer;

partial class PopupOptionsControl
{
    private System.ComponentModel.IContainer components = null!;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel actions = null!;
    private Label heading = null!;
    private Label valueLabel = null!;
    private Panel valueEditorFrame = null!;
    private TextBox valueEditor = null!;
    private Label modeLabel = null!;
    private PopupOptionsComboBox modeEditor = null!;
    private CheckBox rememberCheck = null!;
    private Label validationLabel = null!;
    private Button applyButton = null!;
    private Button cancelButton = null!;
    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        layout = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        heading = new Label(); valueLabel = new Label(); valueEditorFrame = new Panel(); valueEditor = new TextBox();
        modeLabel = new Label(); modeEditor = new PopupOptionsComboBox(); rememberCheck = new CheckBox();
        validationLabel = new Label(); applyButton = new Button(); cancelButton = new Button();
        SuspendLayout(); layout.SuspendLayout(); actions.SuspendLayout();
        heading.AutoSize = true; heading.Dock = DockStyle.Fill;
        heading.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        heading.Text = "Popup options"; heading.Margin = new Padding(0, 0, 0, 14);
        valueLabel.AutoSize = true; valueLabel.Dock = DockStyle.Fill; valueLabel.Text = "Value"; valueLabel.Margin = new Padding(0, 0, 0, 4);
        valueEditorFrame.Dock = DockStyle.Fill; valueEditorFrame.Size = new Size(288, 23); valueEditorFrame.TabIndex = 0;
        valueEditorFrame.Margin = new Padding(0, 0, 0, 12);
        valueEditorFrame.Controls.Add(valueEditor);
        valueEditor.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        valueEditor.BorderStyle = BorderStyle.None;
        valueEditor.Location = new Point(3, 3); valueEditor.Size = new Size(282, 17); valueEditor.Text = "Document"; valueEditor.TabIndex = 0;
        valueEditor.Validating += ValueValidating;
        modeLabel.AutoSize = true; modeLabel.Dock = DockStyle.Fill; modeLabel.Text = "Mode"; modeLabel.Margin = new Padding(0, 0, 0, 4);
        modeEditor.DropDownStyle = ComboBoxStyle.DropDownList;
        modeEditor.Items.AddRange(new object[] { "Current selection", "Whole document", "New items only" });
        modeEditor.Dock = DockStyle.Fill; modeEditor.Margin = new Padding(0, 0, 0, 12); modeEditor.SelectedIndex = 0; modeEditor.TabIndex = 1;
        rememberCheck.AutoSize = true; rememberCheck.Dock = DockStyle.Fill; rememberCheck.Margin = new Padding(0, 0, 0, 6);
        rememberCheck.Text = "Remember these options"; rememberCheck.TabIndex = 2;
        validationLabel.AutoSize = true; validationLabel.Dock = DockStyle.Top; validationLabel.Margin = Padding.Empty; validationLabel.ForeColor = Color.Firebrick;
        applyButton.Size = new Size(78, 28); applyButton.Text = "Apply"; applyButton.TabIndex = 0;
        applyButton.CausesValidation = false; applyButton.Click += ApplyClicked;
        cancelButton.Size = new Size(78, 28); cancelButton.Text = "Cancel"; cancelButton.TabIndex = 1;
        cancelButton.CausesValidation = false; cancelButton.Click += CancelClicked;
        AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = SystemColors.Window; Font = new Font("Segoe UI", 9F);
        actions.Name = "actions"; actions.Dock = DockStyle.Fill; actions.AutoSize = true; actions.WrapContents = false; actions.Margin = Padding.Empty;
        actions.FlowDirection = FlowDirection.RightToLeft; actions.TabIndex = 3;
        actions.Controls.Add(cancelButton); actions.Controls.Add(applyButton);
        layout.Name = "layout"; layout.Dock = DockStyle.Fill; layout.Padding = new Padding(16, 12, 16, 16); layout.ColumnCount = 1; layout.RowCount = 8;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(heading, 0, 0); layout.Controls.Add(valueLabel, 0, 1); layout.Controls.Add(valueEditorFrame, 0, 2);
        layout.Controls.Add(modeLabel, 0, 3); layout.Controls.Add(modeEditor, 0, 4); layout.Controls.Add(rememberCheck, 0, 5);
        layout.Controls.Add(validationLabel, 0, 6); layout.Controls.Add(actions, 0, 7);
        Controls.Add(layout);
        Name = "PopupOptionsControl"; Size = new Size(320, 268);
        actions.ResumeLayout(false); layout.ResumeLayout(false); ResumeLayout(false); PerformLayout();
    }
}
