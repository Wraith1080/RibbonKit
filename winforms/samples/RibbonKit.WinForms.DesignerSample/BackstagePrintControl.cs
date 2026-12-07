using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class BackstagePrintControl : UserControl, IRibbonAppearanceAware, IRibbonLocalizationAware
{
    public BackstagePrintControl() => InitializeComponent();

    public void OnRibbonLocalizationChanged(RibbonContentLocalization localization) => RightToLeft = localization.RightToLeft;

    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => RibbonContentTheming.ApplyChrome(this, appearance);
}
