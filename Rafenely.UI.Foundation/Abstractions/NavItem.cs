namespace Rafenely.UI.Foundation.Abstractions;

/// <summary>
/// Represents a navigation entry rendered by the Rafenely application shell.
/// </summary>
/// <param name="Title">The human-readable label displayed for the navigation link.</param>
/// <param name="Href">The target route path (for example, <c>"/"</c> or <c>"/settings"</c>).</param>
/// <param name="Icon">An optional icon glyph, symbol, or CSS icon identifier rendered beside the label.</param>
/// <param name="Order">The display sort order. Lower values appear first.</param>
/// <param name="ExactMatch">
/// When <see langword="true"/>, the link is highlighted as active only on an exact route match.
/// Root routes (<c>"/"</c>) automatically use exact matching.
/// </param>
public sealed record NavItem(
    string Title,
    string Href,
    string Icon = "",
    int Order = 0,
    bool ExactMatch = false);
