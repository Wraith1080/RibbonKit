using System.ComponentModel;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    private bool _isSimplifiedRibbonEnabled = true;
    private bool _canUserCustomizeRibbon = true;
    private bool _canUserCustomizeQuickAccess = true;
    private bool _canUserRepositionQuickAccess = true;
    private bool _canUserToggleQuickAccessVisibility = true;
    private bool _canUserMinimizeRibbon = true;
    private bool _canUserChangeLayoutMode = true;
    private bool _canUserChangeDensity = true;

    /// <summary>Gets or sets whether the Simplified Ribbon is available. Disabling it displays Classic while retaining the application's requested layout and Simplified preferences.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool IsSimplifiedRibbonEnabled
    {
        get => _isSimplifiedRibbonEnabled;
        set
        {
            VerifyAccess();
            if (_isSimplifiedRibbonEnabled == value || _disposing) return;
            _isSimplifiedRibbonEnabled = value;
            RefreshLayoutMode(animate: false);
            CloseCustomizationMenu(restoreFocus: true);
            UserPermissionsChanged?.Invoke(this, EventArgs.Empty);
            IsSimplifiedRibbonEnabledChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after <see cref="IsSimplifiedRibbonEnabled"/> changes.</summary>
    public event EventHandler? IsSimplifiedRibbonEnabledChanged;

    /// <summary>Gets or sets whether users can edit Ribbon structure and Simplified command selections.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserCustomizeRibbon
    {
        get => _canUserCustomizeRibbon;
        set => SetUserPermission(ref _canUserCustomizeRibbon, value, CanUserCustomizeRibbonChanged);
    }
    /// <summary>Occurs after <see cref="CanUserCustomizeRibbon"/> changes.</summary>
    public event EventHandler? CanUserCustomizeRibbonChanged;

    /// <summary>Gets or sets whether users can add, remove or reorder Quick Access Toolbar commands.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserCustomizeQuickAccess
    {
        get => _canUserCustomizeQuickAccess;
        set => SetUserPermission(ref _canUserCustomizeQuickAccess, value, CanUserCustomizeQuickAccessChanged);
    }
    /// <summary>Occurs after <see cref="CanUserCustomizeQuickAccess"/> changes.</summary>
    public event EventHandler? CanUserCustomizeQuickAccessChanged;

    /// <summary>Gets or sets whether users can change the Quick Access Toolbar position.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserRepositionQuickAccess
    {
        get => _canUserRepositionQuickAccess;
        set => SetUserPermission(ref _canUserRepositionQuickAccess, value, CanUserRepositionQuickAccessChanged);
    }
    /// <summary>Occurs after <see cref="CanUserRepositionQuickAccess"/> changes.</summary>
    public event EventHandler? CanUserRepositionQuickAccessChanged;

    /// <summary>Gets or sets whether users can show or hide the Quick Access Toolbar.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserToggleQuickAccessVisibility
    {
        get => _canUserToggleQuickAccessVisibility;
        set => SetUserPermission(ref _canUserToggleQuickAccessVisibility, value, CanUserToggleQuickAccessVisibilityChanged);
    }
    /// <summary>Occurs after <see cref="CanUserToggleQuickAccessVisibility"/> changes.</summary>
    public event EventHandler? CanUserToggleQuickAccessVisibilityChanged;

    /// <summary>Gets or sets whether users can minimize or restore the Ribbon.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserMinimizeRibbon
    {
        get => _canUserMinimizeRibbon;
        set => SetUserPermission(ref _canUserMinimizeRibbon, value, CanUserMinimizeRibbonChanged, refreshHeader: true);
    }
    /// <summary>Occurs after <see cref="CanUserMinimizeRibbon"/> changes.</summary>
    public event EventHandler? CanUserMinimizeRibbonChanged;

    /// <summary>Gets or sets whether users can switch between Classic and Simplified layouts.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserChangeLayoutMode
    {
        get => _canUserChangeLayoutMode;
        set => SetUserPermission(ref _canUserChangeLayoutMode, value, CanUserChangeLayoutModeChanged);
    }
    /// <summary>Occurs after <see cref="CanUserChangeLayoutMode"/> changes.</summary>
    public event EventHandler? CanUserChangeLayoutModeChanged;

    /// <summary>Gets or sets whether applications should enable their user-facing Ribbon density selectors.</summary>
    [Category("Behavior"), DefaultValue(true), Bindable(true)]
    public bool CanUserChangeDensity
    {
        get => _canUserChangeDensity;
        set => SetUserPermission(ref _canUserChangeDensity, value, CanUserChangeDensityChanged);
    }
    /// <summary>Occurs after <see cref="CanUserChangeDensity"/> changes.</summary>
    public event EventHandler? CanUserChangeDensityChanged;

    internal event EventHandler? UserPermissionsChanged;
    internal bool CanUserEditQuickAccessPreferences =>
        CanUserCustomizeQuickAccess || CanUserRepositionQuickAccess || CanUserToggleQuickAccessVisibility;

    internal void BindCustomizationAction(Control button, Func<bool> canEdit)
    {
        void Refresh(object? sender, EventArgs e) => button.Enabled = canEdit();
        UserPermissionsChanged += Refresh;
        LayoutModeChanged += Refresh;
        button.Disposed += (_, _) =>
        {
            UserPermissionsChanged -= Refresh;
            LayoutModeChanged -= Refresh;
        };
        Refresh(null, EventArgs.Empty);
    }

    private void SetUserPermission(ref bool field, bool value, EventHandler? changed, bool refreshHeader = false)
    {
        VerifyAccess();
        if (field == value) return;
        field = value;
        CloseCustomizationMenu(restoreFocus: true);
        if (refreshHeader) ModelChanged(preservePopups: true);
        UserPermissionsChanged?.Invoke(this, EventArgs.Empty);
        changed?.Invoke(this, EventArgs.Empty);
    }
}
