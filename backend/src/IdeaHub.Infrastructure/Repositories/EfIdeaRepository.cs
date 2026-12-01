using IdeaHub.Application.Interfaces;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;
using IdeaHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdeaHub.Infrastructure.Repositories;

/// <summary>
/// Entity Framework Core implementation of <see cref="IIdeaRepository"/> using <c>AsNoTracking()</c> for reads.
/// </summary>
public sealed class EfIdeaRepository : IIdeaRepository
{
    private readonly AppDbContext _dbContext;

    public EfIdeaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(IReadOnlyList<Idea> Items, int TotalCount)> GetPagedAsync(
        IdeaFilterCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Idea> query = _dbContext.Ideas
            .AsNoTracking()
            .Include(x => x.IdeaTags)
            .ThenInclude(it => it.Tag)
            .Include(x => x.Comments);

        if (criteria.OpportunityType.HasValue)
        {
            query = query.Where(x => x.OpportunityType == criteria.OpportunityType.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Niche))
        {
            var nicheLower = criteria.Niche.Trim().ToLowerInvariant();
            query = query.Where(x => x.Niche.ToLower() == nicheLower);
        }

        if (!string.IsNullOrWhiteSpace(criteria.OriginalLanguage))
        {
            var langLower = criteria.OriginalLanguage.Trim().ToLowerInvariant();
            query = query.Where(x => x.OriginalLanguage.ToLower() == langLower);
        }

        if (criteria.Status.HasValue)
        {
            query = query.Where(x => x.CurationStatus == criteria.Status.Value);
        }

        if (criteria.SourceType.HasValue)
        {
            query = query.Where(x => x.SourceType == criteria.SourceType.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchQuery))
        {
            var termLower = criteria.SearchQuery.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.NormalizedTitle.ToLower().Contains(termLower) ||
                x.NormalizedSummary.ToLower().Contains(termLower) ||
                (x.OriginalTitle != null && x.OriginalTitle.ToLower().Contains(termLower)) ||
                x.OriginalContent.ToLower().Contains(termLower) ||
                x.Niche.ToLower().Contains(termLower));
        }

        // EF Core SQLite provider does not support SQL ORDER BY on DateTimeOffset columns.
        if (string.Equals(_dbContext.Database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
        {
            var allMatching = await query.ToListAsync(cancellationToken);
            var ordered = criteria.SortOrder == IdeaSortOrder.MostLiked
                ? allMatching
                    .OrderByDescending(x => x.LikeCount)
                    .ThenByDescending(x => x.CreatedAt)
                    .ThenBy(x => x.Id)
                    .ToList()
                : allMatching
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenBy(x => x.Id)
                    .ToList();

            var paged = ordered
                .Skip((criteria.Page - 1) * criteria.PageSize)
                .Take(criteria.PageSize)
                .ToList();

            return (paged, ordered.Count);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orderedQuery = criteria.SortOrder == IdeaSortOrder.MostLiked
            ? query.OrderByDescending(x => x.LikeCount).ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            : query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id);

        var items = await orderedQuery
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Idea?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ideas
            .AsNoTracking()
            .Include(x => x.IdeaTags)
            .ThenInclude(it => it.Tag)
            .Include(x => x.Translations)
            .Include(x => x.Comments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Guid?> FindActiveIdByContentHashAsync(
        string contentHash,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ideas
            .AsNoTracking()
            .Where(x =>
                x.ContentHash == contentHash &&
                x.CurationStatus != CurationStatus.Duplicate &&
                x.CurationStatus != CurationStatus.Rejected &&
                x.CurationStatus != CurationStatus.Archived)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddIdeaWithTagsAsync(
        Idea idea,
        IReadOnlyList<string> tagSlugs,
        CancellationToken cancellationToken = default)
    {
        var distinctSlugs = tagSlugs
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (distinctSlugs.Count > 0)
        {
            var existingTags = await _dbContext.Tags
                .Where(t => distinctSlugs.Contains(t.Slug))
                .ToDictionaryAsync(t => t.Slug, StringComparer.Ordinal, cancellationToken);

            foreach (var slug in distinctSlugs)
            {
                if (!existingTags.TryGetValue(slug, out var tag))
                {
                    tag = new Tag
                    {
                        Id = Guid.NewGuid(),
                        Slug = slug,
                        Name = slug
                    };
                    _dbContext.Tags.Add(tag);
                }

                idea.IdeaTags.Add(new IdeaTag
                {
                    IdeaId = idea.Id,
                    TagId = tag.Id,
                    Tag = tag
                });
            }
        }

        _dbContext.Ideas.Add(idea);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int?> IncrementLikeAsync(
        Guid ideaId,
        CancellationToken cancellationToken = default)
    {
        var idea = await _dbContext.Ideas.FirstOrDefaultAsync(x => x.Id == ideaId, cancellationToken);
        if (idea is null)
        {
            return null;
        }

        idea.LikeCount += 1;
        idea.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return idea.LikeCount;
    }

    public async Task<int?> DecrementLikeAsync(
        Guid ideaId,
        CancellationToken cancellationToken = default)
    {
        var idea = await _dbContext.Ideas.FirstOrDefaultAsync(x => x.Id == ideaId, cancellationToken);
        if (idea is null)
        {
            return null;
        }

        idea.LikeCount = Math.Max(0, idea.LikeCount - 1);
        idea.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return idea.LikeCount;
    }

    public async Task<IdeaComment?> AddCommentAsync(
        IdeaComment comment,
        CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Ideas
            .AsNoTracking()
            .AnyAsync(x => x.Id == comment.IdeaId, cancellationToken);

        if (!exists)
        {
            return null;
        }

        _dbContext.IdeaComments.Add(comment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return comment;
    }
}
