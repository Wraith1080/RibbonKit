using System.Runtime.InteropServices;

namespace RibbonKit.WinForms.Accessibility;

// SDK UIAutomationCore.h, in vtable order. ComImport permits QueryInterface
// on these internal contracts without adding application-facing API.
[ComImport, Guid("c7935180-6fb3-4201-b174-7df73adbf64a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INativeValueProvider
{
    [PreserveSig] int SetValue([MarshalAs(UnmanagedType.LPWStr)] string value);
    [PreserveSig] int Value([MarshalAs(UnmanagedType.BStr)] out string value);
    [PreserveSig] int IsReadOnly([MarshalAs(UnmanagedType.Bool)] out bool value);
}

[ComImport, Guid("b38b8077-1fc3-42a5-8cae-d40c2215055a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INativeScrollProvider
{
    [PreserveSig] int Scroll(int horizontal, int vertical);
    [PreserveSig] int SetScrollPercent(double horizontal, double vertical);
    [PreserveSig] int HorizontalScrollPercent(out double value);
    [PreserveSig] int VerticalScrollPercent(out double value);
    [PreserveSig] int HorizontalViewSize(out double value);
    [PreserveSig] int VerticalViewSize(out double value);
    [PreserveSig] int HorizontallyScrollable([MarshalAs(UnmanagedType.Bool)] out bool value);
    [PreserveSig] int VerticallyScrollable([MarshalAs(UnmanagedType.Bool)] out bool value);
}

internal partial class RibbonNativeProvider : INativeValueProvider, INativeScrollProvider
{
    internal const int InvalidOperation = unchecked((int)0x80131509), InvalidArgument = unchecked((int)0x80070057);

    private int Change(Func<int> action)
    {
        int status = Read(action, out int result, enabled: true);
        return status < 0 ? status : result;
    }
    public int SetValue(string value) => Change(() => node.SetEditorValue(value));
    public int Value(out string value) => Read(() => node.EditorValue, out value);
    public int IsReadOnly(out bool value) => Read(() => node.ReadOnlyValue, out value);
    public int Scroll(int horizontal, int vertical) => Change(() => node.MoveScroll(horizontal, vertical, false));
    public int SetScrollPercent(double horizontal, double vertical) => Change(() => node.MoveScroll(horizontal, vertical, true));
    public int HorizontalScrollPercent(out double value) => Read(() => node.ScrollRange.Percent(false), out value);
    public int VerticalScrollPercent(out double value) => Read(() => node.ScrollRange.Percent(true), out value);
    public int HorizontalViewSize(out double value) => Read(() => node.ScrollRange.Size(false), out value);
    public int VerticalViewSize(out double value) => Read(() => node.ScrollRange.Size(true), out value);
    public int HorizontallyScrollable(out bool value) => Read(() => node.ScrollRange.CanScroll(false), out value);
    public int VerticallyScrollable(out bool value) => Read(() => node.ScrollRange.CanScroll(true), out value);
}

internal readonly record struct AutomationScrollRange(int Offset, int Viewport, int Extent, bool Vertical = false)
{
    internal int Maximum => Math.Max(0, Extent - Viewport);
    internal bool CanScroll(bool vertical) => Vertical == vertical && Maximum > 0;
    internal double Percent(bool vertical) => CanScroll(vertical) ? 100d * Offset / Maximum : -1;
    internal double Size(bool vertical) => CanScroll(vertical) ? 100d * Viewport / Extent : 100;
}

internal partial class RibbonAutomationNode
{
    private bool HasValue => Command is RibbonTextBoxItem or RibbonComboBoxItem;
    internal string EditorValue => Command is IRibbonEditorItem editor ? editor.Value : "";
    internal bool ReadOnlyValue => Element is RibbonQuickAccessComboBoxReference || Command switch
    {
        RibbonTextBoxItem text => text.ReadOnly,
        RibbonComboBoxItem combo => !combo.IsEditable || Target?.Size == RibbonItemSize.Small,
        _ => true
    };

    internal int SetEditorValue(string value)
    {
        if (ReadOnlyValue) return RibbonNativeProvider.InvalidOperation;
        int limit = Command is RibbonTextBoxItem text ? text.MaxLength : ((RibbonComboBoxItem)Command!).MaxLength;
        if (value is null || value.IndexOfAny(['\r', '\n']) >= 0 || limit > 0 && value.Length > limit)
            return RibbonNativeProvider.InvalidArgument;
        // Go through TextChanged so the existing draft, validation and Escape
        // transaction is the same one used by native keyboard input.
        SetFocus();
        Control? editor = Command is RibbonTextBoxItem box ? Root.Ribbon.Editors.EditorFor(box)
            : Root.Ribbon.Editors.EditorFor((RibbonComboBoxItem)Command!);
        if (editor is not { ContainsFocus: true, Enabled: true } || !Enabled || ReadOnlyValue)
            return RibbonNativeProvider.InvalidOperation;
        editor.Text = value;
        return 0;
    }

    internal AutomationScrollRange ScrollRange
    {
        get
        {
            if (Strip is { } strip) return new(strip.LayoutSnapshot.Row, 1, strip.LayoutSnapshot.LastRow + 1, true);
            if (Root.Surface is { } popup) return this == Root ? popup.AutomationScrollRange : default;
            if (this != Root && !TabList || Root.Ribbon.IsBackstageOpen && !TabList) return default;
            return Root.Ribbon.AutomationScrollRange(TabList);
        }
    }

    internal int MoveScroll(double horizontal, double vertical, bool percent)
    {
        var range = ScrollRange;
        double request = range.Vertical ? vertical : horizontal;
        double other = range.Vertical ? horizontal : vertical;
        double unchanged = percent ? -1 : 2; // UIA_NO_SCROLL or ScrollAmount.NoAmount
        if (other != unchanged || range.Maximum == 0) return RibbonNativeProvider.InvalidOperation;
        if (request == unchanged) return 0;
        if (!double.IsFinite(request) || request < 0 || request > (percent ? 100 : 4)) return RibbonNativeProvider.InvalidArgument;
        int small = Math.Min(120, Math.Max(1, range.Viewport / 3));
        int delta = percent ? (int)Math.Round(request * range.Maximum / 100) - range.Offset : request switch
        {
            0 => -range.Viewport, 1 => -small, 3 => small, _ => range.Viewport
        };
        if (Strip is { } strip) strip.ScrollRow(delta);
        else if (Root.Surface is { } popup) popup.AutomationScroll(delta);
        else Root.Ribbon.Scroll(TabList, delta);
        return 0;
    }
}
