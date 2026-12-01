using IdeaHub.Application.Common;
using IdeaHub.Application.Common.Exceptions;
using IdeaHub.Application.Contracts;
using IdeaHub.Application.Interfaces;
using IdeaHub.Application.Validation;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Services;

/// <summary>
/// Orchestrates idea queries, human submissions, agent candidate ingestion, likes, and comments.
/// </summary>
public sealed class IdeaService : IIdeaService
{
    private readonly IIdeaRepository _repository;
    private readonly IIdeaOrganizerService _organizer;
    private readonly IRequestValidator<GetIdeasQuery> _queryValidator;
    private readonly IRequestValidator<CreateIdeaSubmissionRequest> _submissionValidator;
    private readonly IRequestValidator<CreateAgentCandidateRequest> _candidateValidator;
    private readonly IRequestValidator<CreateIdeaCommentRequest> _commentValidator;

    public IdeaService(
        IIdeaRepository repository,
        IIdeaOrganizerService organizer,
        IRequestValidator<GetIdeasQuery> queryValidator,
        IRequestValidator<CreateIdeaSubmissionRequest> submissionValidator,
        IRequestValidator<CreateAgentCandidateRequest> candidateValidator,
        IRequestValidator<CreateIdeaCommentRequest> commentValidator)
    {
        _repository = repository;
        _organizer = organizer;
        _queryValidator = queryValidator;
        _submissionValidator = submissionValidator;
        _candidateValidator = candidateValidator;
        _commentValidator = commentValidator;
    }

    public async Task<PagedResponse<IdeaSummaryResponse>> GetIdeasAsync(
        GetIdeasQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidationHelpers.EnsureValid(_queryValidator, query);

        var clampedPageSize = Math.Clamp(query.PageSize, 1, GetIdeasQueryValidator.MaxPageSize);

        OpportunityType? parsedOpportunityType = null;
        var rawCategory = !string.IsNullOrWhiteSpace(query.OpportunityType)
            ? query.OpportunityType
            : query.Category;
        if (OpportunityTypeParser.TryParse(rawCategory, out var oppType))
        {
            parsedOpportunityType = oppType;
        }

        CurationStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<CurationStatus>(query.Status.Trim(), ignoreCase: true, out var status))
        {
            parsedStatus = status;
        }

        SourceType? parsedSourceType = null;
        if (!string.IsNullOrWhiteSpace(query.SourceType) &&
            Enum.TryParse<SourceType>(query.SourceType.Trim(), ignoreCase: true, out var sourceType))
        {
            parsedSourceType = sourceType;
        }

        var sortOrder = ParseSortOrder(query.SortBy);

        var criteria = new IdeaFilterCriteria(
            Page: query.Page,
            PageSize: clampedPageSize,
            OpportunityType: parsedOpportunityType,
            Niche: string.IsNullOrWhiteSpace(query.Niche) ? null : query.Niche.Trim(),
            OriginalLanguage: string.IsNullOrWhiteSpace(query.OriginalLanguage) ? null : query.OriginalLanguage.Trim().ToLowerInvariant(),
            Status: parsedStatus,
            SourceType: parsedSourceType,
            SearchQuery: string.IsNullOrWhiteSpace(query.Q) ? null : query.Q.Trim(),
            SortOrder: sortOrder);

