namespace Rafenely.UI.Foundation.Abstractions;

/// <summary>
/// Contract for modular settings sections dynamically rendered on the Foundation settings page.
/// </summary>
public interface ISettingSection
{
    /// <summary>
    /// Gets the display title of the settings section.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Gets an optional short description displayed beneath the section title.
    /// </summary>
    string? Description { get; }

    /// <summary>
    /// Gets the display sort order of the section. Lower values appear first.
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Gets the Blazor component type rendered inside this settings section.
    /// </summary>
    Type ComponentType { get; }
}
