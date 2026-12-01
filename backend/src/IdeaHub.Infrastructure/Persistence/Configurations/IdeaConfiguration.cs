using IdeaHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdeaHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures table mapping, constraints, and indexes for <see cref="Idea"/>.
/// </summary>
public sealed class IdeaConfiguration : IEntityTypeConfiguration<Idea>
{
    private readonly bool _isNpgsql;

    public IdeaConfiguration(bool isNpgsql = false)
    {
        _isNpgsql = isNpgsql;
    }

    public void Configure(EntityTypeBuilder<Idea> builder)
    {
        builder.ToTable("ideas");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.OriginalLanguage)
            .HasColumnName("original_language")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.OriginalTitle)
            .HasColumnName("original_title")
            .HasMaxLength(300);

        builder.Property(x => x.OriginalContent)
            .HasColumnName("original_content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.WorkingLanguage)
            .HasColumnName("working_language")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.NormalizedTitle)
            .HasColumnName("normalized_title")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.NormalizedSummary)
            .HasColumnName("normalized_summary")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.OpportunityType)
            .HasColumnName("opportunity_type")
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.Niche)
            .HasColumnName("niche")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.OriginCountry)
            .HasColumnName("origin_country")
            .HasMaxLength(2);

        builder.Property(x => x.ExternalReferenceUrl)
            .HasColumnName("external_reference_url")
            .HasMaxLength(1000);

        builder.Property(x => x.SourceType)
            .HasColumnName("source_type")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.SourceIdentifier)
            .HasColumnName("source_identifier")
            .HasMaxLength(120);

        builder.Property(x => x.PotentialScore)
            .HasColumnName("potential_score")
            .HasPrecision(4, 2)
            .IsRequired();

        builder.Property(x => x.ValidationScore)
            .HasColumnName("validation_score")
            .HasPrecision(4, 2)
            .IsRequired();

        builder.Property(x => x.LikeCount)
            .HasColumnName("like_count")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.CurationStatus)
            .HasColumnName("curation_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.ContentHash)
            .HasColumnName("content_hash")
            .HasMaxLength(64)
            .IsFixedLength()
            .IsRequired();

        builder.Property(x => x.DuplicateOfIdeaId)
            .HasColumnName("duplicate_of_idea_id");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasOne(x => x.DuplicateOfIdea)
            .WithMany(x => x.Duplicates)
            .HasForeignKey(x => x.DuplicateOfIdeaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CurationStatus, x.OpportunityType, x.CreatedAt })
            .HasDatabaseName("IX_ideas_curation_status_opportunity_type_created_at");

        builder.HasIndex(x => new { x.LikeCount, x.CreatedAt })
            .HasDatabaseName("IX_ideas_like_count_created_at");

        builder.HasIndex(x => x.OriginalLanguage)
            .HasDatabaseName("IX_ideas_original_language");

        builder.HasIndex(x => x.Niche)
            .HasDatabaseName("IX_ideas_niche");

        builder.HasIndex(x => x.ContentHash)
            .HasDatabaseName("IX_ideas_content_hash")
            .IsUnique()
            .HasFilter("curation_status NOT IN ('Duplicate', 'Rejected', 'Archived')");

        // Full-text GIN index is PostgreSQL-specific; skip when running against SQLite in tests.
        if (_isNpgsql)
        {
            builder.HasIndex(x => new { x.NormalizedTitle, x.NormalizedSummary })
                .HasDatabaseName("IX_ideas_normalized_search_gin")
                .HasMethod("gin")
                .IsTsVectorExpressionIndex("simple");
        }
    }
}
