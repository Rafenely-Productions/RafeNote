namespace Rafenely.UI.Foundation.Abstractions;

/// <summary>
/// Defines the visual severity level of a user-facing toast notification.
/// </summary>
public enum ToastLevel
{
    /// <summary>
    /// Neutral informational feedback.
    /// </summary>
    Info = 0,

    /// <summary>
    /// Confirmation that an operation succeeded.
    /// </summary>
    Success = 1,

    /// <summary>
    /// Non-blocking cautionary feedback.
    /// </summary>
    Warning = 2,

    /// <summary>
    /// Failure or error notification requiring user attention.
    /// </summary>
    Error = 3
}

/// <summary>
/// Represents an active toast notification managed by <see cref="IAppFeedbackService"/>.
/// </summary>
/// <param name="Id">The unique identifier of the toast instance.</param>
/// <param name="Message">The text message displayed to the user.</param>
/// <param name="Level">The severity level determining styling and ARIA semantics.</param>
/// <param name="CreatedAt">The UTC timestamp when the toast was created.</param>
/// <param name="Duration">The auto-dismiss duration, or <see cref="TimeSpan.Zero"/> when manual dismissal is required.</param>
public sealed record ToastMessage(
    Guid Id,
    string Message,
    ToastLevel Level,
    DateTimeOffset CreatedAt,
    TimeSpan Duration);

/// <summary>
/// Contract for publishing and dismissing transient toast feedback notifications across the UI shell.
/// </summary>
public interface IAppFeedbackService
{
    /// <summary>
    /// Gets the snapshot of currently active toast notifications.
    /// </summary>
    IReadOnlyList<ToastMessage> ActiveToasts { get; }

    /// <summary>
    /// Occurs whenever the set of active toast notifications changes.
    /// </summary>
    event Action? OnChange;

    /// <summary>
    /// Publishes a toast notification with the specified message, severity level, and optional duration.
    /// </summary>
    /// <param name="message">The text message to display.</param>
    /// <param name="level">The severity level of the toast. Defaults to <see cref="ToastLevel.Info"/>.</param>
    /// <param name="duration">
    /// Optional auto-dismiss duration. Pass <see langword="null"/> to use the service default,
    /// or <see cref="TimeSpan.Zero"/> to keep the toast visible until dismissed manually.
    /// </param>
    void ShowToast(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null);

    /// <summary>
    /// Dismisses a single active toast notification by its identifier.
    /// </summary>
    /// <param name="toastId">The unique identifier of the toast to remove.</param>
    void Dismiss(Guid toastId);

    /// <summary>
    /// Dismisses all currently active toast notifications.
    /// </summary>
    void Clear();
}

/// <summary>
/// Convenience extension methods for publishing typed toast notifications via <see cref="IAppFeedbackService"/>.
/// </summary>
public static class AppFeedbackServiceExtensions
{
    /// <summary>
    /// Publishes an informational toast notification.
    /// </summary>
    /// <param name="service">The feedback service instance.</param>
    /// <param name="message">The informational message to display.</param>
    /// <param name="duration">Optional auto-dismiss duration.</param>
    public static void ShowInfo(this IAppFeedbackService service, string message, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        service.ShowToast(message, ToastLevel.Info, duration);
    }

    /// <summary>
    /// Publishes a success toast notification.
    /// </summary>
    /// <param name="service">The feedback service instance.</param>
    /// <param name="message">The success message to display.</param>
    /// <param name="duration">Optional auto-dismiss duration.</param>
    public static void ShowSuccess(this IAppFeedbackService service, string message, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        service.ShowToast(message, ToastLevel.Success, duration);
    }

    /// <summary>
    /// Publishes a warning toast notification.
    /// </summary>
    /// <param name="service">The feedback service instance.</param>
    /// <param name="message">The warning message to display.</param>
    /// <param name="duration">Optional auto-dismiss duration.</param>
    public static void ShowWarning(this IAppFeedbackService service, string message, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        service.ShowToast(message, ToastLevel.Warning, duration);
    }

    /// <summary>
    /// Publishes an error toast notification.
    /// </summary>
    /// <param name="service">The feedback service instance.</param>
    /// <param name="message">The error message to display.</param>
    /// <param name="duration">Optional auto-dismiss duration.</param>
    public static void ShowError(this IAppFeedbackService service, string message, TimeSpan? duration = null)
    {
        ArgumentNullException.ThrowIfNull(service);
        service.ShowToast(message, ToastLevel.Error, duration);
    }
}
