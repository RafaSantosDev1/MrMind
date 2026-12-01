using IdeaHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdeaHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures table mapping, constraints, and indexes for <see cref="IdeaTranslation"/>.
/// </summary>
public sealed class IdeaTranslationConfiguration : IEntityTypeConfiguration<IdeaTranslation>
{
    public void Configure(EntityTypeBuilder<IdeaTranslation> builder)
    {
        builder.ToTable("idea_translations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.IdeaId)
            .HasColumnName("idea_id")
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .HasColumnName("language_code")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.Summary)
            .HasColumnName("summary")
            .HasColumnType("text")
            .IsRequired();

        builder.HasOne(x => x.Idea)
            .WithMany(x => x.Translations)
            .HasForeignKey(x => x.IdeaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.IdeaId, x.LanguageCode })
            .HasDatabaseName("IX_idea_translations_idea_id_language_code")
            .IsUnique();
    }
}
