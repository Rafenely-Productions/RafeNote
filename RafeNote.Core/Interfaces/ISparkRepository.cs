using RafeNote.Core.Entities;
using RafeNote.Core.Enums;

namespace RafeNote.Core.Interfaces;

/// <summary>
/// Persistence contract for storing and querying <see cref="SparkIdea"/> entities.
/// </summary>
public interface ISparkRepository
{
    /// <summary>
    /// Persists a newly created spark idea.
    /// </summary>
    /// <param name="spark">The spark entity to persist.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task AddAsync(SparkIdea spark, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists modifications to an existing spark idea.
    /// </summary>
    /// <param name="spark">The spark entity to update.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task UpdateAsync(SparkIdea spark, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a spark idea by its unique identifier, or <see langword="null"/> if not found.
    /// </summary>
    /// <param name="id">The unique identifier of the spark.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<SparkIdea?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the next spark pending review (status <see cref="SparkStatus.Spark"/>), ordered oldest first.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<SparkIdea?> GetNextForReviewAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the number of sparks matching the specified status.
    /// </summary>
    /// <param name="status">The status to count.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<int> CountByStatusAsync(SparkStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches sparks in the vault by optional free-text query and optional status filter.
    /// </summary>
    /// <param name="query">Optional text query to match against spark content, title, expansion, or tags.</param>
    /// <param name="status">Optional status filter.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<IReadOnlyList<SparkIdea>> SearchAsync(
        string? query = null,
        SparkStatus? status = null,
        CancellationToken cancellationToken = default);
}
