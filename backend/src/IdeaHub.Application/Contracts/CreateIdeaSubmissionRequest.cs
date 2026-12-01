namespace IdeaHub.Application.Contracts;

/// <summary>
/// Request payload for human-submitted multilingual ideas.
/// </summary>
public sealed record CreateIdeaSubmissionRequest(
    string RawContent,
    string? DeclaredLanguage,
    string? ReferenceUrl,
    string? AuthorNotes);
