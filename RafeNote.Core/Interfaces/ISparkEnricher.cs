using RafeNote.Core.Common;

namespace RafeNote.Core.Interfaces;

/// <summary>
/// Represents metadata generated to enrich a captured spark.
/// </summary>
/// <param name="Title">Optional generated title.</param>
/// <param name="Expansion">Optional expanded summary or prompt.</param>
/// <param name="Tags">Optional collection of extracted tags.</param>
public sealed record SparkEnrichment(
    string? Title,
    string? Expansion,
    IReadOnlyList<string>? Tags = null);

/// <summary>
/// Contract for enriching raw spark text with a generated title, expansion, and tags.
/// </summary>
public interface ISparkEnricher
{
    /// <summary>
    /// Generates enrichment metadata from raw spark text.
    /// </summary>
    /// <param name="rawText">The raw text captured by the user.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    /// <returns>A <see cref="Result{T}"/> containing the generated <see cref="SparkEnrichment"/> on success.</returns>
    Task<Result<SparkEnrichment>> EnrichAsync(string rawText, CancellationToken cancellationToken = default);
}
