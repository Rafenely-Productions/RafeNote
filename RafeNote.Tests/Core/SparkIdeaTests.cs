using RafeNote.Core.Entities;
using RafeNote.Core.Enums;

namespace RafeNote.Tests.Core;

public sealed class SparkIdeaTests
{
    [Fact]
    public void Create_WithValidText_ShouldInitializeEncapsulatedEntity()
    {
        var before = DateTime.UtcNow;

        var result = SparkIdea.Create("  Build a keyboard-first idea capture app  ");

        var after = DateTime.UtcNow;

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        var spark = result.Value;
        Assert.NotEqual(Guid.Empty, spark.Id);
        Assert.Equal("Build a keyboard-first idea capture app", spark.RawText);
        Assert.Equal(SparkStatus.Spark, spark.Status);
        Assert.InRange(spark.CreatedAt, before, after);
        Assert.Null(spark.LastReviewedAt);
        Assert.Null(spark.GeneratedTitle);
        Assert.Null(spark.AiExpansion);
        Assert.Empty(spark.Tags);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Create_WithEmptyOrWhitespaceText_ShouldReturnFailure(string? invalidText)
    {
        var result = SparkIdea.Create(invalidText!);

        Assert.True(result.IsFailure);
        Assert.Null(result.Value);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void MarkAsIncubating_ShouldUpdateStatusAndLastReviewedAt()
    {
        var spark = SparkIdea.Create("Explore offline local AI models").Value!;
        var before = DateTime.UtcNow;

        spark.MarkAsIncubating();

        var after = DateTime.UtcNow;

        Assert.Equal(SparkStatus.Incubating, spark.Status);
        Assert.NotNull(spark.LastReviewedAt);
        Assert.InRange(spark.LastReviewedAt.Value, before, after);
    }

    [Fact]
    public void Archive_FromSparkOrIncubating_ShouldUpdateStatusAndLastReviewedAt()
    {
        var spark = SparkIdea.Create("Idea to archive").Value!;
        spark.MarkAsIncubating();
        var before = DateTime.UtcNow;

        spark.Archive();

        var after = DateTime.UtcNow;

        Assert.Equal(SparkStatus.Archived, spark.Status);
        Assert.NotNull(spark.LastReviewedAt);
        Assert.InRange(spark.LastReviewedAt.Value, before, after);
    }

    [Fact]
    public void AppendNote_WithValidNote_ShouldAppendToRawTextAndReturnSuccess()
    {
        var spark = SparkIdea.Create("Initial spark").Value!;

        var result = spark.AppendNote("  Follow-up detail  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Initial spark\n\nFollow-up detail", spark.RawText);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AppendNote_WithInvalidNote_ShouldReturnFailureWithoutMutatingRawText(string? invalidNote)
    {
        var spark = SparkIdea.Create("Initial spark").Value!;

        var result = spark.AppendNote(invalidNote!);

        Assert.True(result.IsFailure);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
        Assert.Equal("Initial spark", spark.RawText);
    }

    [Fact]
    public void UpdateEnrichment_ShouldTrimValuesAndNormalizeDistinctTags()
    {
        var spark = SparkIdea.Create("Build local-first notes").Value!;

        spark.UpdateEnrichment(
            "  Local-First Notes  ",
            "  Expand with SQLite sync and instant search.  ",
            ["  maui ", "SQLite", "sqlite", "", "   ", "blazor"]);

        Assert.Equal("Local-First Notes", spark.GeneratedTitle);
        Assert.Equal("Expand with SQLite sync and instant search.", spark.AiExpansion);
        Assert.Equal(["maui", "SQLite", "blazor"], spark.Tags);
    }

    [Fact]
    public void UpdateEnrichment_WithNullOrWhitespaceFields_ShouldPreserveExistingValues()
    {
        var spark = SparkIdea.Create("Raw idea").Value!;
        spark.UpdateEnrichment("Original Title", "Original Expansion", ["tag1"]);

        spark.UpdateEnrichment("   ", null, null);

        Assert.Equal("Original Title", spark.GeneratedTitle);
        Assert.Equal("Original Expansion", spark.AiExpansion);
        Assert.Equal(["tag1"], spark.Tags);
    }

    [Fact]
    public void Tags_ShouldBeReadOnlyAndNotCastableToMutableList()
    {
        var spark = SparkIdea.Create("Immutable tags test").Value!;
        spark.UpdateEnrichment("Title", null, ["design"]);

        Assert.IsNotType<List<string>>(spark.Tags);
    }
}
