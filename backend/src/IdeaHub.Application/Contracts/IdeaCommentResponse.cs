namespace IdeaHub.Application.Contracts;

/// <summary>
/// Comment DTO associated with a curated or pending idea.
/// </summary>
public sealed record IdeaCommentResponse(
    Guid Id,
    Guid IdeaId,
    string AuthorName,
    string Content,
    string? LanguageCode,
    DateTimeOffset CreatedAt);
