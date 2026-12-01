namespace IdeaHub.Application.Contracts;

/// <summary>
/// Response returned after incrementing the like counter for an idea.
/// </summary>
public sealed record IdeaLikeResponse(
    Guid IdeaId,
    int LikeCount);
