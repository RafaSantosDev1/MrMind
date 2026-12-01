namespace IdeaHub.Domain.Entities;

/// <summary>
/// Join entity linking an <see cref="Idea"/> to a <see cref="Tag"/>.
/// </summary>
public class IdeaTag
{
    public Guid IdeaId { get; set; }

    public Idea Idea { get; set; } = null!;

    public Guid TagId { get; set; }

    public Tag Tag { get; set; } = null!;
}
