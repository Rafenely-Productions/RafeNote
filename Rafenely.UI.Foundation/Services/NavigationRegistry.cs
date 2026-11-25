using Rafenely.UI.Foundation.Abstractions;

namespace Rafenely.UI.Foundation.Services;

/// <summary>
/// Immutable registry that exposes configured <see cref="NavItem"/> entries ordered by <see cref="NavItem.Order"/>.
/// </summary>
public sealed class NavigationRegistry
{
    private readonly IReadOnlyList<NavItem> _items;

    /// <summary>
    /// Initializes a new instance of <see cref="NavigationRegistry"/> with the specified navigation items.
    /// </summary>
    /// <param name="items">The navigation items to sort and expose.</param>
    public NavigationRegistry(IEnumerable<NavItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _items = items
            .OrderBy(item => item.Order)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Gets the registered navigation items sorted in ascending <see cref="NavItem.Order"/>.
    /// Items sharing the same order preserve their registration sequence.
    /// </summary>
    public IReadOnlyList<NavItem> Items => _items;
}
