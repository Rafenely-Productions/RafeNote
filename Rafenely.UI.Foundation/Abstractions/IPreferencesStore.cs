namespace Rafenely.UI.Foundation.Abstractions;

/// <summary>
/// Platform-agnostic key-value preferences store used by Foundation components to persist user settings.
/// </summary>
public interface IPreferencesStore
{
    /// <summary>
    /// Retrieves the stored value for <paramref name="key"/>, or returns <paramref name="defaultValue"/> if not found.
    /// </summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="key">The preference key.</param>
    /// <param name="defaultValue">The fallback value returned when the key does not exist.</param>
    /// <returns>The stored value if present and compatible with <typeparamref name="T"/>; otherwise, <paramref name="defaultValue"/>.</returns>
    T Get<T>(string key, T defaultValue);

    /// <summary>
    /// Stores or updates a preference value associated with <paramref name="key"/>.
    /// </summary>
    /// <typeparam name="T">The value type to store.</typeparam>
    /// <param name="key">The preference key.</param>
    /// <param name="value">The value to persist.</param>
    void Set<T>(string key, T value);

    /// <summary>
    /// Determines whether a preference entry exists for the given <paramref name="key"/>.
    /// </summary>
    /// <param name="key">The preference key to check.</param>
    /// <returns><see langword="true"/> if the key exists; otherwise, <see langword="false"/>.</returns>
    bool ContainsKey(string key);

    /// <summary>
    /// Removes the preference entry associated with <paramref name="key"/>, if present.
    /// </summary>
    /// <param name="key">The preference key to remove.</param>
    void Remove(string key);
}
