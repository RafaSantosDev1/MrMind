namespace IdeaHub.Application.Contracts;

/// <summary>
/// Query parameters for paginated and filtered idea discovery.
/// </summary>
public sealed record GetIdeasQuery(
    int Page = 1,
    int PageSize = 20,
    string? OpportunityType = null,
    string? Category = null,
    string? Niche = null,
    string? OriginalLanguage = null,
    string? Status = null,
    string? SourceType = null,
    string? Q = null,
    string? SortBy = null);