        var (items, totalCount) = await _repository.GetPagedAsync(criteria, cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)clampedPageSize);
        var hasNext = query.Page < totalPages;

        var summaries = items.Select(MapToSummary).ToList();

        return new PagedResponse<IdeaSummaryResponse>(
            Items: summaries,
            Page: query.Page,
            PageSize: clampedPageSize,
            TotalCount: totalCount,
            TotalPages: totalPages,
            HasNext: hasNext);
    }

    public async Task<IdeaDetailResponse> GetIdeaByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var idea = await _repository.GetByIdAsync(id, cancellationToken);
        if (idea is null)
        {
            throw new NotFoundException($"Idea '{id}' was not found.");
        }

        return MapToDetail(idea);
    }

    public async Task<IdeaDetailResponse> SubmitIdeaAsync(
        CreateIdeaSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidationHelpers.EnsureValid(_submissionValidator, request);

        var organized = await _organizer.OrganizeAsync(
            new OrganizeIdeaInput(
                RawContent: request.RawContent,
                RawTitle: null,
                DeclaredLanguage: request.DeclaredLanguage,
                ReferenceUrl: request.ReferenceUrl,
                SuggestedCategory: null,
                OriginCountry: null,
                SourceIdentifier: "human-web",
                SourceType: SourceType.Human,
                TractionSignals: null,
                Notes: request.AuthorNotes),
            cancellationToken);

        return await PersistOrganizedIdeaAsync(organized, SourceType.Human, "human-web", cancellationToken);
    }

    public async Task<IdeaDetailResponse> IngestCandidateAsync(
        CreateAgentCandidateRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidationHelpers.EnsureValid(_candidateValidator, request);

        var organized = await _organizer.OrganizeAsync(
            new OrganizeIdeaInput(
                RawContent: request.RawDescription,
                RawTitle: request.RawTitle,
                DeclaredLanguage: request.DetectedLanguage,
                ReferenceUrl: request.SourceUrl,
                SuggestedCategory: request.SuggestedCategory,
                OriginCountry: request.OriginCountry,
                SourceIdentifier: request.SourceName.Trim(),
                SourceType: SourceType.Agent,
                TractionSignals: request.TractionSignals,
                Notes: request.AdaptationNotes),
            cancellationToken);

        return await PersistOrganizedIdeaAsync(organized, SourceType.Agent, request.SourceName.Trim(), cancellationToken);
    }

    public async Task<IdeaLikeResponse> LikeIdeaAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var updatedCount = await _repository.IncrementLikeAsync(id, cancellationToken);
        if (!updatedCount.HasValue)
        {
            throw new NotFoundException($"Idea '{id}' was not found.");
        }

        return new IdeaLikeResponse(id, updatedCount.Value);
    }

    public async Task<IdeaLikeResponse> UnlikeIdeaAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var updatedCount = await _repository.DecrementLikeAsync(id, cancellationToken);
        if (!updatedCount.HasValue)
        {
            throw new NotFoundException($"Idea '{id}' was not found.");
        }

        return new IdeaLikeResponse(id, updatedCount.Value);
    }

    public async Task<IdeaCommentResponse> AddCommentAsync(
        Guid id,
        CreateIdeaCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidationHelpers.EnsureValid(_commentValidator, request);

        var sanitizedAuthor = InputSanitizer.SanitizePlainText(request.AuthorName);
        var trimmedAuthor = string.IsNullOrWhiteSpace(sanitizedAuthor)
            ? "Anónimo"
            : sanitizedAuthor;

        var sanitizedContent = InputSanitizer.SanitizePlainText(request.Content);

        var comment = new IdeaComment
        {
            Id = Guid.NewGuid(),
            IdeaId = id,
            AuthorName = trimmedAuthor,
            Content = sanitizedContent,
            LanguageCode = string.IsNullOrWhiteSpace(request.LanguageCode)
                ? null
                : request.LanguageCode.Trim().ToLowerInvariant(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        var persisted = await _repository.AddCommentAsync(comment, cancellationToken);
        if (persisted is null)
        {
            throw new NotFoundException($"Idea '{id}' was not found.");
        }

        return new IdeaCommentResponse(
            Id: persisted.Id,
            IdeaId: persisted.IdeaId,
            AuthorName: persisted.AuthorName,
            Content: persisted.Content,
            LanguageCode: persisted.LanguageCode,
            CreatedAt: persisted.CreatedAt);
    }

    private async Task<IdeaDetailResponse> PersistOrganizedIdeaAsync(
        OrganizedIdeaResult organized,
        SourceType sourceType,
        string? sourceIdentifier,
        CancellationToken cancellationToken)
    {
        var existingId = await _repository.FindActiveIdByContentHashAsync(
            organized.ContentHash,
            cancellationToken);

        // Enforce editorial safety: never publish directly as Curated during ingestion.
        var initialStatus = existingId.HasValue
            ? CurationStatus.Duplicate
            : CurationStatus.PendingReview;

        var now = DateTimeOffset.UtcNow;
        var idea = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = organized.OriginalLanguage,
            OriginalTitle = organized.OriginalTitle,
            OriginalContent = organized.OriginalContent,
            WorkingLanguage = organized.WorkingLanguage,
            NormalizedTitle = organized.NormalizedTitle,
            NormalizedSummary = organized.NormalizedSummary,
            OpportunityType = organized.OpportunityType,
            Niche = organized.Niche,
            OriginCountry = organized.OriginCountry,
            ExternalReferenceUrl = organized.CleanReferenceUrl,
            SourceType = sourceType,
            SourceIdentifier = sourceIdentifier,
            PotentialScore = organized.PotentialScore,
            ValidationScore = organized.ValidationScore,
            LikeCount = 0,
            CurationStatus = initialStatus,
            ContentHash = organized.ContentHash,
            DuplicateOfIdeaId = existingId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddIdeaWithTagsAsync(idea, organized.Tags, cancellationToken);

        var persisted = await _repository.GetByIdAsync(idea.Id, cancellationToken) ?? idea;
        return MapToDetail(persisted);
    }

    private static IdeaSortOrder ParseSortOrder(string? sortBy)
    {
        if (!string.IsNullOrWhiteSpace(sortBy) &&
            (sortBy.Trim().Equals("mostLiked", StringComparison.OrdinalIgnoreCase) ||
             sortBy.Trim().Equals("top", StringComparison.OrdinalIgnoreCase)))
        {
            return IdeaSortOrder.MostLiked;
        }

        return IdeaSortOrder.Recent;
    }

    private static IdeaSummaryResponse MapToSummary(Idea idea)
        => new(
            Id: idea.Id,
            Title: idea.NormalizedTitle,
            NormalizedSummary: idea.NormalizedSummary,
            OriginalLanguage: idea.OriginalLanguage,
            WorkingLanguage: idea.WorkingLanguage,
            OpportunityType: idea.OpportunityType.ToString(),
            Niche: idea.Niche,
            Tags: idea.IdeaTags.Select(it => it.Tag.Slug).OrderBy(s => s, StringComparer.Ordinal).ToList(),
            OriginCountry: idea.OriginCountry,
            ReferenceUrl: idea.ExternalReferenceUrl,
            SourceType: idea.SourceType.ToString(),
            Status: idea.CurationStatus.ToString(),
            PotentialScore: idea.PotentialScore,
            LikeCount: idea.LikeCount,
            CommentCount: idea.Comments.Count,
            CreatedAt: idea.CreatedAt);

    private static IdeaDetailResponse MapToDetail(Idea idea)
    {
        var comments = idea.Comments
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new IdeaCommentResponse(
                Id: c.Id,
                IdeaId: c.IdeaId,
                AuthorName: c.AuthorName,
                Content: c.Content,
                LanguageCode: c.LanguageCode,
                CreatedAt: c.CreatedAt))
            .ToList();

        return new IdeaDetailResponse(
            Id: idea.Id,
            Title: idea.NormalizedTitle,
            NormalizedSummary: idea.NormalizedSummary,
            OriginalLanguage: idea.OriginalLanguage,
            OriginalTitle: idea.OriginalTitle,
            OriginalContent: idea.OriginalContent,
            WorkingLanguage: idea.WorkingLanguage,
            OpportunityType: idea.OpportunityType.ToString(),
            Niche: idea.Niche,
            Tags: idea.IdeaTags.Select(it => it.Tag.Slug).OrderBy(s => s, StringComparer.Ordinal).ToList(),
            OriginCountry: idea.OriginCountry,
            ReferenceUrl: idea.ExternalReferenceUrl,
            SourceType: idea.SourceType.ToString(),
            SourceIdentifier: idea.SourceIdentifier,
            Status: idea.CurationStatus.ToString(),
            PotentialScore: idea.PotentialScore,
            ValidationScore: idea.ValidationScore,
            LikeCount: idea.LikeCount,
            CommentCount: comments.Count,
            DuplicateOfIdeaId: idea.DuplicateOfIdeaId,
            CreatedAt: idea.CreatedAt,
            UpdatedAt: idea.UpdatedAt,
            Translations: idea.Translations
                .OrderBy(t => t.LanguageCode, StringComparer.Ordinal)
                .Select(t => new IdeaTranslationResponse(t.LanguageCode, t.Title, t.Summary))
                .ToList(),
            Comments: comments);
    }
}
