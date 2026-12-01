using IdeaHub.Application.Contracts;

namespace IdeaHub.Application.Interfaces;

/// <summary>
/// Application use-case service for querying, ingesting, liking, and commenting on ideas.
/// </summary>
public interface IIdeaService
{
    Task<PagedResponse<IdeaSummaryResponse>> GetIdeasAsync(
        GetIdeasQuery query,
        CancellationToken cancellationToken = default);

    Task<IdeaDetailResponse> GetIdeaByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IdeaDetailResponse> SubmitIdeaAsync(
        CreateIdeaSubmissionRequest request,
        CancellationToken cancellationToken = default);

    Task<IdeaDetailResponse> IngestCandidateAsync(
        CreateAgentCandidateRequest request,
        CancellationToken cancellationToken = default);

    Task<IdeaLikeResponse> LikeIdeaAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IdeaLikeResponse> UnlikeIdeaAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IdeaCommentResponse> AddCommentAsync(
        Guid id,
        CreateIdeaCommentRequest request,
        CancellationToken cancellationToken = default);
}
