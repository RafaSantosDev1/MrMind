namespace IdeaHub.Domain.Entities;

/// <summary>
/// Represents a user or reviewer comment on a submitted or discovered idea.
/// </summary>
public class IdeaComment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid IdeaId { get; set; }

    public Idea Idea { get; set; } = null!;

    public string AuthorName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? LanguageCode { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
