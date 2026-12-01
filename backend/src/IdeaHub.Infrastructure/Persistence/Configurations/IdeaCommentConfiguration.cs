using IdeaHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdeaHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures table mapping, constraints, and indexes for <see cref="IdeaComment"/>.
/// </summary>
public sealed class IdeaCommentConfiguration : IEntityTypeConfiguration<IdeaComment>
{
    public void Configure(EntityTypeBuilder<IdeaComment> builder)
    {
        builder.ToTable("idea_comments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.IdeaId)
            .HasColumnName("idea_id")
            .IsRequired();

        builder.Property(x => x.AuthorName)
            .HasColumnName("author_name")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.Content)
            .HasColumnName("content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .HasColumnName("language_code")
            .HasMaxLength(10);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasOne(x => x.Idea)
            .WithMany(i => i.Comments)
            .HasForeignKey(x => x.IdeaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.IdeaId, x.CreatedAt })
            .HasDatabaseName("IX_idea_comments_idea_id_created_at");
    }
}
