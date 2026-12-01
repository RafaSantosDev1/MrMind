namespace IdeaHub.Application.Contracts;

/// <summary>
/// Summary DTO returned in paginated idea listings.
/// </summary>
public sealed record IdeaSummaryResponse(
    Guid Id,
    string Title,
    string NormalizedSummary,
    string OriginalLanguage,
    string WorkingLanguage,
    string OpportunityType,
    string Niche,
    IReadOnlyList<string> Tags,
    string? OriginCountry,
    string? ReferenceUrl,
    string SourceType,
    string Status,
    decimal PotentialScore,
    int LikeCount,
    int CommentCount,
    DateTimeOffset CreatedAt);
