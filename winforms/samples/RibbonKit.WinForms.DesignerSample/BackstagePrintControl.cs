using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class BackstagePrintControl : UserControl, IRibbonAppearanceAware
{
    public BackstagePrintControl() => InitializeComponent();

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        var theme = appearance.Theme;
        var fieldBackground = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
        var fieldForeground = theme.EditorForeground.IsEmpty ? appearance.Foreground : theme.EditorForeground;
        BackColor = appearance.BackgroundColor;
        ForeColor = appearance.Foreground;
        orientationComboBox.BackColor = fieldBackground;
        orientationComboBox.ForeColor = fieldForeground;
        orientationComboBox.BorderColor = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
        orientationComboBox.Invalidate();
    }
}
