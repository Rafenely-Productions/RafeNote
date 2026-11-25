using System.Collections.Concurrent;
using Rafenely.UI.Foundation.Abstractions;

namespace Rafenely.UI.Foundation.Services;

/// <summary>
/// Thread-safe in-memory fallback implementation of <see cref="IPreferencesStore"/> used when
/// a host application does not register a platform-specific preferences store.
/// </summary>
public sealed class InMemoryPreferencesStore : IPreferencesStore
{
    private readonly ConcurrentDictionary<string, object?> _values = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public T Get<T>(string key, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (_values.TryGetValue(key, out var rawValue) && rawValue is T typedValue)
        {
            return typedValue;
        }

        return defaultValue;
    }

    /// <inheritdoc />
    public void Set<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _values[key] = value;
    }

    /// <inheritdoc />
    public bool ContainsKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _values.ContainsKey(key);
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _values.TryRemove(key, out _);
    }
}
