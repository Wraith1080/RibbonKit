using System.ComponentModel;

namespace RibbonKit.WinForms;

/// <summary>The permitted steps when a group no longer fits.</summary>
public enum RibbonGroupReductionMode
{
    /// <summary>Collapses directly to a group opener.</summary>
    Collapse,
    /// <summary>Reduces item sizes without collapsing the group.</summary>
    Resize,
    /// <summary>Reduces item sizes before collapsing the group.</summary>
    ResizeThenCollapse
}
/// <summary>The presentation size of a ribbon command.</summary>
public enum RibbonItemSize
{
    /// <summary>The large command presentation.</summary>
    Large,
    /// <summary>The medium command presentation.</summary>
    Medium,
    /// <summary>The small command presentation.</summary>
    Small
}

/// <summary>Controls the displayed position of a contextual tab.</summary>
public enum RibbonContextualTabPlacement
{
    /// <summary>Uses the original authored or merged position.</summary>
    Original,
    /// <summary>Places the tab in the first group of visible tabs.</summary>
    First,
    /// <summary>Places the tab in the last group of visible tabs.</summary>
    Last,
    /// <summary>Uses the tab's ContextualIndex within the visible tab row.</summary>
    Custom
}

/// <summary>A tab owning a collection of ribbon groups.</summary>
public sealed partial class RibbonTab : RibbonElement
{
    private bool _isContextual;
    private Color _contextualColor = Color.Empty;
    private RibbonContextualTabPlacement _contextualPlacement;
    private int _contextualIndex;
    /// <summary>Initializes a RibbonTab instance.</summary>
    public RibbonTab() => Groups = new(this);
    /// <summary>Gets the stable, owned group collection.</summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RibbonGroupCollection Groups
    {
        get;
    }
    /// <summary>Gets or sets whether this tab uses contextual header colors and placement. Visibility and selection remain application-controlled.</summary>
    [Category("Appearance"), Bindable(true), DefaultValue(false)]
    public bool IsContextual
    {
        get => _isContextual;
        set
        {
            Ribbon?.VerifyAccess();
            if (_isContextual == value) return;
            _isContextual = value;
            Changed(_contextualPlacement != RibbonContextualTabPlacement.Original);
            IsContextualChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Gets or sets the contextual header tint. Color.Empty uses the current ribbon theme accent; ordinary tabs ignore this value.</summary>
    [Category("Appearance"), Bindable(true), DefaultValue(typeof(Color), "")]
    public Color ContextualColor
    {
        get => _contextualColor;
        set
        {
            Ribbon?.VerifyAccess();
            if (_contextualColor == value) return;
            _contextualColor = value; Changed(false); ContextualColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Gets or sets the visible position of a contextual tab. The default is Original. First and Last keep their relative authored or merged order.</summary>
    [Category("Layout"), Bindable(true), DefaultValue(RibbonContextualTabPlacement.Original)]
    [Description("Position of a contextual tab in the visible tab row. Original follows the authored or merged order.")]
    public RibbonContextualTabPlacement ContextualPlacement
    {
        get => _contextualPlacement;
        set
        {
            Ribbon?.VerifyAccess();
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_contextualPlacement == value) return;
            _contextualPlacement = value;
            Changed(IsContextual);
            ContextualPlacementChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Gets or sets the nonnegative, zero-based visible tab position used by Custom placement. Positions are clamped between First and Last tabs. Tabs requesting the same index retain their original relative order.</summary>
    [Category("Layout"), Bindable(true), DefaultValue(0)]
    [Description("Zero-based position among visible tabs for Custom placement, in logical reading order.")]
    public int ContextualIndex
    {
        get => _contextualIndex;
        set
        {
            Ribbon?.VerifyAccess();
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            if (_contextualIndex == value) return;
            _contextualIndex = value;
            Changed(IsContextual && _contextualPlacement == RibbonContextualTabPlacement.Custom);
            ContextualIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after IsContextual changes.</summary>
    public event EventHandler? IsContextualChanged;
    /// <summary>Occurs after ContextualColor changes.</summary>
    public event EventHandler? ContextualColorChanged;
    /// <summary>Occurs after ContextualPlacement changes.</summary>
    public event EventHandler? ContextualPlacementChanged;
    /// <summary>Occurs after ContextualIndex changes.</summary>
    public event EventHandler? ContextualIndexChanged;
    internal override IEnumerable<RibbonElement> Children => Groups;
}

/// <summary>The arrangement of commands inside an expanded group.</summary>
public enum RibbonGroupLayout
{
    /// <summary>Packs up to three Small or Medium commands per column.</summary>
    Columns,
    /// <summary>Flows Small and Medium commands horizontally in their explicitly assigned rows.</summary>
    TwoRows,
    /// <summary>Flows Small and Medium commands horizontally in three explicitly assigned rows.</summary>
    ThreeRows
}

/// <summary>The explicit row of a Small or Medium command in a TwoRows or ThreeRows group.</summary>
public enum RibbonItemRow
{
    /// <summary>The first (top) row.</summary>
    First,
    /// <summary>The second row.</summary>
    Second,
    /// <summary>The third (bottom) row. TwoRows places this in its final row to keep commands visible when the group layout changes.</summary>
    Third
}

/// <summary>A captioned group with an explicit reduction policy.</summary>
public sealed class RibbonGroup : RibbonElement
{
    private IRibbonIcon? _icon;
    private RibbonGroupLauncherItem? _dialogLauncher;
    private RibbonGroupReductionMode _reductionMode;
    private int? _priority;
    private bool _canResize = true;
    private RibbonGroupLayout _layout;
    /// <summary>Gets or sets the expanded layout. TwoRows and ThreeRows use each item's Row; Large commands and separators span all rows and start a new section. Full-group flyouts use the same layout.</summary>
    [Category("Layout"), DefaultValue(RibbonGroupLayout.Columns), Description("Columns automatically packs up to three items vertically. TwoRows and ThreeRows flow Small/Medium items horizontally in their assigned rows. Large items and separators start a new section.")]
    public RibbonGroupLayout Layout
    {
        get => _layout;
        set
        {
            Ribbon?.VerifyAccess();
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_layout == value) return;
            _layout = value; Changed();
        }
    }
    /// <summary>Initializes a RibbonGroup instance.</summary>
    public RibbonGroup() => Items = new(this);
    /// <summary>Gets or sets a borrowed vector icon for collapsed, QAT and customization presentations. The group never disposes the icon.</summary>
    [Category("Appearance"), DefaultValue(null), Localizable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public IRibbonIcon? Icon { get => _icon; set { Ribbon?.VerifyAccess(); if (ReferenceEquals(_icon, value)) return; _icon = value; Changed(); } }
    private bool ShouldSerializeIcon() => Icon is RibbonSvgIcon;
    /// <summary>Gets the stable, owned command collection.</summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RibbonItemCollection Items
    {
        get;
    }
    /// <summary>Gets or sets the owned button shown in the trailing corner of the group caption and in full-group flyouts.</summary>
    [Category("Behavior"), DefaultValue(null), Description("The group's dialog launcher. Use Edit Ribbon to create and select the component.")]
    public RibbonGroupLauncherItem? DialogLauncher
    {
        get => _dialogLauncher;
        set
        {
            var ribbon = Ribbon;
            ribbon?.VerifyAccess();
            if (ReferenceEquals(value, _dialogLauncher)) return;
            if (value is not null)
            {
                if (value.IsDisposed) throw new ObjectDisposedException(nameof(value));
                if (value.Parent is not null) throw new InvalidOperationException("The dialog launcher already has an owner.");
                if (ribbon is not null) ribbon.ValidateAddition(value, _dialogLauncher);
                else
                {
                    RibbonElement root = this;
                    while (root.Parent is RibbonElement parent) root = parent;
                    if (root.Tree().Any(element => !ReferenceEquals(element, _dialogLauncher) && element.Id == value.Id))
                        throw new ArgumentException("Duplicate component identity: " + value.Id, nameof(value));
                }
            }
            if (_dialogLauncher is not null) _dialogLauncher.Parent = null;
            _dialogLauncher = value;
            if (value is not null)
            {
                value.Parent = this;
                value.BindingContext = BindingContext;
            }
            Changed();
        }
    }
    /// <summary>Gets or sets the permitted group reduction steps.</summary>
    [DefaultValue(RibbonGroupReductionMode.Collapse), Category("Layout")]
    public RibbonGroupReductionMode ReductionMode
    {
        get => _reductionMode; set
        {
            Ribbon?.VerifyAccess();
            if (!Enum.IsDefined(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_reductionMode == value)
                return;
            _reductionMode = value;
            Changed();
        }
    }
    /// <summary>Gets or sets reduction order: higher explicit priorities reduce first; null uses width order.</summary>
    [DefaultValue(null), Category("Layout")]
    public int? ReductionPriority
    {
        get => _priority; set
        {
            Ribbon?.VerifyAccess();
            if (_priority == value)
                return;
            _priority = value;
            Changed();
        }
    }
    /// <summary>Gets or sets whether the group can reduce or collapse.</summary>
    [DefaultValue(true), Category("Layout")]
    public bool CanResize
    {
        get => _canResize; set
        {
            Ribbon?.VerifyAccess();
            if (_canResize == value)
                return;
            _canResize = value;
            Changed();
        }
    }
    internal RibbonGroupLauncherItem? VisibleLauncher => _dialogLauncher is { Visible: true } launcher ? launcher : null;
    internal override IEnumerable<RibbonElement> Children => _dialogLauncher is { } launcher ? Items.Append(launcher) : Items;
}

/// <summary>The base for ribbon commands and popup rows.</summary>
public abstract class RibbonItem : RibbonElement
{
    private RibbonBackstageEntryLayout _backstageNavigationLayout;
    /// <summary>Gets or sets the layout of this entry in the Backstage navigation rail. Auto follows the Backstage default. Separators and the More popup keep their own layout.</summary>
    [Category("Backstage"), DefaultValue(RibbonBackstageEntryLayout.Auto)]
    [Description("Auto follows the Backstage navigation layout. Choose Row or IconAboveText to override it for this entry.")]
    public RibbonBackstageEntryLayout BackstageNavigationLayout
    {
        get => _backstageNavigationLayout;
        set
        {
            Ribbon?.VerifyAccess();
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_backstageNavigationLayout == value) return;
            _backstageNavigationLayout = value;
            if (Parent is RibbonBackstage) Changed();
        }
    }

    private RibbonItemRow _row;
    /// <summary>Gets or sets the explicit row in a TwoRows or ThreeRows group. Commands flow in collection order within each row. Third uses the final row in TwoRows. Ignored by Large commands, separators, menus and Simplified inline presentations.</summary>
    [Category("Layout"), DefaultValue(RibbonItemRow.First), Description("First, Second or Third row within a TwoRows/ThreeRows group. Third uses the final row in TwoRows. Use a Small or Medium SizePolicy; Large items span all rows. Ignored by automatic column layouts and menus.")]
    public RibbonItemRow Row
    {
        get => _row;
        set
        {
            Ribbon?.VerifyAccess();
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_row == value) return;
            _row = value; Changed();
        }
    }
    private RibbonSimplifiedPlacement _simplifiedPlacement;
    private RibbonItemSize _simplifiedSize = RibbonItemSize.Medium;
    private int _simplifiedPriority;
    /// <summary>Gets or sets authored Simplified placement. Overflow keeps full-group access; a user selection overrides this default.</summary>
    [Category("Simplified"), DefaultValue(RibbonSimplifiedPlacement.Overflow)]
    public RibbonSimplifiedPlacement SimplifiedPlacement { get => _simplifiedPlacement; set { Ribbon?.VerifyAccess(); if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value)); if (_simplifiedPlacement == value) return; _simplifiedPlacement = value; Changed(); } }
    /// <summary>Gets or sets Small (icon only) or Medium (icon and label) Simplified presentation independently of SizePolicy.</summary>
    [Category("Simplified"), DefaultValue(RibbonItemSize.Medium)]
    public RibbonItemSize SimplifiedSize { get => _simplifiedSize; set { Ribbon?.VerifyAccess(); if (value is not (RibbonItemSize.Small or RibbonItemSize.Medium)) throw new ArgumentOutOfRangeException(nameof(value)); if (_simplifiedSize == value) return; _simplifiedSize = value; Changed(); } }
    /// <summary>Gets or sets authored retention priority. Higher values stay inline longer; ties displace from the end.</summary>
    [Category("Simplified"), DefaultValue(0)]
    public int SimplifiedPriority { get => _simplifiedPriority; set { Ribbon?.VerifyAccess(); if (_simplifiedPriority == value) return; _simplifiedPriority = value; Changed(); } }
    private string _accessibleName = "", _description = "";
    private string _screenTipTitle = "", _screenTipDescription = "";
    private string _menuDescription = "";
    private Image? _image, _largeImage;
    private IRibbonIcon? _icon;
    private RibbonSizePolicy _sizePolicy = RibbonSizePolicy.Fixed(RibbonItemSize.Large);
    /// <summary>Gets or sets optional inline descriptive text for command-menu rows. At most two lines are displayed; native editors do not display descriptions. This is independent of ScreenTipDescription.</summary>
    [DefaultValue(""), Localizable(true), Category("Appearance")]
    public string MenuDescription
    {
        get => _menuDescription;
        set
        {
            Ribbon?.VerifyAccess();
            value ??= "";
            if (_menuDescription == value) return;
            _menuDescription = value;
            Changed();
        }
    }
    /// <summary>Gets or sets the passive hover tip title. Empty uses the complete Text caption, including text ellipsized on screen.</summary>
    [DefaultValue(""), Localizable(true), Category("Appearance")]
    public string ScreenTipTitle
    {
        get => _screenTipTitle;
        set
        {
            Ribbon?.VerifyAccess();
            value ??= "";
            if (_screenTipTitle == value) return;
            _screenTipTitle = value;
            Changed(false);
        }
    }
    /// <summary>Gets or sets optional descriptive text for the passive hover tip, including for disabled items. This does not change command or accessibility state.</summary>
    [DefaultValue(""), Localizable(true), Category("Appearance")]
    public string ScreenTipDescription
    {
        get => _screenTipDescription;
        set
        {
            Ribbon?.VerifyAccess();
            value ??= "";
            if (_screenTipDescription == value) return;
            _screenTipDescription = value;
            Changed(false);
        }
    }
    /// <summary>Gets or sets the accessible label; empty uses Text.</summary>
    [DefaultValue(""), Localizable(true), Category("Accessibility")]
    public string AccessibleName
    {
        get => _accessibleName; set
        {
            Ribbon?.VerifyAccess();
            _accessibleName = value ?? "";
            Changed(false);
        }
    }
    /// <summary>Gets or sets the help text exposed to accessibility clients.</summary>
    [DefaultValue(""), Localizable(true), Category("Accessibility")]
    public string AccessibleDescription
    {
        get => _description; set
        {
            Ribbon?.VerifyAccess();
            _description = value ?? "";
            Changed(false);
        }
    }
    /// <summary>Gets or sets a borrowed small image; the caller retains disposal ownership.</summary>
    [DefaultValue(null), Category("Appearance"), Localizable(true)]
    public Image? Image
    {
        get => _image; set
        {
            Ribbon?.VerifyAccess();
            _image = value;
            Changed();
        }
    }
    /// <summary>Gets or sets a borrowed large image; the caller retains disposal ownership.</summary>
    [DefaultValue(null), Category("Appearance"), Localizable(true)]
    public Image? LargeImage
    {
        get => _largeImage; set
        {
            Ribbon?.VerifyAccess();
            _largeImage = value;
            Changed();
        }
    }
    /// <summary>Gets or sets a borrowed vector icon provider. RibbonSvgIcon supports designer serialization; custom providers remain code-authored.</summary>
    [Browsable(false), Localizable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public IRibbonIcon? Icon
    {
        get => _icon; set
        {
            Ribbon?.VerifyAccess();
            _icon = value;
            Changed();
        }
    }
    private bool ShouldSerializeIcon() => Icon is RibbonSvgIcon;
    /// <summary>Gets or sets the item size used at each group reduction step.</summary>
    [Category("Layout")]
    public RibbonSizePolicy SizePolicy
    {
        get => _sizePolicy; set
        {
            Ribbon?.VerifyAccess();
            if (_sizePolicy == value)
                return;
            _sizePolicy = value;
            Changed();
        }
    }
    private bool ShouldSerializeSizePolicy() => SizePolicy != RibbonSizePolicy.Fixed(RibbonItemSize.Large);
    private void ResetSizePolicy() => SizePolicy = RibbonSizePolicy.Fixed(RibbonItemSize.Large);
    /// <summary>Activates the command through the shared activation path.</summary>
    public abstract void PerformClick();
}

/// <summary>A command activated by mouse, keyboard or automation.</summary>
[DefaultEvent(nameof(Click))]
public class RibbonButtonItem : RibbonItem
{
    /// <summary>Occurs once after successful activation and any state change.</summary>
    public event EventHandler? Click;
    /// <summary>Activates once through the same path as native input and automation.</summary>
    public override void PerformClick()
    {
        Ribbon?.VerifyAccess();
        Ribbon?.ScreenTips.Cancel();
        if (!EffectiveEnabled || !Visible)
            return;
        if (Ribbon?.CommandCatalog.Structure.Invoke(this) == true) return;
        BeforeClick();
        if (!IsDisposed)
            Click?.Invoke(this, EventArgs.Empty);
    }
    /// <summary>Updates command state immediately before Click is raised.</summary>
    protected virtual void BeforeClick()
    {
    }
}

/// <summary>An optional group-caption button with a standard Click event. Assign it to <see cref="RibbonGroup.DialogLauncher"/>.</summary>
public sealed class RibbonGroupLauncherItem : RibbonButtonItem
{
    /// <summary>Initializes a launcher. An empty Text uses the localized More options label.</summary>
    public RibbonGroupLauncherItem() { }

    internal override string DisplayText => Text.Length == 0 ? RibbonLocalization.GetString("GroupDialogLauncher") : Text;
}

/// <summary>A two-state command that changes Checked before Click.</summary>
public sealed class RibbonToggleItem : RibbonButtonItem
{
    private bool _checked;
    /// <summary>Gets or sets the two-state value; assignment raises no Click event.</summary>
    [DefaultValue(false), Bindable(true), Category("Behavior")]
    public bool Checked
    {
        get => _checked; set
        {
            Ribbon?.VerifyAccess();
            if (_checked == value)
                return;
            _checked = value;
            Changed(false);
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after Checked changes and before an activating Click.</summary>
    public event EventHandler? CheckedChanged;
    /// <inheritdoc />
    protected override void BeforeClick() => Checked = !Checked;
}

/// <summary>A command that opens owned popup rows without a primary Click action.</summary>
public partial class RibbonDropDownItem : RibbonItem
{
    /// <summary>Gets whether this item's owned popup is currently open.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDropDownOpen => Ribbon is { } ribbon && (ribbon.Popups.IsExpanded(this) || ReferenceEquals(this, ribbon.FileMenu) && ribbon.IsBackstageOpen);
    /// <summary>Initializes a RibbonDropDownItem instance.</summary>
    public RibbonDropDownItem() => Items = new(this);
    /// <summary>Gets the stable, owned command collection.</summary>
    [Editor("RibbonKit.WinForms.Design.MenuItemCollectionEditor, RibbonKit.WinForms.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RibbonItemCollection Items
    {
        get;
    }
    /// <summary>Occurs before opening; cancellation prevents the popup.</summary>
    public event CancelEventHandler? DropDownOpening;
    /// <summary>Occurs after the owned popup closes.</summary>
    public event EventHandler? DropDownClosed;
    /// <summary>Opens the popup when attached, visible and enabled.</summary>
    public void ShowDropDown()
    {
        Ribbon?.VerifyAccess();
        if (EffectiveEnabled && Visible)
            Ribbon?.OpenDropDown(this);
    }
    /// <summary>Closes this popup and restores keyboard focus.</summary>
    public void CloseDropDown()
    {
        Ribbon?.VerifyAccess();
        Ribbon?.CloseDropDown(this);
    }
    /// <inheritdoc />
    public override void PerformClick() => ShowDropDown();
    internal bool CanOpen()
    {
        var e = new CancelEventArgs();
        DropDownOpening?.Invoke(this, e);
        return !e.Cancel && EffectiveEnabled && Visible && Ribbon is not null;
    }
    internal void OnClosed() => DropDownClosed?.Invoke(this, EventArgs.Empty);
    internal override IEnumerable<RibbonElement> Children => Items;
}
