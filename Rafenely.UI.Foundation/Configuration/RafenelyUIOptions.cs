using Rafenely.UI.Foundation.Abstractions;

namespace Rafenely.UI.Foundation.Configuration;

/// <summary>
/// Fluent configuration options for registering Rafenely UI Foundation navigation items,
/// theme defaults, and modular settings sections.
/// </summary>
public sealed class RafenelyUIOptions
{
    /// <summary>
    /// Preference key used to persist the selected UI theme in <see cref="IPreferencesStore"/>.
    /// </summary>
    public const string ThemePreferenceKey = "rafenely.theme";

    /// <summary>
    /// Identifier for the default dark theme.
    /// </summary>
    public const string DarkTheme = "dark";

    /// <summary>
    /// Identifier for the light theme.
    /// </summary>
    public const string LightTheme = "light";

    private readonly List<NavItem> _navItems = [];
    private readonly List<Type> _settingSectionTypes = [];

    /// <summary>
    /// Gets or sets the application title displayed in the navigation shell header.
    /// </summary>
    public string AppTitle { get; set; } = "Rafenely";

    /// <summary>
    /// Gets or sets the fallback theme used when no user preference is persisted. Defaults to <see cref="DarkTheme"/>.
    /// </summary>
    public string DefaultTheme { get; set; } = DarkTheme;

    /// <summary>
    /// Gets the navigation items registered through this options builder.
    /// </summary>
    public IReadOnlyList<NavItem> NavItems => _navItems.AsReadOnly();

    /// <summary>
    /// Gets the <see cref="ISettingSection"/> implementation types registered through this options builder.
    /// </summary>
    public IReadOnlyList<Type> SettingSectionTypes => _settingSectionTypes.AsReadOnly();

    /// <summary>
    /// Configures the application title shown in the shell navigation header.
    /// </summary>
    /// <param name="title">The non-empty application title.</param>
    /// <returns>The current <see cref="RafenelyUIOptions"/> instance for fluent chaining.</returns>
    public RafenelyUIOptions WithAppTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        AppTitle = title.Trim();
        return this;
    }

    /// <summary>
    /// Configures the default theme (<see cref="DarkTheme"/> or <see cref="LightTheme"/>).
    /// </summary>
    /// <param name="theme">The theme identifier.</param>
    /// <returns>The current <see cref="RafenelyUIOptions"/> instance for fluent chaining.</returns>
    public RafenelyUIOptions WithDefaultTheme(string theme)
    {
        DefaultTheme = NormalizeTheme(theme);
        return this;
    }

    /// <summary>
    /// Registers a navigation item to be displayed in the application shell.
    /// </summary>
    /// <param name="title">The display label for the navigation link.</param>
    /// <param name="href">The route path targeted by the navigation link.</param>
    /// <param name="icon">An optional icon glyph or identifier.</param>
    /// <param name="order">The display sort order. Lower values appear first.</param>
    /// <param name="exactMatch">Whether the link requires an exact route match to be marked active.</param>
    /// <returns>The current <see cref="RafenelyUIOptions"/> instance for fluent chaining.</returns>
    public RafenelyUIOptions AddNavItem(
        string title,
        string href,
        string icon = "",
        int order = 0,
        bool exactMatch = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(href);

        _navItems.Add(new NavItem(
            Title: title.Trim(),
            Href: href.Trim(),
            Icon: icon ?? string.Empty,
            Order: order,
            ExactMatch: exactMatch));

        return this;
    }

    /// <summary>
    /// Registers a preconstructed <see cref="NavItem"/> in the application shell.
    /// </summary>
    /// <param name="item">The navigation item to register.</param>
    /// <returns>The current <see cref="RafenelyUIOptions"/> instance for fluent chaining.</returns>
    public RafenelyUIOptions AddNavItem(NavItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentException.ThrowIfNullOrWhiteSpace(item.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(item.Href);

        _navItems.Add(item);
        return this;
    }

    /// <summary>
    /// Registers a modular <see cref="ISettingSection"/> implementation to be rendered on the settings page.
    /// </summary>
    /// <typeparam name="TSection">The concrete type implementing <see cref="ISettingSection"/>.</typeparam>
    /// <returns>The current <see cref="RafenelyUIOptions"/> instance for fluent chaining.</returns>
    public RafenelyUIOptions AddSettingsSection<TSection>()
        where TSection : class, ISettingSection
    {
        var sectionType = typeof(TSection);
        if (!_settingSectionTypes.Contains(sectionType))
        {
            _settingSectionTypes.Add(sectionType);
        }

        return this;
    }

    /// <summary>
    /// Normalizes a theme identifier to either <see cref="DarkTheme"/> or <see cref="LightTheme"/>.
    /// </summary>
    /// <param name="theme">The candidate theme identifier.</param>
    /// <param name="fallback">Fallback theme used when <paramref name="theme"/> is unrecognized.</param>
    /// <returns>A supported theme identifier.</returns>
    public static string NormalizeTheme(string? theme, string fallback = DarkTheme)
    {
        if (string.Equals(theme?.Trim(), LightTheme, StringComparison.OrdinalIgnoreCase))
        {
            return LightTheme;
        }

        if (string.Equals(theme?.Trim(), DarkTheme, StringComparison.OrdinalIgnoreCase))
        {
            return DarkTheme;
        }

        return string.Equals(fallback?.Trim(), LightTheme, StringComparison.OrdinalIgnoreCase)
            ? LightTheme
            : DarkTheme;
    }
}
