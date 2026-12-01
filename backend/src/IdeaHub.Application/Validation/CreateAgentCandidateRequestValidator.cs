using IdeaHub.Application.Common;
using IdeaHub.Application.Contracts;

namespace IdeaHub.Application.Validation;

/// <summary>
/// Validates structured candidate submissions coming from discovery agents.
/// </summary>
public sealed class CreateAgentCandidateRequestValidator : IRequestValidator<CreateAgentCandidateRequest>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateAgentCandidateRequest request)
    {
        var errors = new ValidationErrorsBuilder();

        if (string.IsNullOrWhiteSpace(request.RawTitle))
        {
            errors.Add("rawTitle", "RawTitle is required.");
        }
        else if (request.RawTitle.Trim().Length > 300)
        {
            errors.Add("rawTitle", "RawTitle cannot exceed 300 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.RawDescription))
        {
            errors.Add("rawDescription", "RawDescription is required.");
        }
        else if (request.RawDescription.Trim().Length < 5)
        {
            errors.Add("rawDescription", "RawDescription must be at least 5 characters long.");
        }
        else if (request.RawDescription.Trim().Length > 10_000)
        {
            errors.Add("rawDescription", "RawDescription cannot exceed 10,000 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.DetectedLanguage))
        {
            errors.Add("detectedLanguage", "DetectedLanguage is required.");
        }
        else
        {
            var lang = request.DetectedLanguage.Trim();
            if (lang.Length > 10 || !ValidationHelpers.IsValidLanguageCode(lang))
            {
                errors.Add("detectedLanguage", "DetectedLanguage must be a valid ISO language tag (e.g. 'en', 'es', 'ja').");
            }
        }

        if (string.IsNullOrWhiteSpace(request.SuggestedCategory) ||
            !OpportunityTypeParser.TryParse(request.SuggestedCategory, out _))
        {
            errors.Add("suggestedCategory", "SuggestedCategory must match a valid OpportunityType (Site, YouTubeNiche, WorkModel, RisingField, InternationalAdaptation).");
        }

        if (!string.IsNullOrWhiteSpace(request.OriginCountry) &&
            !ValidationHelpers.IsValidCountryCode(request.OriginCountry))
        {
            errors.Add("originCountry", "OriginCountry must be a 2-letter ISO 3166-1 alpha-2 country code.");
        }

        if (string.IsNullOrWhiteSpace(request.SourceUrl))
        {
            errors.Add("sourceUrl", "SourceUrl is required.");
        }
        else
        {
            var url = request.SourceUrl.Trim();
            if (url.Length > 1000)
            {
                errors.Add("sourceUrl", "SourceUrl cannot exceed 1000 characters.");
            }
            else if (!ValidationHelpers.IsValidHttpUrl(url))
            {
                errors.Add("sourceUrl", "SourceUrl must be a valid absolute HTTP or HTTPS URL.");
            }
        }

        if (string.IsNullOrWhiteSpace(request.SourceName))
        {
            errors.Add("sourceName", "SourceName is required.");
        }
        else if (request.SourceName.Trim().Length > 120)
        {
            errors.Add("sourceName", "SourceName cannot exceed 120 characters.");
        }

        if (request.TractionSignals is null ||
            request.TractionSignals.Count == 0 ||
            request.TractionSignals.All(string.IsNullOrWhiteSpace))
        {
            errors.Add("tractionSignals", "TractionSignals must contain at least one non-empty signal.");
        }
        else if (request.TractionSignals.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add("tractionSignals", "TractionSignals cannot contain empty entries.");
        }

        if (request.AdaptationNotes is not null && request.AdaptationNotes.Trim().Length > 2000)
        {
            errors.Add("adaptationNotes", "AdaptationNotes cannot exceed 2000 characters.");
        }

        return errors.Build();
    }
}
