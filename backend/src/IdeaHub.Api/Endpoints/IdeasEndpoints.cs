using IdeaHub.Application.Common;
using IdeaHub.Application.Contracts;
using IdeaHub.Application.Interfaces;

namespace IdeaHub.Api.Endpoints;

/// <summary>
/// Maps versioned HTTP endpoints for multilingual idea discovery, ingestion, likes, and comments.
/// </summary>
public static class IdeasEndpoints
{
    public static IEndpointRouteBuilder MapIdeasEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/v1/ideas")
            .WithTags("Ideas");

        group.MapGet("/", GetIdeasAsync)
            .WithName("GetIdeas")
            .WithSummary("Lists paginated ideas with optional discovery filters and sorting.")
            .RequireAuthorization(AuthPolicies.PublicRead)
            .RequireRateLimiting("read-policy")
            .Produces<PagedResponse<IdeaSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapGet("/{id:guid}", GetIdeaByIdAsync)
            .WithName("GetIdeaById")
            .WithSummary("Gets full multilingual details, likes, and comments for a specific idea.")
            .RequireAuthorization(AuthPolicies.PublicRead)
            .RequireRateLimiting("read-policy")
            .Produces<IdeaDetailResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/submissions", SubmitIdeaAsync)
            .WithName("CreateIdeaSubmission")
            .WithSummary("Submits a free-text idea in any language for review.")
            .RequireAuthorization(AuthPolicies.ContributorWrite)
            .RequireRateLimiting("write-policy")
            .Produces<IdeaDetailResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/candidates", IngestCandidateAsync)
            .WithName("CreateAgentCandidate")
            .WithSummary("Ingests a structured discovery candidate from an authorized agent.")
            .RequireAuthorization(AuthPolicies.AgentPipeline)
            .RequireRateLimiting("write-policy")
            .Produces<IdeaDetailResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/{id:guid}/like", LikeIdeaAsync)
            .WithName("LikeIdea")
            .WithSummary("Increments the like counter for an idea.")
            .RequireAuthorization(AuthPolicies.ContributorWrite)
            .RequireRateLimiting("write-policy")
            .Produces<IdeaLikeResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapDelete("/{id:guid}/like", UnlikeIdeaAsync)
            .WithName("UnlikeIdea")
            .WithSummary("Decrements the like counter for an idea (clamped at 0).")
            .RequireAuthorization(AuthPolicies.ContributorWrite)
            .RequireRateLimiting("write-policy")
            .Produces<IdeaLikeResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/{id:guid}/comments", AddCommentAsync)
            .WithName("CreateIdeaComment")
            .WithSummary("Posts a new comment on an idea.")
            .RequireAuthorization(AuthPolicies.ContributorWrite)
            .RequireRateLimiting("write-policy")
            .Produces<IdeaCommentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return endpoints;
    }

    private static async Task<IResult> GetIdeasAsync(
        [AsParameters] GetIdeasRequestParameters parameters,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var query = new GetIdeasQuery(
            Page: parameters.Page ?? 1,
            PageSize: parameters.PageSize ?? 20,
            OpportunityType: parameters.OpportunityType,
            Category: parameters.Category,
            Niche: parameters.Niche,
            OriginalLanguage: parameters.OriginalLanguage,
            Status: parameters.Status,
            SourceType: parameters.SourceType,
            Q: parameters.Q,
            SortBy: parameters.SortBy);

        var result = await ideaService.GetIdeasAsync(query, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetIdeaByIdAsync(
        Guid id,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var result = await ideaService.GetIdeaByIdAsync(id, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> SubmitIdeaAsync(
        CreateIdeaSubmissionRequest request,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var created = await ideaService.SubmitIdeaAsync(request, cancellationToken);
        return Results.Created($"/api/v1/ideas/{created.Id}", created);
    }

    private static async Task<IResult> IngestCandidateAsync(
        CreateAgentCandidateRequest request,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var created = await ideaService.IngestCandidateAsync(request, cancellationToken);
        return Results.Created($"/api/v1/ideas/{created.Id}", created);
    }

    private static async Task<IResult> LikeIdeaAsync(
        Guid id,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var result = await ideaService.LikeIdeaAsync(id, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> UnlikeIdeaAsync(
        Guid id,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var result = await ideaService.UnlikeIdeaAsync(id, cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> AddCommentAsync(
        Guid id,
        CreateIdeaCommentRequest request,
        IIdeaService ideaService,
        CancellationToken cancellationToken)
    {
        var created = await ideaService.AddCommentAsync(id, request, cancellationToken);
        return Results.Created($"/api/v1/ideas/{id}/comments/{created.Id}", created);
    }

    public sealed record GetIdeasRequestParameters(
        int? Page = null,
        int? PageSize = null,
        string? OpportunityType = null,
        string? Category = null,
        string? Niche = null,
        string? OriginalLanguage = null,
        string? Status = null,
        string? SourceType = null,
        string? Q = null,
        string? SortBy = null);
}
