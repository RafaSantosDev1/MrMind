using IdeaHub.Application.Common.Exceptions;
using IdeaHub.Application.Contracts;
using IdeaHub.Application.Interfaces;
using IdeaHub.Application.Services;
using IdeaHub.Application.Validation;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Tests;

public sealed class IdeaServiceTests
{
    [Fact]
    public async Task GetIdeasAsync_Clamps_PageSize_To_50_And_Computes_Pagination_Metadata()
    {
        var repo = new InMemoryIdeaRepository();
        var service = CreateService(repo);

        var result = await service.GetIdeasAsync(new GetIdeasQuery(Page: 1, PageSize: 120));

        Assert.Equal(50, result.PageSize);
        Assert.Equal(50, repo.LastCriteria?.PageSize);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasNext);
    }

    [Fact]
    public async Task GetIdeaByIdAsync_Throws_NotFoundException_When_Missing()
    {
        var service = CreateService(new InMemoryIdeaRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetIdeaByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task SubmitIdeaAsync_Throws_AppValidationException_For_Empty_Content()
    {
        var repo = new InMemoryIdeaRepository();
        var service = CreateService(repo);

        await Assert.ThrowsAsync<AppValidationException>(() =>
            service.SubmitIdeaAsync(new CreateIdeaSubmissionRequest("   ", null, null, null)));

        Assert.Empty(repo.Ideas);
    }

    [Fact]
    public async Task IngestCandidateAsync_Marks_Duplicate_When_Active_Hash_Exists_And_Never_Curated()
    {
        var repo = new InMemoryIdeaRepository();
        var service = CreateService(repo);

        var candidate = new CreateAgentCandidateRequest(
            RawTitle: "Micro-SaaS for Dental Clinics",
            RawDescription: "Automated patient recall workflows for dental clinics.",
            DetectedLanguage: "en",
            SuggestedCategory: "Site",
            OriginCountry: "US",
            SourceUrl: "https://example.com/dental?utm_source=bot",
            SourceName: "hn-agent",
            TractionSignals: new[] { "120 upvotes" },
            AdaptationNotes: null);

        var first = await service.IngestCandidateAsync(candidate);
        var second = await service.IngestCandidateAsync(candidate);

        Assert.Equal("PendingReview", first.Status);
        Assert.Equal("Duplicate", second.Status);
        Assert.Equal(first.Id, second.DuplicateOfIdeaId);
    }

    [Fact]
    public async Task LikeIdeaAsync_Increments_LikeCount_And_Throws_When_Missing()
    {
        var repo = new InMemoryIdeaRepository();
        var service = CreateService(repo);

        var created = await service.SubmitIdeaAsync(
            new CreateIdeaSubmissionRequest("Plataforma de nicho para oficinas locais.", "pt", null, null));

        var firstLike = await service.LikeIdeaAsync(created.Id);
        var secondLike = await service.LikeIdeaAsync(created.Id);
        var unliked = await service.UnlikeIdeaAsync(created.Id);

        Assert.Equal(1, firstLike.LikeCount);
        Assert.Equal(2, secondLike.LikeCount);
        Assert.Equal(1, unliked.LikeCount);
        await Assert.ThrowsAsync<NotFoundException>(() => service.LikeIdeaAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UnlikeIdeaAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AddCommentAsync_Persists_Comment_With_Default_Author_When_Blank()
    {
        var repo = new InMemoryIdeaRepository();
        var service = CreateService(repo);

        var created = await service.SubmitIdeaAsync(
            new CreateIdeaSubmissionRequest("Plataforma de nicho para oficinas locais.", "pt", null, null));

        var comment = await service.AddCommentAsync(
            created.Id,
            new CreateIdeaCommentRequest(AuthorName: "  ", Content: "  Excelente ideia para Portugal!  ", LanguageCode: "PT"));

        Assert.Equal("Anónimo", comment.AuthorName);
        Assert.Equal("Excelente ideia para Portugal!", comment.Content);
        Assert.Equal("pt", comment.LanguageCode);

        var detail = await service.GetIdeaByIdAsync(created.Id);
        Assert.Equal(1, detail.CommentCount);
        Assert.Single(detail.Comments);
    }

    private static IdeaService CreateService(InMemoryIdeaRepository repo)
        => new(
            repo,
            new DeterministicIdeaOrganizerService(),
            new GetIdeasQueryValidator(),
            new CreateIdeaSubmissionRequestValidator(),
            new CreateAgentCandidateRequestValidator(),
            new CreateIdeaCommentRequestValidator());

    private sealed class InMemoryIdeaRepository : IIdeaRepository
    {
        public List<Idea> Ideas { get; } = new();
        public IdeaFilterCriteria? LastCriteria { get; private set; }

        public Task<(IReadOnlyList<Idea> Items, int TotalCount)> GetPagedAsync(
            IdeaFilterCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            LastCriteria = criteria;
            IEnumerable<Idea> query = criteria.SortOrder == IdeaSortOrder.MostLiked
                ? Ideas.OrderByDescending(x => x.LikeCount).ThenByDescending(x => x.CreatedAt)
                : Ideas.OrderByDescending(x => x.CreatedAt);

            IReadOnlyList<Idea> items = query
                .Skip((criteria.Page - 1) * criteria.PageSize)
                .Take(criteria.PageSize)
                .ToList();
            return Task.FromResult((items, Ideas.Count));
        }

        public Task<Idea?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Ideas.FirstOrDefault(x => x.Id == id));

        public Task<Guid?> FindActiveIdByContentHashAsync(string contentHash, CancellationToken cancellationToken = default)
        {
            var id = Ideas
                .Where(x => x.ContentHash == contentHash &&
                            x.CurationStatus != CurationStatus.Duplicate &&
                            x.CurationStatus != CurationStatus.Rejected &&
                            x.CurationStatus != CurationStatus.Archived)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefault();
            return Task.FromResult(id);
        }

        public Task AddIdeaWithTagsAsync(Idea idea, IReadOnlyList<string> tagSlugs, CancellationToken cancellationToken = default)
        {
            foreach (var slug in tagSlugs)
            {
                var tag = new Tag { Slug = slug, Name = slug };
                idea.IdeaTags.Add(new IdeaTag { IdeaId = idea.Id, TagId = tag.Id, Tag = tag });
            }

            Ideas.Add(idea);
            return Task.CompletedTask;
        }

        public Task<int?> IncrementLikeAsync(Guid ideaId, CancellationToken cancellationToken = default)
        {
            var idea = Ideas.FirstOrDefault(x => x.Id == ideaId);
            if (idea is null)
            {
                return Task.FromResult<int?>(null);
            }

            idea.LikeCount += 1;
            return Task.FromResult<int?>(idea.LikeCount);
        }

        public Task<int?> DecrementLikeAsync(Guid ideaId, CancellationToken cancellationToken = default)
        {
            var idea = Ideas.FirstOrDefault(x => x.Id == ideaId);
            if (idea is null)
            {
                return Task.FromResult<int?>(null);
            }

            idea.LikeCount = Math.Max(0, idea.LikeCount - 1);
            return Task.FromResult<int?>(idea.LikeCount);
        }

        public Task<IdeaComment?> AddCommentAsync(IdeaComment comment, CancellationToken cancellationToken = default)
        {
            var idea = Ideas.FirstOrDefault(x => x.Id == comment.IdeaId);
            if (idea is null)
            {
                return Task.FromResult<IdeaComment?>(null);
            }

            idea.Comments.Add(comment);
            return Task.FromResult<IdeaComment?>(comment);
        }
    }
}
