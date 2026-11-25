using Rafenely.UI.Foundation.Abstractions;

namespace Rafenely.UI.Foundation.Services;

/// <summary>
/// Default thread-safe implementation of <see cref="IAppFeedbackService"/> managing transient
/// toast notifications with optional automatic dismissal.
/// </summary>
public sealed class AppFeedbackService : IAppFeedbackService, IDisposable
{
    /// <summary>
    /// Default auto-dismiss duration applied when no explicit duration is supplied.
    /// </summary>
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(4);

    private readonly Lock _sync = new();
    private readonly List<ToastMessage> _toasts = [];
    private readonly Dictionary<Guid, Timer> _timers = [];
    private bool _disposed;

    /// <inheritdoc />
    public IReadOnlyList<ToastMessage> ActiveToasts
    {
        get
        {
            lock (_sync)
            {
                return [.. _toasts];
            }
        }
    }

    /// <inheritdoc />
    public event Action? OnChange;

    /// <inheritdoc />
    public void ShowToast(string message, ToastLevel level = ToastLevel.Info, TimeSpan? duration = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var effectiveDuration = duration switch
        {
            null => DefaultDuration,
            { } d when d <= TimeSpan.Zero => TimeSpan.Zero,
            { } d => d
        };

        var toast = new ToastMessage(
            Id: Guid.NewGuid(),
            Message: message.Trim(),
            Level: level,
            CreatedAt: DateTimeOffset.UtcNow,
            Duration: effectiveDuration);

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _toasts.Add(toast);

            if (effectiveDuration > TimeSpan.Zero)
            {
                var timer = new Timer(
                    static state =>
                    {
                        var (service, id) = ((AppFeedbackService, Guid))state!;
                        service.Dismiss(id);
                    },
                    (this, toast.Id),
                    effectiveDuration,
                    Timeout.InfiniteTimeSpan);

                _timers[toast.Id] = timer;
            }
        }

        NotifyChanged();
    }

    /// <inheritdoc />
    public void Dismiss(Guid toastId)
    {
        Timer? timerToDispose = null;
        var removed = false;

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            var index = _toasts.FindIndex(t => t.Id == toastId);
            if (index >= 0)
            {
                _toasts.RemoveAt(index);
                removed = true;
            }

            if (_timers.Remove(toastId, out var timer))
            {
                timerToDispose = timer;
            }
        }

        timerToDispose?.Dispose();

        if (removed)
        {
            NotifyChanged();
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        List<Timer> timersToDispose;
        var hadToasts = false;

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            hadToasts = _toasts.Count > 0;
            _toasts.Clear();

            timersToDispose = [.. _timers.Values];
            _timers.Clear();
        }

        foreach (var timer in timersToDispose)
        {
            timer.Dispose();
        }

        if (hadToasts)
        {
            NotifyChanged();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        List<Timer> timersToDispose;

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _toasts.Clear();
            timersToDispose = [.. _timers.Values];
            _timers.Clear();
        }

        foreach (var timer in timersToDispose)
        {
            timer.Dispose();
        }
    }

    private void NotifyChanged()
    {
        OnChange?.Invoke();
    }
}
