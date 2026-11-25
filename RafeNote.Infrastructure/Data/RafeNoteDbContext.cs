using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RafeNote.Core.Entities;

namespace RafeNote.Infrastructure.Data;

/// <summary>
/// Entity Framework Core database context for RafeNote persistence.
/// </summary>
public sealed class RafeNoteDbContext : DbContext
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Initializes a new instance of <see cref="RafeNoteDbContext"/>.
    /// </summary>
    /// <param name="options">The options to be used by this context.</param>
    public RafeNoteDbContext(DbContextOptions<RafeNoteDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the set of captured <see cref="SparkIdea"/> entities.
    /// </summary>
    public DbSet<SparkIdea> Sparks => Set<SparkIdea>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var tagsConverter = new ValueConverter<IReadOnlyList<string>, string>(
            tags => JsonSerializer.Serialize(tags, JsonOptions),
            json => DeserializeTags(json));

        var tagsComparer = new ValueComparer<IReadOnlyList<string>>(
            (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
            tags => tags.Aggregate(0, (hash, tag) => HashCode.Combine(hash, StringComparer.Ordinal.GetHashCode(tag))),
            tags => tags.ToList().AsReadOnly());

        modelBuilder.Entity<SparkIdea>(entity =>
        {
            entity.ToTable("Sparks");

            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id)
                .ValueGeneratedNever();

            entity.Property(s => s.RawText)
                .IsRequired()
                .HasMaxLength(10_000);

            entity.Property(s => s.GeneratedTitle)
                .HasMaxLength(200);

            entity.Property(s => s.AiExpansion)
                .HasMaxLength(20_000);

            entity.Property(s => s.Tags)
                .HasConversion(tagsConverter, tagsComparer)
                .UsePropertyAccessMode(PropertyAccessMode.Property)
                .HasColumnType("TEXT")
                .IsRequired();

            entity.Property(s => s.Status)
                .IsRequired()
                .HasConversion<int>();

            entity.Property(s => s.CreatedAt)
                .IsRequired();

            entity.Property(s => s.LastReviewedAt);

            entity.HasIndex(s => s.Status);
            entity.HasIndex(s => s.CreatedAt);
            entity.HasIndex(s => new { s.Status, s.CreatedAt });
        });
    }

    private static IReadOnlyList<string> DeserializeTags(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
    }
}
