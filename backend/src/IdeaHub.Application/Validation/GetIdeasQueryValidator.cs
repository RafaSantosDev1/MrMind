using IdeaHub.Application.Common;
using IdeaHub.Application.Contracts;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Validation;

/// <summary>
/// Validates pagination and filter parameters for idea listing queries.
/// </summary>
public sealed class GetIdeasQueryValidator : IRequestValidator<GetIdeasQuery>
{
    public const int MaxPageSize = 50;

    public IReadOnlyDictionary<string, string[]> Validate(GetIdeasQuery request)
    {
        var errors = new ValidationErrorsBuilder();

        if (request.Page < 1)
        {
            errors.Add("page", "Page must be greater than or equal to 1.");
        }

        if (request.PageSize < 1)
        {
            errors.Add("pageSize", "PageSize must be greater than or equal to 1.");
        }

        var rawOpportunityType = !string.IsNullOrWhiteSpace(request.OpportunityType)
            ? request.OpportunityType
            : request.Category;

        if (!string.IsNullOrWhiteSpace(rawOpportunityType) &&
            !OpportunityTypeParser.TryParse(rawOpportunityType, out _))
        {
            errors.Add("opportunityType", "OpportunityType must be one of: Site, YouTubeNiche, WorkModel, RisingField, InternationalAdaptation.");
        }

        if (!string.IsNullOrWhiteSpace(request.Status) &&
            (!Enum.TryParse<CurationStatus>(request.Status.Trim(), ignoreCase: true, out var status) || !Enum.IsDefined(status)))
        {
            errors.Add("status", "Status must be one of: PendingReview, Curated, Duplicate, Rejected, Archived.");
        }

        if (!string.IsNullOrWhiteSpace(request.SourceType) &&
            (!Enum.TryParse<SourceType>(request.SourceType.Trim(), ignoreCase: true, out var sourceType) || !Enum.IsDefined(sourceType)))
        {
            errors.Add("sourceType", "SourceType must be one of: Human, Agent.");
        }

        if (!string.IsNullOrWhiteSpace(request.OriginalLanguage) && request.OriginalLanguage.Trim().Length > 10)
        {
            errors.Add("originalLanguage", "OriginalLanguage cannot exceed 10 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.Niche) && request.Niche.Trim().Length > 120)
        {
            errors.Add("niche", "Niche cannot exceed 120 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.Q) && request.Q.Trim().Length > 200)
        {
            errors.Add("q", "Search query 'q' cannot exceed 200 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.SortBy))
        {
            var sort = request.SortBy.Trim();
            if (!sort.Equals("recent", StringComparison.OrdinalIgnoreCase) &&
                !sort.Equals("mostLiked", StringComparison.OrdinalIgnoreCase) &&
                !sort.Equals("top", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("sortBy", "SortBy must be one of: recent, mostLiked.");
            }
        }

        return errors.Build();
    }
}
