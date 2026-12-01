using System.Security.Cryptography;
using System.Text;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace IdeaHub.Infrastructure.Persistence;

/// <summary>
/// Seeds sample multilingual ideas on an empty local SQLite database in Development
/// so the UI can be explored immediately with zero external accounts or setup.
/// </summary>
public static class DevelopmentSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Ideas.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        var tagYoutube = new Tag { Id = Guid.NewGuid(), Slug = "youtube-faceless", Name = "youtube-faceless" };
        var tagSecurity = new Tag { Id = Guid.NewGuid(), Slug = "ciberseguranca", Name = "ciberseguranca" };
        var tagB2b = new Tag { Id = Guid.NewGuid(), Slug = "b2b", Name = "b2b" };
        var tagSaas = new Tag { Id = Guid.NewGuid(), Slug = "micro-saas", Name = "micro-saas" };
        var tagRural = new Tag { Id = Guid.NewGuid(), Slug = "adaptacao-internacional", Name = "adaptacao-internacional" };

        dbContext.Tags.AddRange(tagYoutube, tagSecurity, tagB2b, tagSaas, tagRural);

        var idea1 = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = "en",
            OriginalTitle = "Cybersecurity & digital defense visual explainers (faceless)",
            OriginalContent = "Faceless YouTube channels in the US breaking down cyber attacks, data leaks, and digital footprints using screen recordings and terminal animations.",
            WorkingLanguage = "pt",
            NormalizedTitle = "Canais faceless no YouTube sobre cibersegurança e defesa digital",
            NormalizedSummary = "Formato educativo sem mostrar rosto que explica ataques informáticos e fugas de dados com gravações de ecrã e animações de terminal, adaptável a casos lusófonos.",
            OpportunityType = OpportunityType.YouTubeNiche,
            Niche = "creator-economy",
            OriginCountry = "US",
            ExternalReferenceUrl = null,
            SourceType = SourceType.Agent,
            SourceIdentifier = "idea-hunter-discovery",
            PotentialScore = 8.60m,
            ValidationScore = 7.80m,
            LikeCount = 14,
            CurationStatus = CurationStatus.Curated,
            ContentHash = ComputeHash("seed-1"),
            CreatedAt = now.AddHours(-6),
            UpdatedAt = now.AddHours(-6),
            IdeaTags =
            [
                new IdeaTag { Tag = tagYoutube },
                new IdeaTag { Tag = tagSecurity }
            ],
            Comments =
            [
                new IdeaComment
                {
                    AuthorName = "Rafael",
                    Content = "Excelente ângulo para explicar fugas de dados e phishing em português sem precisar de aparecer na câmara.",
                    LanguageCode = "pt",
                    CreatedAt = now.AddHours(-4)
                }
            ]
        };

        var idea2 = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = "es",
            OriginalTitle = "Directorio B2B de IA para clínicas veterinarias",
            OriginalContent = "Un directorio web B2B solo para clínicas veterinarias que busquen herramientas de IA para triaje y recordatorios automáticos.",
            WorkingLanguage = "pt",
            NormalizedTitle = "Diretório B2B de ferramentas de IA para clínicas veterinárias",
            NormalizedSummary = "Plataforma vertical curada que reúne software de IA focado em triagem e agendamentos para medicina veterinária, monetizável por listagens patrocinadas.",
            OpportunityType = OpportunityType.Site,
            Niche = "healthtech",
            OriginCountry = "ES",
            ExternalReferenceUrl = null,
            SourceType = SourceType.Human,
            SourceIdentifier = "local-demo-user",
            PotentialScore = 7.90m,
            ValidationScore = 6.50m,
            LikeCount = 7,
            CurationStatus = CurationStatus.PendingReview,
            ContentHash = ComputeHash("seed-2"),
            CreatedAt = now.AddHours(-3),
            UpdatedAt = now.AddHours(-3),
            IdeaTags =
            [
                new IdeaTag { Tag = tagB2b },
                new IdeaTag { Tag = tagSaas }
            ]
        };

        var idea3 = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = "ja",
            OriginalTitle = "空き家マッチングと移住・リモートワーク支援",
            OriginalContent = "日本の地方自治体向けの空き家マッチングとリノベーション支援プラットフォームをポルトガルやスペインの過疎地域向けにローカライズするアイデア。",
            WorkingLanguage = "pt",
            NormalizedTitle = "Plataforma de habitação devoluta e trabalho remoto rural (modelo Japão → Península Ibérica)",
            NormalizedSummary = "Adaptação internacional do modelo japonês de casas devolutas (akiya), juntando imóveis rurais reabilitáveis, ligação de fibra e guias de apoios locais.",
            OpportunityType = OpportunityType.InternationalAdaptation,
            Niche = "remote-work",
            OriginCountry = "JP",
            ExternalReferenceUrl = null,
            SourceType = SourceType.Human,
            SourceIdentifier = "local-demo-user",
            PotentialScore = 8.40m,
            ValidationScore = 7.10m,
            LikeCount = 21,
            CurationStatus = CurationStatus.Curated,
            ContentHash = ComputeHash("seed-3"),
            CreatedAt = now.AddHours(-1),
            UpdatedAt = now.AddHours(-1),
            IdeaTags =
            [
                new IdeaTag { Tag = tagRural }
            ],
            Comments =
            [
                new IdeaComment
                {
                    AuthorName = "Marta",
                    Content = "Isto fazia todo o sentido para o interior de Portugal e Galiza.",
                    LanguageCode = "pt",
                    CreatedAt = now.AddMinutes(-35)
                }
            ]
        };

        dbContext.Ideas.AddRange(idea1, idea2, idea3);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string ComputeHash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
