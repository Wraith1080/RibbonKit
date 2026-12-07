using System.Globalization;
using System.Resources;

namespace RibbonKit.WinForms;

/// <summary>Supplies overrides for library-owned ribbon text.</summary>
public interface IRibbonLocalizationProvider
{
    /// <summary>Returns a localized value, or null to use the embedded resources.</summary>
    string? GetString(string key, CultureInfo culture);
}

/// <summary>Resolves built-in ribbon text using the current UI culture, with English fallback.</summary>
public static class RibbonLocalization
{
    private static readonly ResourceManager Resources =
        new("RibbonKit.WinForms.Localization.Strings", typeof(RibbonLocalization).Assembly);
    private static IRibbonLocalizationProvider? _provider;

    [ThreadStatic]
    private static EventHandler? _changed;

    [ThreadStatic]
    private static int _revision;

    internal static int Revision => _revision;

    internal static event EventHandler Changed
    {
        add => _changed += value;
        remove => _changed -= value;
    }

    /// <summary>Gets or sets the optional application override for built-in strings.</summary>
    /// <remarks>Setting this property refreshes live surfaces on the calling UI thread.</remarks>
    public static IRibbonLocalizationProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set
        {
            if (!ReferenceEquals(Interlocked.Exchange(ref _provider, value), value))
                Refresh();
        }
    }

    /// <summary>Refreshes live ribbon surfaces on this UI thread after its UI culture changes.</summary>
    public static void Refresh()
    {
        _revision++;
        _changed?.Invoke(null, EventArgs.Empty);
    }

    internal static T Bind<T>(T control, string? text = null, string? accessibleName = null, string? placeholder = null) where T : Control
    {
        string? currentText = null;
        void Update(object? sender, EventArgs e)
        {
            if (text is not null && (currentText is null || control.Text == currentText))
                control.Text = currentText = GetString(text);
            if (accessibleName is not null) control.AccessibleName = GetString(accessibleName);
            if (placeholder is not null && control is TextBox editor) editor.PlaceholderText = GetString(placeholder);
        }
        Update(null, EventArgs.Empty);
        Changed += Update;
        control.Disposed += (_, _) => Changed -= Update;
        return control;
    }

    /// <summary>Returns the translation for a resource key in the calling thread's UI culture.</summary>
    public static string GetString(string key)
    {
        var culture = CultureInfo.CurrentUICulture;
        return Provider?.GetString(key, culture) ?? Resources.GetString(key, culture) ?? key;
    }
}
