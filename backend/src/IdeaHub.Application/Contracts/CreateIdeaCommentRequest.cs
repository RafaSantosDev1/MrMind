namespace IdeaHub.Application.Contracts;

/// <summary>
/// Request payload for posting a comment on an idea.
/// </summary>
public sealed record CreateIdeaCommentRequest(
    string? AuthorName,
    string Content,
    string? LanguageCode = null);
