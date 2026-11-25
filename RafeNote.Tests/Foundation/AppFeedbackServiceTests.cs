using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Services;

namespace RafeNote.Tests.Foundation;

public sealed class AppFeedbackServiceTests
{
    [Fact]
    public void ShowToast_ShouldAddToastAndRaiseOnChange()
    {
        using var service = new AppFeedbackService();
        var changeCount = 0;
        service.OnChange += () => changeCount++;

        service.ShowToast("Spark captured", ToastLevel.Success, TimeSpan.Zero);

        Assert.Equal(1, changeCount);
        var toast = Assert.Single(service.ActiveToasts);
        Assert.Equal("Spark captured", toast.Message);
        Assert.Equal(ToastLevel.Success, toast.Level);
        Assert.Equal(TimeSpan.Zero, toast.Duration);
    }

    [Fact]
    public void ExtensionMethods_ShouldPublishToastsWithMatchingLevels()
    {
        using var service = new AppFeedbackService();

        service.ShowInfo("Info message", TimeSpan.Zero);
        service.ShowSuccess("Success message", TimeSpan.Zero);
        service.ShowWarning("Warning message", TimeSpan.Zero);
        service.ShowError("Error message", TimeSpan.Zero);

        Assert.Equal(4, service.ActiveToasts.Count);
        Assert.Equal(
            [ToastLevel.Info, ToastLevel.Success, ToastLevel.Warning, ToastLevel.Error],
            service.ActiveToasts.Select(t => t.Level).ToArray());
    }

    [Fact]
    public void Dismiss_ShouldRemoveTargetToastAndNotify()
    {
        using var service = new AppFeedbackService();
        service.ShowInfo("First", TimeSpan.Zero);
        service.ShowWarning("Second", TimeSpan.Zero);

        var firstId = service.ActiveToasts[0].Id;
        var changeCount = 0;
        service.OnChange += () => changeCount++;

        service.Dismiss(firstId);

        Assert.Equal(1, changeCount);
        var remaining = Assert.Single(service.ActiveToasts);
        Assert.Equal("Second", remaining.Message);
    }

    [Fact]
    public void Clear_ShouldRemoveAllToastsAndNotifyOnce()
    {
        using var service = new AppFeedbackService();
        service.ShowInfo("One", TimeSpan.Zero);
        service.ShowError("Two", TimeSpan.Zero);

        var changeCount = 0;
        service.OnChange += () => changeCount++;

        service.Clear();

        Assert.Equal(1, changeCount);
        Assert.Empty(service.ActiveToasts);
    }

    [Fact]
    public async Task ShowToast_WithFiniteDuration_ShouldAutoDismissAndNotify()
    {
        using var service = new AppFeedbackService();
        var dismissed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        service.OnChange += () =>
        {
            if (service.ActiveToasts.Count == 0)
            {
                dismissed.TrySetResult();
            }
        };

        service.ShowToast("Temporary toast", ToastLevel.Info, TimeSpan.FromMilliseconds(60));
        Assert.Single(service.ActiveToasts);

        await dismissed.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Empty(service.ActiveToasts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ShowToast_ShouldThrow_WhenMessageIsEmpty(string invalidMessage)
    {
        using var service = new AppFeedbackService();

        Assert.ThrowsAny<ArgumentException>(() => service.ShowToast(invalidMessage));
    }
}
