using System.Text.RegularExpressions;
using RafeNote.Core.Common;
using RafeNote.Core.Interfaces;

namespace RafeNote.Infrastructure.Services;

/// <summary>
/// Extensible local, offline-only implementation of <see cref="ISparkEnricher"/> that derives
/// a provisional short title and basic tags from raw spark text without network calls.
/// </summary>
public partial class LocalSparkEnricher : ISparkEnricher
{
    private const int MinTitleWords = 3;
    private const int MaxTitleWords = 5;
    private const int MaxTags = 4;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // English
        "the", "and", "for", "that", "this", "with", "from", "your", "have", "are", "was", "were",
        "will", "would", "could", "should", "about", "into", "over", "after", "before", "when",
        "where", "what", "which", "there", "their", "them", "then", "than", "also", "just", "more",
        // Spanish
        "para", "con", "por", "una", "uno", "unos", "unas", "los", "las", "del", "que", "como",
        "pero", "más", "mas", "sobre", "entre", "desde", "hasta", "esta", "este", "esto", "estos",
        "estas", "ese", "eso", "esos", "esas", "todo", "toda", "todos", "todas", "muy", "sin",
        "cuando", "donde", "porque", "hacer", "tener", "puede", "pueden", "solo"
    };

    private static readonly char[] TrimChars =
    [
        '.', ',', ';', ':', '!', '?', '"', '\'', '(', ')', '[', ']', '{', '}', '-', '_', '*', '`', '#'
    ];

    /// <inheritdoc />
    public virtual Task<Result<SparkEnrichment>> EnrichAsync(
        string rawText,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<Result<SparkEnrichment>>(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(rawText))
        {
            return Task.FromResult(Result<SparkEnrichment>.Failure("Spark text cannot be empty."));
        }

        var title = ExtractTitle(rawText);
        var tags = ExtractTags(rawText);

        var enrichment = new SparkEnrichment(
            Title: title,
            Expansion: null,
            Tags: tags);

        return Task.FromResult(Result<SparkEnrichment>.Success(enrichment));
    }

    /// <summary>
    /// Extracts a provisional 3 to 5 word clean title from the beginning of <paramref name="rawText"/>.
    /// </summary>
    /// <param name="rawText">The raw captured spark text.</param>
    /// <returns>A clean provisional title, or <see langword="null"/> if no usable words are found.</returns>
    protected virtual string? ExtractTitle(string rawText)
    {
        var words = TokenizeCleanWords(rawText)
            .Take(MaxTitleWords)
            .ToList();

        if (words.Count == 0)
        {
            return null;
        }

        // Prefer 3-5 words when available; if fewer than 3 exist, return what is available.
        var titleCount = words.Count >= MinTitleWords ? Math.Min(words.Count, MaxTitleWords) : words.Count;
        return string.Join(' ', words.Take(titleCount));
    }

    /// <summary>
    /// Extracts basic local tags from explicit hashtags and salient keywords in <paramref name="rawText"/>.
    /// </summary>
    /// <param name="rawText">The raw captured spark text.</param>
    /// <returns>A deduplicated list of lowercase tags.</returns>
    protected virtual IReadOnlyList<string> ExtractTags(string rawText)
    {
        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in HashtagRegex().Matches(rawText))
        {
            var tag = match.Groups[1].Value.Trim().ToLowerInvariant();
            if (tag.Length >= 2 && seen.Add(tag))
            {
                tags.Add(tag);
                if (tags.Count >= MaxTags)
                {
                    return tags;
                }
            }
        }

        foreach (var word in TokenizeCleanWords(rawText))
        {
            var normalized = word.ToLowerInvariant();
            if (normalized.Length < 4 || StopWords.Contains(normalized))
            {
                continue;
            }

            if (seen.Add(normalized))
            {
                tags.Add(normalized);
                if (tags.Count >= MaxTags)
                {
                    break;
                }
            }
        }

        return tags;
    }

    private static IEnumerable<string> TokenizeCleanWords(string rawText)
    {
        var rawTokens = rawText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in rawTokens)
        {
            var cleaned = token.Trim(TrimChars);
            if (!string.IsNullOrWhiteSpace(cleaned))
            {
                yield return cleaned;
            }
        }
    }

    [GeneratedRegex(@"#([A-Za-z0-9_\-]{2,32})")]
    private static partial Regex HashtagRegex();
}
