namespace IdeaHub.Application.Contracts;

/// <summary>
/// Request payload for automated discovery agent candidates.
/// </summary>
public sealed record CreateAgentCandidateRequest(
    string RawTitle,
    string RawDescription,
    string DetectedLanguage,
    string SuggestedCategory,
    string? OriginCountry,
    string SourceUrl,
    string SourceName,
    IReadOnlyList<string> TractionSignals,
    string? AdaptationNotes);
