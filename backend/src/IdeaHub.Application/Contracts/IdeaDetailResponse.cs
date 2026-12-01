namespace IdeaHub.Application.Contracts;

/// <summary>
/// Localized translation representation of an idea.
/// </summary>
public sealed record IdeaTranslationResponse(
    string LanguageCode,
    string Title,
    string Summary);

/// <summary>
/// Detailed DTO preserving original multilingual content alongside normalized metadata, likes, and comments.
/// </summary>
public sealed record IdeaDetailResponse(
    Guid Id,
    string Title,
    string NormalizedSummary,
    string OriginalLanguage,
    string? OriginalTitle,
    string OriginalContent,
    string WorkingLanguage,
    string OpportunityType,
    string Niche,
    IReadOnlyList<string> Tags,
    string? OriginCountry,
    string? ReferenceUrl,
    string SourceType,
    string? SourceIdentifier,
    string Status,
    decimal PotentialScore,
    decimal ValidationScore,
    int LikeCount,
    int CommentCount,
    Guid? DuplicateOfIdeaId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<IdeaTranslationResponse> Translations,
    IReadOnlyList<IdeaCommentResponse> Comments);
