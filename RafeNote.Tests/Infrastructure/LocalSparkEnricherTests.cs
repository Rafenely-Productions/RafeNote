using RafeNote.Infrastructure.Services;

namespace RafeNote.Tests.Infrastructure;

public sealed class LocalSparkEnricherTests
{
    private readonly LocalSparkEnricher _enricher = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EnrichAsync_ShouldReturnFailure_WhenRawTextIsEmpty(string rawText)
    {
        var result = await _enricher.EnrichAsync(rawText);

        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task EnrichAsync_ShouldExtractCleanProvisionalTitleOfThreeToFiveWords()
    {
        var result = await _enricher.EnrichAsync("Build a fast, offline-first note app with #sqlite!");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Null(result.Value.Expansion);

        var titleWords = result.Value.Title!.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.InRange(titleWords.Length, 3, 5);
        Assert.Equal("Build a fast offline-first note", result.Value.Title);
    }

    [Fact]
    public async Task EnrichAsync_ShouldExtractHashtagsAndLocalKeywords()
    {
        var result = await _enricher.EnrichAsync("Explore #maui hybrid architecture for offline capture #dotnet");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotNull(result.Value.Tags);
        Assert.Contains("maui", result.Value.Tags);
        Assert.Contains("dotnet", result.Value.Tags);
        Assert.Equal(result.Value.Tags.Count, result.Value.Tags.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public async Task EnrichAsync_ShouldHandleShortTextWithFewerThanThreeWords()
    {
        var result = await _enricher.EnrichAsync("Quick idea.");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Quick idea", result.Value.Title);
    }

    [Fact]
    public async Task EnrichAsync_ShouldReturnCanceledTask_WhenTokenIsCanceled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _enricher.EnrichAsync("Some spark text", cts.Token));
    }
}
