using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Interfaces;

/// <summary>
/// Input payload passed to the multilingual idea organizer pipeline.
/// </summary>
public sealed record OrganizeIdeaInput(
    string RawContent,
    string? RawTitle,
    string? DeclaredLanguage,
    string? ReferenceUrl,
    string? SuggestedCategory,
    string? OriginCountry,
    string? SourceIdentifier,
    SourceType SourceType,
    IReadOnlyList<string>? TractionSignals = null,
    string? Notes = null,
    string WorkingLanguage = "pt");

/// <summary>
/// Normalized output produced by <see cref="IIdeaOrganizerService"/> ready for persistence.
/// </summary>
public sealed record OrganizedIdeaResult(
    string OriginalLanguage,
    string? OriginalTitle,
    string OriginalContent,
    string WorkingLanguage,
    string NormalizedTitle,
    string NormalizedSummary,
    OpportunityType OpportunityType,
    string Niche,
    string? OriginCountry,
    string? CleanReferenceUrl,
    string ContentHash,
    decimal PotentialScore,
    decimal ValidationScore,
    CurationStatus Status,
    IReadOnlyList<string> Tags);

/// <summary>
/// Service contract responsible for language detection, URL/text cleanup, hashing, and preliminary classification.
/// </summary>
public interface IIdeaOrganizerService
{
    Task<OrganizedIdeaResult> OrganizeAsync(
        OrganizeIdeaInput input,
        CancellationToken cancellationToken = default);
}
