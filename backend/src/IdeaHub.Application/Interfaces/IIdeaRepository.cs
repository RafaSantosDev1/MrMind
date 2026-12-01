using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Interfaces;

public enum IdeaSortOrder
{
    Recent = 0,
    MostLiked = 1
}

/// <summary>
/// Normalized filter criteria for querying ideas.
/// </summary>
public sealed record IdeaFilterCriteria(
    int Page,
    int PageSize,
    OpportunityType? OpportunityType,
    string? Niche,
    string? OriginalLanguage,
    CurationStatus? Status,
    SourceType? SourceType,
    string? SearchQuery,
    IdeaSortOrder SortOrder = IdeaSortOrder.Recent);

/// <summary>
/// Persistence abstraction for reading and storing multilingual ideas, likes, and comments.
/// </summary>
public interface IIdeaRepository
{
    Task<(IReadOnlyList<Idea> Items, int TotalCount)> GetPagedAsync(
        IdeaFilterCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<Idea?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Guid?> FindActiveIdByContentHashAsync(
        string contentHash,
        CancellationToken cancellationToken = default);

    Task AddIdeaWithTagsAsync(
        Idea idea,
        IReadOnlyList<string> tagSlugs,
        CancellationToken cancellationToken = default);

    Task<int?> IncrementLikeAsync(
        Guid ideaId,
        CancellationToken cancellationToken = default);

    Task<int?> DecrementLikeAsync(
        Guid ideaId,
        CancellationToken cancellationToken = default);

    Task<IdeaComment?> AddCommentAsync(
        IdeaComment comment,
        CancellationToken cancellationToken = default);
}
