using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class BackstagePrintControl : UserControl, IRibbonAppearanceAware
{
    public BackstagePrintControl() => InitializeComponent();

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        RibbonContentTheming.Apply(this, appearance);
        var theme = appearance.Theme;
        orientationComboBox.BorderColor = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
        orientationComboBox.Invalidate();
    }
}
