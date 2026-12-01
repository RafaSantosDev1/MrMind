namespace IdeaHub.Domain.Entities;

/// <summary>
/// Represents a normalized taxonomy tag used to classify ideas.
/// </summary>
public class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public ICollection<IdeaTag> IdeaTags { get; set; } = new List<IdeaTag>();
}
