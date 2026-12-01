namespace IdeaHub.Application.Contracts;

/// <summary>
/// Standardized paginated response envelope.
/// </summary>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNext);
