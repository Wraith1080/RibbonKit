using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using OptionToggleAutomationPeer = RibbonKit.Automation.RibbonToggleButtonAutomationPeer;

namespace RibbonKit.Controls;

// The toolbar displays the source's state. Only the source can change it or invoke its command.
internal sealed class RibbonOptionQuickAccessProxy : RibbonToggleButton
{
    internal static readonly DependencyProperty IsProjectionProperty = DependencyProperty.RegisterAttached(
        "IsProjection", typeof(bool), typeof(RibbonOptionQuickAccessProxy), new PropertyMetadata(false));

    public static bool GetIsProjection(DependencyObject element) => (bool)element.GetValue(IsProjectionProperty);

    private readonly ToggleButton _source;

    internal RibbonOptionQuickAccessProxy(ToggleButton source, RibbonControlSize size)
    {
        _source = source;
        Size = size;
        SetValue(IsProjectionProperty, true);
        SetBinding(IsCheckedProperty, new Binding(nameof(IsChecked)) { Source = source, Mode = BindingMode.OneWay });
    }

    protected override void OnClick()
    {
        if (IsEnabled) KeyTipService.InvokeControl(_source);
    }

    // The native option already raised its routed state event. A projection refresh is visual only.
    protected override void OnChecked(RoutedEventArgs e) { }
    protected override void OnUnchecked(RoutedEventArgs e) { }
    protected override void OnIndeterminate(RoutedEventArgs e) { }

    protected override AutomationPeer OnCreateAutomationPeer() => _source is RibbonRadioButton radio
        ? new RadioOptionPeer(this, radio)
        : base.OnCreateAutomationPeer();

    private sealed class RadioOptionPeer(RibbonOptionQuickAccessProxy owner, RibbonRadioButton source)
        : OptionToggleAutomationPeer(owner), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.RadioButton;

        public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
        {
            PatternInterface.SelectionItem => this,
            PatternInterface.Toggle => null,
            _ => base.GetPattern(patternInterface),
        };

        private ISelectionItemProvider SourceSelection => (ISelectionItemProvider)CreatePeerForElement(source)
            .GetPattern(PatternInterface.SelectionItem)!;

        bool ISelectionItemProvider.IsSelected => owner.IsChecked == true;
        IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => SourceSelection.SelectionContainer;

        void ISelectionItemProvider.Select()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            owner.InvokeFromKeyTip();
        }

        void ISelectionItemProvider.AddToSelection()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            SourceSelection.AddToSelection();
        }

        void ISelectionItemProvider.RemoveFromSelection()
        {
            if (!IsEnabled()) throw new ElementNotEnabledException();
            SourceSelection.RemoveFromSelection();
        }
    }
}
