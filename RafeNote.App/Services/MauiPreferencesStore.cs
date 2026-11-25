using Microsoft.Maui.Storage;
using Rafenely.UI.Foundation.Abstractions;

namespace RafeNote.App.Services;

/// <summary>
/// MAUI host adapter for <see cref="IPreferencesStore"/> backed by <see cref="Preferences.Default"/>.
/// </summary>
public sealed class MauiPreferencesStore : IPreferencesStore
{
    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of <see cref="MauiPreferencesStore"/> using <see cref="Preferences.Default"/>.
    /// </summary>
    public MauiPreferencesStore()
        : this(Preferences.Default)
    {
    }

    /// <summary>
    /// Initializes a new instance of <see cref="MauiPreferencesStore"/> with the provided <see cref="IPreferences"/> instance.
    /// </summary>
    /// <param name="preferences">The MAUI preferences implementation to delegate to.</param>
    public MauiPreferencesStore(IPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        _preferences = preferences;
    }

    /// <inheritdoc />
    public T Get<T>(string key, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _preferences.Get(key, defaultValue);
    }

    /// <inheritdoc />
    public void Set<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _preferences.Set(key, value);
    }

    /// <inheritdoc />
    public bool ContainsKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _preferences.ContainsKey(key);
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _preferences.Remove(key);
    }
}
