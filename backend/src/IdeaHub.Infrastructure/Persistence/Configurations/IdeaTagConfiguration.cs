using IdeaHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdeaHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures the many-to-many join table between <see cref="Idea"/> and <see cref="Tag"/>.
/// </summary>
public sealed class IdeaTagConfiguration : IEntityTypeConfiguration<IdeaTag>
{
    public void Configure(EntityTypeBuilder<IdeaTag> builder)
    {
        builder.ToTable("idea_tags");

        builder.HasKey(x => new { x.IdeaId, x.TagId });

        builder.Property(x => x.IdeaId)
            .HasColumnName("idea_id");

        builder.Property(x => x.TagId)
            .HasColumnName("tag_id");

        builder.HasOne(x => x.Idea)
            .WithMany(x => x.IdeaTags)
            .HasForeignKey(x => x.IdeaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tag)
            .WithMany(x => x.IdeaTags)
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
