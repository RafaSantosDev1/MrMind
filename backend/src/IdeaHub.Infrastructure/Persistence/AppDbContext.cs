using IdeaHub.Domain.Entities;
using IdeaHub.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace IdeaHub.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core database context for the IdeaHub multilingual persistence layer.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Idea> Ideas => Set<Idea>();

    public DbSet<IdeaTranslation> IdeaTranslations => Set<IdeaTranslation>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<IdeaTag> IdeaTags => Set<IdeaTag>();

    public DbSet<IdeaComment> IdeaComments => Set<IdeaComment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var isNpgsql = Database.IsNpgsql();

        modelBuilder.ApplyConfiguration(new IdeaConfiguration(isNpgsql));
        modelBuilder.ApplyConfiguration(new IdeaTranslationConfiguration());
        modelBuilder.ApplyConfiguration(new TagConfiguration());
        modelBuilder.ApplyConfiguration(new IdeaTagConfiguration());
        modelBuilder.ApplyConfiguration(new IdeaCommentConfiguration());
    }
}
