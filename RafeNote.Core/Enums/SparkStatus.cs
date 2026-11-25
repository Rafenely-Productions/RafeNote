namespace RafeNote.Core.Enums;

/// <summary>
/// Represents the lifecycle state of a captured <see cref="Entities.SparkIdea"/>.
/// </summary>
public enum SparkStatus
{
    /// <summary>
    /// Newly captured idea awaiting triage/review.
    /// </summary>
    Spark = 0,

    /// <summary>
    /// Idea promoted from review to active incubation.
    /// </summary>
    Incubating = 1,

    /// <summary>
    /// Idea archived out of active focus.
    /// </summary>
    Archived = 2
}
