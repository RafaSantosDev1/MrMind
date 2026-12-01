using IdeaHub.Domain.Enums;

namespace IdeaHub.Domain.Entities;

/// <summary>
/// Represents a multilingual opportunity idea preserving its original text alongside normalized metadata.
/// </summary>
public class Idea
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OriginalLanguage { get; set; } = string.Empty;

    public string? OriginalTitle { get; set; }

    public string OriginalContent { get; set; } = string.Empty;

    public string WorkingLanguage { get; set; } = string.Empty;

    public string NormalizedTitle { get; set; } = string.Empty;

    public string NormalizedSummary { get; set; } = string.Empty;

    public OpportunityType OpportunityType { get; set; }

    public string Niche { get; set; } = string.Empty;

    public string? OriginCountry { get; set; }

    public string? ExternalReferenceUrl { get; set; }

    public SourceType SourceType { get; set; }

    public string? SourceIdentifier { get; set; }

    public decimal PotentialScore { get; set; }

    public decimal ValidationScore { get; set; }

    public int LikeCount { get; set; }

    public CurationStatus CurationStatus { get; set; } = CurationStatus.PendingReview;

    public string ContentHash { get; set; } = string.Empty;

    public Guid? DuplicateOfIdeaId { get; set; }

    public Idea? DuplicateOfIdea { get; set; }

    public ICollection<Idea> Duplicates { get; set; } = new List<Idea>();

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<IdeaTranslation> Translations { get; set; } = new List<IdeaTranslation>();

    public ICollection<IdeaTag> IdeaTags { get; set; } = new List<IdeaTag>();

    public ICollection<IdeaComment> Comments { get; set; } = new List<IdeaComment>();
}
