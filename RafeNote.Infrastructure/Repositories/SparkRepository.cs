using Microsoft.EntityFrameworkCore;
using RafeNote.Core.Entities;
using RafeNote.Core.Enums;
using RafeNote.Core.Interfaces;
using RafeNote.Infrastructure.Data;

namespace RafeNote.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="ISparkRepository"/> backed by SQLite.
/// </summary>
public sealed class SparkRepository : ISparkRepository
{
    private readonly RafeNoteDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of <see cref="SparkRepository"/>.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public SparkRepository(RafeNoteDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(SparkIdea spark, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spark);

        await _dbContext.Sparks.AddAsync(spark, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(SparkIdea spark, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spark);

        if (_dbContext.Entry(spark).State == EntityState.Detached)
        {
            _dbContext.Sparks.Update(spark);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SparkIdea?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sparks
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SparkIdea?> GetNextForReviewAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sparks
            .AsNoTracking()
            .Where(s => s.Status == SparkStatus.Spark)
            .OrderBy(s => s.CreatedAt)
            .ThenBy(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> CountByStatusAsync(SparkStatus status, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sparks
            .AsNoTracking()
            .CountAsync(s => s.Status == status, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SparkIdea>> SearchAsync(
        string? query = null,
        SparkStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var dbQuery = _dbContext.Sparks.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.Status == status.Value);
        }

        var items = await dbQuery
            .OrderByDescending(s => s.CreatedAt)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(query))
        {
            return items;
        }

        var term = query.Trim();

        return items
            .Where(s => MatchesQuery(s, term))
            .ToList();
    }

    private static bool MatchesQuery(SparkIdea spark, string term)
    {
        if (spark.RawText.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(spark.GeneratedTitle) &&
            spark.GeneratedTitle.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(spark.AiExpansion) &&
            spark.AiExpansion.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return spark.Tags.Any(tag => tag.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
