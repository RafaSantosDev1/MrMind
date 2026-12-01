namespace IdeaHub.Domain.Entities;

/// <summary>
/// Stores a localized title and summary for an <see cref="Idea"/> in a specific target language.
/// </summary>
public class IdeaTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid IdeaId { get; set; }

    public Idea Idea { get; set; } = null!;

    public string LanguageCode { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;
}
