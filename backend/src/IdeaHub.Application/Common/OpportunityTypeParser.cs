using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Common;

/// <summary>
/// Parses <see cref="OpportunityType"/> values and common API category aliases uniformly.
/// </summary>
public static class OpportunityTypeParser
{
    private static readonly IReadOnlyDictionary<string, OpportunityType> Aliases =
        new Dictionary<string, OpportunityType>(StringComparer.OrdinalIgnoreCase)
        {
            ["site"] = OpportunityType.Site,
            ["saas"] = OpportunityType.Site,
            ["micro-saas"] = OpportunityType.Site,
            ["microsaas"] = OpportunityType.Site,
            ["directory"] = OpportunityType.Site,
            ["marketplace"] = OpportunityType.Site,
            ["youtubeniche"] = OpportunityType.YouTubeNiche,
            ["youtube-niche"] = OpportunityType.YouTubeNiche,
            ["youtube_niche"] = OpportunityType.YouTubeNiche,
            ["youtube"] = OpportunityType.YouTubeNiche,
            ["workmodel"] = OpportunityType.WorkModel,
            ["work-model"] = OpportunityType.WorkModel,
            ["work_model"] = OpportunityType.WorkModel,
            ["risingfield"] = OpportunityType.RisingField,
            ["rising-field"] = OpportunityType.RisingField,
            ["rising_field"] = OpportunityType.RisingField,
            ["internationaladaptation"] = OpportunityType.InternationalAdaptation,
            ["international-adaptation"] = OpportunityType.InternationalAdaptation,
            ["international_adaptation"] = OpportunityType.InternationalAdaptation
        };

    public static bool TryParse(string? rawValue, out OpportunityType opportunityType)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            opportunityType = default;
            return false;
        }

        var trimmed = rawValue.Trim();
        if (Aliases.TryGetValue(trimmed, out opportunityType))
        {
            return true;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out opportunityType)
            && Enum.IsDefined(opportunityType);
    }
}
