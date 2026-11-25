using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RafeNote.Core.Common;
using RafeNote.Core.Entities;
using RafeNote.Core.Enums;
using RafeNote.Core.Interfaces;
using RafeNote.Core.Services;

namespace RafeNote.Tests.Core;

public sealed class SparkServiceTests
{
    private readonly ISparkRepository _repository = Substitute.For<ISparkRepository>();
    private readonly ISparkEnricher _enricher = Substitute.For<ISparkEnricher>();
    private readonly SparkService _sut;

    public SparkServiceTests()
    {
        _sut = new SparkService(_repository, _enricher);
    }

    [Fact]
    public void Constructor_WithNullDependencies_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SparkService(null!, _enricher));
        Assert.Throws<ArgumentNullException>(() => new SparkService(_repository, null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CaptureSparkAsync_WithInvalidText_ShouldReturnFailureWithoutCallingDependencies(string rawText)
    {
        var result = await _sut.CaptureSparkAsync(rawText);

        Assert.True(result.IsFailure);
        Assert.Null(result.Value);
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _enricher.DidNotReceiveWithAnyArgs().EnrichAsync(default!, default);
    }

    [Fact]
    public async Task CaptureSparkAsync_WhenEnrichmentSucceeds_ShouldPersistEnrichAndUpdateSpark()
    {
        var enrichment = new SparkEnrichment(
            "Smart Capture",
            "Consider keyboard shortcuts for sub-3s capture.",
            ["ux", "productivity"]);

        _enricher
            .EnrichAsync("Fast capture idea", Arg.Any<CancellationToken>())
            .Returns(Result<SparkEnrichment>.Success(enrichment));

        var result = await _sut.CaptureSparkAsync("  Fast capture idea  ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Fast capture idea", result.Value.RawText);
        Assert.Equal("Smart Capture", result.Value.GeneratedTitle);
        Assert.Equal("Consider keyboard shortcuts for sub-3s capture.", result.Value.AiExpansion);
        Assert.Equal(["ux", "productivity"], result.Value.Tags);

        await _repository.Received(1).AddAsync(result.Value, Arg.Any<CancellationToken>());
        await _enricher.Received(1).EnrichAsync("Fast capture idea", Arg.Any<CancellationToken>());
        await _repository.Received(1).UpdateAsync(result.Value, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CaptureSparkAsync_WhenEnricherReturnsFailure_ShouldStillSucceedWithoutUpdating()
    {
        _enricher
            .EnrichAsync("Offline idea", Arg.Any<CancellationToken>())
            .Returns(Result<SparkEnrichment>.Failure("Enricher unavailable."));

        var result = await _sut.CaptureSparkAsync("Offline idea");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Offline idea", result.Value.RawText);
        Assert.Null(result.Value.GeneratedTitle);
        Assert.Empty(result.Value.Tags);

        await _repository.Received(1).AddAsync(result.Value, Arg.Any<CancellationToken>());
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task CaptureSparkAsync_WhenEnricherThrowsException_ShouldStillSucceedWithoutBreakingFlow()
    {
        _enricher
            .EnrichAsync("Resilient idea", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Unexpected provider failure"));

        var result = await _sut.CaptureSparkAsync("Resilient idea");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Resilient idea", result.Value.RawText);
        Assert.Null(result.Value.GeneratedTitle);

        await _repository.Received(1).AddAsync(result.Value, Arg.Any<CancellationToken>());
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task CaptureSparkAsync_WhenCancelledDuringEnrichment_ShouldPropagateOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _enricher
            .EnrichAsync("Cancelled idea", cts.Token)
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.CaptureSparkAsync("Cancelled idea", cts.Token));
    }

    [Fact]
    public async Task GetNextForReviewAsync_WhenSparkExists_ShouldReturnSuccessWithSpark()
    {
        var pending = SparkIdea.Create("Pending spark").Value!;
        _repository.GetNextForReviewAsync(Arg.Any<CancellationToken>()).Returns(pending);

        var result = await _sut.GetNextForReviewAsync();

        Assert.True(result.IsSuccess);
        Assert.Same(pending, result.Value);
    }

    [Fact]
    public async Task GetNextForReviewAsync_WhenQueueIsEmpty_ShouldReturnSuccessWithNull()
    {
        _repository.GetNextForReviewAsync(Arg.Any<CancellationToken>()).Returns((SparkIdea?)null);

        var result = await _sut.GetNextForReviewAsync();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetPendingReviewCountAsync_ShouldReturnCountOfSparkStatusItems()
    {
        _repository.CountByStatusAsync(SparkStatus.Spark, Arg.Any<CancellationToken>()).Returns(7);

        var result = await _sut.GetPendingReviewCountAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value);
        await _repository.Received(1).CountByStatusAsync(SparkStatus.Spark, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TransitionStatusAsync_WithEmptyId_ShouldReturnFailure()
    {
        var result = await _sut.TransitionStatusAsync(Guid.Empty, SparkStatus.Incubating);

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Theory]
    [InlineData(SparkStatus.Spark)]
    [InlineData((SparkStatus)99)]
    public async Task TransitionStatusAsync_WithInvalidTargetStatus_ShouldReturnFailure(SparkStatus invalidStatus)
    {
        var result = await _sut.TransitionStatusAsync(Guid.NewGuid(), invalidStatus);

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Fact]
    public async Task TransitionStatusAsync_WhenSparkNotFound_ShouldReturnFailure()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((SparkIdea?)null);

        var result = await _sut.TransitionStatusAsync(id, SparkStatus.Incubating);

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task TransitionStatusAsync_ToIncubating_ShouldUpdateEntityAndPersist()
    {
        var spark = SparkIdea.Create("Incubate me").Value!;
        _repository.GetByIdAsync(spark.Id, Arg.Any<CancellationToken>()).Returns(spark);

        var result = await _sut.TransitionStatusAsync(spark.Id, SparkStatus.Incubating);

        Assert.True(result.IsSuccess);
        Assert.Same(spark, result.Value);
        Assert.Equal(SparkStatus.Incubating, spark.Status);
        Assert.NotNull(spark.LastReviewedAt);
        await _repository.Received(1).UpdateAsync(spark, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TransitionStatusAsync_ToArchived_ShouldUpdateEntityAndPersist()
    {
        var spark = SparkIdea.Create("Archive me").Value!;
        _repository.GetByIdAsync(spark.Id, Arg.Any<CancellationToken>()).Returns(spark);

        var result = await _sut.TransitionStatusAsync(spark.Id, SparkStatus.Archived);

        Assert.True(result.IsSuccess);
        Assert.Same(spark, result.Value);
        Assert.Equal(SparkStatus.Archived, spark.Status);
        Assert.NotNull(spark.LastReviewedAt);
        await _repository.Received(1).UpdateAsync(spark, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AppendNoteAsync_WithEmptyId_ShouldReturnFailure()
    {
        var result = await _sut.AppendNoteAsync(Guid.Empty, "Valid note");

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AppendNoteAsync_WithInvalidNote_ShouldReturnFailure(string invalidNote)
    {
        var result = await _sut.AppendNoteAsync(Guid.NewGuid(), invalidNote);

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    [Fact]
    public async Task AppendNoteAsync_WhenSparkNotFound_ShouldReturnFailure()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((SparkIdea?)null);

        var result = await _sut.AppendNoteAsync(id, "Additional thought");

        Assert.True(result.IsFailure);
        await _repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task AppendNoteAsync_WithValidNote_ShouldAppendAndPersist()
    {
        var spark = SparkIdea.Create("Base idea").Value!;
        _repository.GetByIdAsync(spark.Id, Arg.Any<CancellationToken>()).Returns(spark);

        var result = await _sut.AppendNoteAsync(spark.Id, "Extra context");

        Assert.True(result.IsSuccess);
        Assert.Same(spark, result.Value);
        Assert.Equal("Base idea\n\nExtra context", spark.RawText);
        await _repository.Received(1).UpdateAsync(spark, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchVaultAsync_ShouldTrimQueryAndDelegateToRepository()
    {
        var expected = new List<SparkIdea>
        {
            SparkIdea.Create("Architecture note").Value!
        };

        _repository
            .SearchAsync("architecture", SparkStatus.Incubating, Arg.Any<CancellationToken>())
            .Returns(expected);

        var result = await _sut.SearchVaultAsync("  architecture  ", SparkStatus.Incubating);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value);
        await _repository.Received(1).SearchAsync("architecture", SparkStatus.Incubating, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchVaultAsync_WithWhitespaceQuery_ShouldPassNullQueryToRepository()
    {
        _repository
            .SearchAsync(null, null, Arg.Any<CancellationToken>())
            .Returns(Array.Empty<SparkIdea>());

        var result = await _sut.SearchVaultAsync("   ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);
        await _repository.Received(1).SearchAsync(null, null, Arg.Any<CancellationToken>());
    }
}
