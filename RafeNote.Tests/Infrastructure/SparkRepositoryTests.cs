using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RafeNote.Core.Entities;
using RafeNote.Core.Enums;
using RafeNote.Infrastructure.Data;
using RafeNote.Infrastructure.Repositories;

namespace RafeNote.Tests.Infrastructure;

public sealed class SparkRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<RafeNoteDbContext> _options;

    public SparkRepositoryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<RafeNoteDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var setupContext = new RafeNoteDbContext(_options);
        setupContext.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    [Fact]
    public async Task AddAsync_AndGetByIdAsync_ShouldPersistAndDeserializeTags()
    {
        var spark = SparkIdea.Create("Build local-first capture app").Value!;
        spark.UpdateEnrichment(
            "Local Capture App",
            "Offline-first SQLite storage with optional enrichment.",
            ["dotnet", "sqlite", "local-first"]);

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var writeRepo = new SparkRepository(writeContext);
            await writeRepo.AddAsync(spark);
        }

        await using var readContext = new RafeNoteDbContext(_options);
        var readRepo = new SparkRepository(readContext);
        var loaded = await readRepo.GetByIdAsync(spark.Id);

        Assert.NotNull(loaded);
        Assert.Equal(spark.Id, loaded.Id);
        Assert.Equal("Build local-first capture app", loaded.RawText);
        Assert.Equal("Local Capture App", loaded.GeneratedTitle);
        Assert.Equal("Offline-first SQLite storage with optional enrichment.", loaded.AiExpansion);
        Assert.Equal(SparkStatus.Spark, loaded.Status);
        Assert.Equal(["dotnet", "sqlite", "local-first"], loaded.Tags);
    }

    [Fact]
    public async Task UpdateAsync_ShouldPersistStatusTransitionNotesAndUpdatedTags()
    {
        var spark = SparkIdea.Create("Initial spark idea").Value!;

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(writeContext);
            await repo.AddAsync(spark);
        }

        await using (var updateContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(updateContext);
            var existing = await repo.GetByIdAsync(spark.Id);
            Assert.NotNull(existing);

            existing.AppendNote("Follow-up thought");
            existing.UpdateEnrichment("Refined Title", null, ["updated", "architecture"]);
            existing.MarkAsIncubating();

            await repo.UpdateAsync(existing);
        }

        await using var verifyContext = new RafeNoteDbContext(_options);
        var verifyRepo = new SparkRepository(verifyContext);
        var updated = await verifyRepo.GetByIdAsync(spark.Id);

        Assert.NotNull(updated);
        Assert.Equal("Initial spark idea\n\nFollow-up thought", updated.RawText);
        Assert.Equal("Refined Title", updated.GeneratedTitle);
        Assert.Equal(SparkStatus.Incubating, updated.Status);
        Assert.NotNull(updated.LastReviewedAt);
        Assert.Equal(["updated", "architecture"], updated.Tags);
    }

    [Fact]
    public async Task GetNextForReviewAsync_ShouldReturnOldestSparkWithSparkStatus()
    {
        var oldest = SparkIdea.Create("Oldest spark").Value!;
        await Task.Delay(15);
        var middle = SparkIdea.Create("Middle spark").Value!;
        await Task.Delay(15);
        var newest = SparkIdea.Create("Newest spark").Value!;

        oldest.MarkAsIncubating();

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(writeContext);
            await repo.AddAsync(newest);
            await repo.AddAsync(oldest);
            await repo.AddAsync(middle);
        }

        await using var readContext = new RafeNoteDbContext(_options);
        var readRepo = new SparkRepository(readContext);

        var next = await readRepo.GetNextForReviewAsync();

        Assert.NotNull(next);
        Assert.Equal(middle.Id, next.Id);
        Assert.Equal("Middle spark", next.RawText);
    }

    [Fact]
    public async Task GetNextForReviewAsync_ShouldReturnNull_WhenNoSparksArePending()
    {
        var archived = SparkIdea.Create("Archived spark").Value!;
        archived.Archive();

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(writeContext);
            await repo.AddAsync(archived);
        }

        await using var readContext = new RafeNoteDbContext(_options);
        var readRepo = new SparkRepository(readContext);

        var next = await readRepo.GetNextForReviewAsync();

        Assert.Null(next);
    }

    [Fact]
    public async Task CountByStatusAsync_ShouldReturnExpectedCounts()
    {
        var s1 = SparkIdea.Create("Spark one").Value!;
        var s2 = SparkIdea.Create("Spark two").Value!;
        var inc = SparkIdea.Create("Incubating one").Value!;
        inc.MarkAsIncubating();
        var arch = SparkIdea.Create("Archived one").Value!;
        arch.Archive();

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(writeContext);
            await repo.AddAsync(s1);
            await repo.AddAsync(s2);
            await repo.AddAsync(inc);
            await repo.AddAsync(arch);
        }

        await using var readContext = new RafeNoteDbContext(_options);
        var readRepo = new SparkRepository(readContext);

        Assert.Equal(2, await readRepo.CountByStatusAsync(SparkStatus.Spark));
        Assert.Equal(1, await readRepo.CountByStatusAsync(SparkStatus.Incubating));
        Assert.Equal(1, await readRepo.CountByStatusAsync(SparkStatus.Archived));
    }

    [Fact]
    public async Task SearchAsync_ShouldFilterByStatusAndQueryAcrossFieldsAndTags()
    {
        var sparkA = SparkIdea.Create("Design offline sync queue").Value!;
        sparkA.UpdateEnrichment("Sync Queue", "Use SQLite outbox pattern", ["sync", "mobile"]);
        sparkA.MarkAsIncubating();

        var sparkB = SparkIdea.Create("Learn Rust ownership").Value!;
        sparkB.UpdateEnrichment("Rust Ownership", "Borrow checker notes", ["rust", "systems"]);

        var sparkC = SparkIdea.Create("Archive old prototype").Value!;
        sparkC.UpdateEnrichment("Legacy Prototype", null, ["sync"]);
        sparkC.Archive();

        await using (var writeContext = new RafeNoteDbContext(_options))
        {
            var repo = new SparkRepository(writeContext);
            await repo.AddAsync(sparkA);
            await repo.AddAsync(sparkB);
            await repo.AddAsync(sparkC);
        }

        await using var readContext = new RafeNoteDbContext(_options);
        var readRepo = new SparkRepository(readContext);

        var allIncubating = await readRepo.SearchAsync(status: SparkStatus.Incubating);
        Assert.Single(allIncubating);
        Assert.Equal(sparkA.Id, allIncubating[0].Id);

        var byTag = await readRepo.SearchAsync(query: "RUST");
        Assert.Single(byTag);
        Assert.Equal(sparkB.Id, byTag[0].Id);

        var byExpansionAndStatus = await readRepo.SearchAsync(query: "outbox", status: SparkStatus.Incubating);
        Assert.Single(byExpansionAndStatus);
        Assert.Equal(sparkA.Id, byExpansionAndStatus[0].Id);

        var byTagAcrossStatuses = await readRepo.SearchAsync(query: "sync");
        Assert.Equal(2, byTagAcrossStatuses.Count);
        Assert.Contains(byTagAcrossStatuses, s => s.Id == sparkA.Id);
        Assert.Contains(byTagAcrossStatuses, s => s.Id == sparkC.Id);
    }

    [Fact]
    public void Model_ShouldConfigureIndexesOnStatusAndCreatedAt()
    {
        using var context = new RafeNoteDbContext(_options);
        var entityType = context.Model.FindEntityType(typeof(SparkIdea));
        Assert.NotNull(entityType);

        var indexedProperties = entityType.GetIndexes()
            .Select(i => i.Properties.Select(p => p.Name).ToArray())
            .ToList();

        Assert.Contains(indexedProperties, props => props is [nameof(SparkIdea.Status)]);
        Assert.Contains(indexedProperties, props => props is [nameof(SparkIdea.CreatedAt)]);
    }
}
