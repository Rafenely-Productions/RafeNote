using RafeNote.Core.Common;
using RafeNote.Core.Entities;
using RafeNote.Core.Enums;

namespace RafeNote.Core.Services;

/// <summary>
/// Application service orchestrating all core use cases for <see cref="SparkIdea"/>.
/// </summary>
public interface ISparkService
{
    /// <summary>
    /// Captures a new spark, persists it, and triggers enrichment without failing capture if enrichment fails.
    /// </summary>
    /// <param name="rawText">The raw text captured by the user.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<SparkIdea>> CaptureSparkAsync(string rawText, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the next spark awaiting review, or <see langword="null"/> when the review queue is empty.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<SparkIdea?>> GetNextForReviewAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the total count of sparks pending review.
    /// </summary>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<int>> GetPendingReviewCountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Transitions a spark to the specified target status (<see cref="SparkStatus.Incubating"/> or <see cref="SparkStatus.Archived"/>).
    /// </summary>
    /// <param name="id">The unique identifier of the spark.</param>
    /// <param name="targetStatus">The target lifecycle status.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<SparkIdea>> TransitionStatusAsync(
        Guid id,
        SparkStatus targetStatus,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Appends a note to an existing spark and persists the updated entity.
    /// </summary>
    /// <param name="id">The unique identifier of the spark.</param>
    /// <param name="note">The note text to append.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<SparkIdea>> AppendNoteAsync(
        Guid id,
        string note,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches sparks in the vault using an optional text query and optional status filter.
    /// </summary>
    /// <param name="query">Optional text query.</param>
    /// <param name="status">Optional status filter.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    Task<Result<IReadOnlyList<SparkIdea>>> SearchVaultAsync(
        string? query = null,
        SparkStatus? status = null,
        CancellationToken cancellationToken = default);
}
