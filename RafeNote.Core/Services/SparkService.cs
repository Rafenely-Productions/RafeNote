using RafeNote.Core.Common;
using RafeNote.Core.Entities;
using RafeNote.Core.Enums;
using RafeNote.Core.Interfaces;

namespace RafeNote.Core.Services;

/// <summary>
/// Default implementation of <see cref="ISparkService"/> coordinating domain rules, persistence, and enrichment.
/// </summary>
public sealed class SparkService : ISparkService
{
    private readonly ISparkRepository _repository;
    private readonly ISparkEnricher _enricher;

    /// <summary>
    /// Initializes a new instance of <see cref="SparkService"/>.
    /// </summary>
    /// <param name="repository">The persistence repository for sparks.</param>
    /// <param name="enricher">The enricher used to augment captured sparks.</param>
    public SparkService(ISparkRepository repository, ISparkEnricher enricher)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(enricher);

        _repository = repository;
        _enricher = enricher;
    }

    /// <inheritdoc />
    public async Task<Result<SparkIdea>> CaptureSparkAsync(
        string rawText,
        CancellationToken cancellationToken = default)
    {
        var createResult = SparkIdea.Create(rawText);
        if (createResult.IsFailure || createResult.Value is null)
        {
            return Result<SparkIdea>.Failure(createResult.Error ?? "Failed to create spark.");
        }

        var spark = createResult.Value;
        await _repository.AddAsync(spark, cancellationToken);

        await TryEnrichAsync(spark, cancellationToken);

        return Result<SparkIdea>.Success(spark);
    }

    /// <inheritdoc />
    public async Task<Result<SparkIdea?>> GetNextForReviewAsync(CancellationToken cancellationToken = default)
    {
        var next = await _repository.GetNextForReviewAsync(cancellationToken);
        return Result<SparkIdea?>.Success(next);
    }

    /// <inheritdoc />
    public async Task<Result<int>> GetPendingReviewCountAsync(CancellationToken cancellationToken = default)
    {
        var count = await _repository.CountByStatusAsync(SparkStatus.Spark, cancellationToken);
        return Result<int>.Success(count);
    }

    /// <inheritdoc />
    public async Task<Result<SparkIdea>> TransitionStatusAsync(
        Guid id,
        SparkStatus targetStatus,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return Result<SparkIdea>.Failure("Spark id cannot be empty.");
        }

        if (targetStatus is not (SparkStatus.Incubating or SparkStatus.Archived))
        {
            return Result<SparkIdea>.Failure($"Invalid target status '{targetStatus}'.");
        }

        var spark = await _repository.GetByIdAsync(id, cancellationToken);
        if (spark is null)
        {
            return Result<SparkIdea>.Failure($"Spark '{id}' was not found.");
        }

        if (targetStatus == SparkStatus.Incubating)
        {
            spark.MarkAsIncubating();
        }
        else
        {
            spark.Archive();
        }

        await _repository.UpdateAsync(spark, cancellationToken);
        return Result<SparkIdea>.Success(spark);
    }

    /// <inheritdoc />
    public async Task<Result<SparkIdea>> AppendNoteAsync(
        Guid id,
        string note,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return Result<SparkIdea>.Failure("Spark id cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return Result<SparkIdea>.Failure("Note text cannot be empty.");
        }

        var spark = await _repository.GetByIdAsync(id, cancellationToken);
        if (spark is null)
        {
            return Result<SparkIdea>.Failure($"Spark '{id}' was not found.");
        }

        var appendResult = spark.AppendNote(note);
        if (appendResult.IsFailure)
        {
            return Result<SparkIdea>.Failure(appendResult.Error ?? "Failed to append note.");
        }

        await _repository.UpdateAsync(spark, cancellationToken);
        return Result<SparkIdea>.Success(spark);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SparkIdea>>> SearchVaultAsync(
        string? query = null,
        SparkStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        var results = await _repository.SearchAsync(normalizedQuery, status, cancellationToken);
        return Result<IReadOnlyList<SparkIdea>>.Success(results);
    }

    private async Task TryEnrichAsync(SparkIdea spark, CancellationToken cancellationToken)
    {
        try
        {
            var enrichmentResult = await _enricher.EnrichAsync(spark.RawText, cancellationToken);
            if (enrichmentResult is { IsSuccess: true, Value: { } enrichment })
            {
                spark.UpdateEnrichment(enrichment.Title, enrichment.Expansion, enrichment.Tags);
                await _repository.UpdateAsync(spark, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Enrichment is best-effort and must never break the capture flow.
        }
    }
}
