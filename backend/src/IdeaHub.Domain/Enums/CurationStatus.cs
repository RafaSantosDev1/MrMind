namespace IdeaHub.Domain.Enums;

/// <summary>
/// Tracks the editorial and deduplication lifecycle of an idea.
/// </summary>
public enum CurationStatus
{
    PendingReview = 0,
    Curated = 1,
    Duplicate = 2,
    Rejected = 3,
    Archived = 4
}
