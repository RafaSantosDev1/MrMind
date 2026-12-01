using System.Security.Cryptography;
using System.Text;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;
using IdeaHub.Infrastructure;
using IdeaHub.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaHub.Infrastructure.Tests;

public sealed class AppDbContextTests
{
    [Fact]
    public async Task Preserves_OriginalContent_And_OriginalLanguage_Separately_From_Normalized_Fields_Across_Languages()
    {
        await using var connection = await CreateOpenConnectionAsync();

        var japaneseIdea = CreateIdea(
            originalLanguage: "ja",
            originalTitle: "地方空き家を活用したリモートワーク拠点プラットフォーム",
            originalContent: "日本の地方にある空き家を改装し、世界中のデジタルノマド向けの滞在型ワークスペースとして提供するビジネスモデル。",
            workingLanguage: "en",
            normalizedTitle: "Remote Work Hubs in Repurposed Rural Homes",
            normalizedSummary: "Platform converting vacant rural properties in Japan into co-living and remote work hubs for global digital nomads.",
            opportunityType: OpportunityType.InternationalAdaptation,
            niche: "remote-work-real-estate",
            originCountry: "JP",
            sourceType: SourceType.Agent,
            sourceIdentifier: "idea-hunter-jp-01");

        var portugueseIdea = CreateIdea(
            originalLanguage: "pt",
            originalTitle: "Directório de nichos de micro-SaaS para clínicas locais",
            originalContent: "Plataforma curada com fluxos de automação para clínicas dentárias e fisioterapia.",
            workingLanguage: "en",
            normalizedTitle: "Curated Micro-SaaS Automation Directory for Local Clinics",
            normalizedSummary: "Directory offering turnkey workflow automations tailored to dental and physiotherapy clinics.",
            opportunityType: OpportunityType.Site,
            niche: "healthcare-micro-saas",
            originCountry: "PT",
            sourceType: SourceType.Human,
            sourceIdentifier: "user-42");

        await using (var writeContext = CreateContext(connection))
        {
            writeContext.Ideas.AddRange(japaneseIdea, portugueseIdea);
            await writeContext.SaveChangesAsync();
        }

        await using var readContext = CreateContext(connection);
        var loadedJapanese = await readContext.Ideas.SingleAsync(x => x.Id == japaneseIdea.Id);
        var loadedPortuguese = await readContext.Ideas.SingleAsync(x => x.Id == portugueseIdea.Id);

        Assert.Equal("ja", loadedJapanese.OriginalLanguage);
        Assert.Equal("地方空き家を活用したリモートワーク拠点プラットフォーム", loadedJapanese.OriginalTitle);
        Assert.Equal("日本の地方にある空き家を改装し、世界中のデジタルノマド向けの滞在型ワークスペースとして提供するビジネスモデル。", loadedJapanese.OriginalContent);
        Assert.Equal("en", loadedJapanese.WorkingLanguage);
        Assert.Equal("Remote Work Hubs in Repurposed Rural Homes", loadedJapanese.NormalizedTitle);

        Assert.Equal("pt", loadedPortuguese.OriginalLanguage);
        Assert.Equal("Directório de nichos de micro-SaaS para clínicas locais", loadedPortuguese.OriginalTitle);
        Assert.Equal("Plataforma curada com fluxos de automação para clínicas dentárias e fisioterapia.", loadedPortuguese.OriginalContent);
        Assert.Equal("en", loadedPortuguese.WorkingLanguage);
        Assert.Equal("Curated Micro-SaaS Automation Directory for Local Clinics", loadedPortuguese.NormalizedTitle);
    }

    [Fact]
    public async Task ContentHash_Unique_Filter_Blocks_Two_PendingReview_Ideas_With_Same_Hash_But_Allows_Linked_Duplicate()
    {
        await using var connection = await CreateOpenConnectionAsync();

        var sharedHash = ComputeSha256("faceless youtube channel explaining european urbanism");

        var original = CreateIdea(
            originalLanguage: "es",
            originalTitle: "Canal sobre urbanismo europeo",
            originalContent: "Canal de YouTube sin rostro explicando diseño urbano europeo.",
            workingLanguage: "en",
            normalizedTitle: "Faceless European Urbanism YouTube Channel",
            normalizedSummary: "Faceless educational YouTube channel breaking down European transit and urbanism.",
            opportunityType: OpportunityType.YouTubeNiche,
            niche: "urbanism-media",
            originCountry: "ES",
            sourceType: SourceType.Agent,
            sourceIdentifier: "yt-scanner",
            curationStatus: CurationStatus.PendingReview,
            contentHash: sharedHash);

        var conflictingPending = CreateIdea(
            originalLanguage: "en",
            originalTitle: "European urbanism channel",
            originalContent: "Same idea submitted independently.",
            workingLanguage: "en",
            normalizedTitle: "Faceless European Urbanism YouTube Channel",
            normalizedSummary: "Duplicate pending submission.",
            opportunityType: OpportunityType.YouTubeNiche,
            niche: "urbanism-media",
            originCountry: "GB",
            sourceType: SourceType.Human,
            sourceIdentifier: "user-99",
            curationStatus: CurationStatus.PendingReview,
            contentHash: sharedHash);

        await using (var context = CreateContext(connection))
        {
            context.Ideas.Add(original);
            await context.SaveChangesAsync();

            context.Ideas.Add(conflictingPending);
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        var linkedDuplicate = CreateIdea(
            originalLanguage: "fr",
            originalTitle: "Chaîne sur l'urbanisme européen",
            originalContent: "Idée similaire découverte en français.",
            workingLanguage: "en",
            normalizedTitle: "Faceless European Urbanism YouTube Channel",
            normalizedSummary: "Archived/flagged duplicate linked to the canonical idea.",
            opportunityType: OpportunityType.YouTubeNiche,
            niche: "urbanism-media",
            originCountry: "FR",
            sourceType: SourceType.Agent,
            sourceIdentifier: "fr-scout",
            curationStatus: CurationStatus.Duplicate,
            contentHash: sharedHash,
            duplicateOfIdeaId: original.Id);

        await using (var duplicateContext = CreateContext(connection))
        {
            duplicateContext.Ideas.Add(linkedDuplicate);
            await duplicateContext.SaveChangesAsync();
        }

        await using var verifyContext = CreateContext(connection);
        var savedDuplicate = await verifyContext.Ideas.SingleAsync(x => x.Id == linkedDuplicate.Id);
        Assert.Equal(CurationStatus.Duplicate, savedDuplicate.CurationStatus);
        Assert.Equal(original.Id, savedDuplicate.DuplicateOfIdeaId);
    }

    [Fact]
    public async Task Enforces_Unique_IdeaId_LanguageCode_On_IdeaTranslation_And_Restricts_Parent_Delete()
    {
        await using var connection = await CreateOpenConnectionAsync();

        var idea = CreateIdea(
            originalLanguage: "de",
            originalTitle: "KI-gestützte Handwerker-Vermittlung",
            originalContent: "Vermittlungsplattform für spezialisierte Handwerksbetriebe im DACH-Raum.",
            workingLanguage: "en",
            normalizedTitle: "AI-Assisted Skilled Trades Marketplace",
            normalizedSummary: "Marketplace matching specialized tradespeople with commercial renovation projects in DACH.",
            opportunityType: OpportunityType.RisingField,
            niche: "skilled-trades",
            originCountry: "DE",
            sourceType: SourceType.Human,
            sourceIdentifier: "user-07");

        var ptTranslation = new IdeaTranslation
        {
            IdeaId = idea.Id,
            LanguageCode = "pt",
            Title = "Marketplace de Ofícios Especializados com IA",
            Summary = "Plataforma que liga profissionais especializados a obras comerciais na região DACH."
        };

        await using (var setupContext = CreateContext(connection))
        {
            setupContext.Ideas.Add(idea);
            setupContext.IdeaTranslations.Add(ptTranslation);
            await setupContext.SaveChangesAsync();
        }

        // Duplicate (IdeaId, LanguageCode) must be rejected by unique constraint.
        await using (var duplicateTranslationContext = CreateContext(connection))
        {
            duplicateTranslationContext.IdeaTranslations.Add(new IdeaTranslation
            {
                IdeaId = idea.Id,
                LanguageCode = "pt",
                Title = "Outro título em português",
                Summary = "Outro resumo."
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => duplicateTranslationContext.SaveChangesAsync());
        }

        // Deleting parent Idea with existing IdeaTranslation must be blocked (DeleteBehavior.Restrict).
        await using (var deleteContext = CreateContext(connection))
        {
            var ideaStub = new Idea { Id = idea.Id };
            deleteContext.Ideas.Attach(ideaStub);
            deleteContext.Ideas.Remove(ideaStub);

            await Assert.ThrowsAsync<DbUpdateException>(() => deleteContext.SaveChangesAsync());
        }
    }

    [Fact]
    public void AddInfrastructure_Defaults_To_Free_Local_Sqlite_When_ConnectionString_Is_Empty()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ""
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(dbContext.Database.IsSqlite());
    }

    [Fact]
    public void AddInfrastructure_Configures_Npgsql_From_DatabaseUrl_Uri()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgresql://myuser:p%40ss%231@ep-demo.eu-central-1.aws.neon.tech:5432/neondb?sslmode=require"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(dbContext.Database.IsNpgsql());
        var parsed = dbContext.Database.GetConnectionString();
        Assert.NotNull(parsed);
        Assert.Contains("Host=ep-demo.eu-central-1.aws.neon.tech", parsed);
        Assert.Contains("Database=neondb", parsed);
        Assert.Contains("Username=myuser", parsed);
        Assert.Contains("Password=p@ss#1", parsed);
        Assert.Contains("SSL Mode=Require", parsed);
    }

    [Fact]
    public async Task DevelopmentSeeder_Seeds_Sample_Multilingual_Ideas_Idempotently()
    {
        await using var connection = await CreateOpenConnectionAsync();

        await using (var seedContext = CreateContext(connection))
        {
            await DevelopmentSeeder.SeedAsync(seedContext);
            await DevelopmentSeeder.SeedAsync(seedContext);
        }

        await using var verifyContext = CreateContext(connection);
        var count = await verifyContext.Ideas.CountAsync();
        Assert.Equal(3, count);
    }

    private static async Task<SqliteConnection> CreateOpenConnectionAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        return connection;
    }

    private static AppDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        return new AppDbContext(options);
    }

    private static Idea CreateIdea(
        string originalLanguage,
        string? originalTitle,
        string originalContent,
        string workingLanguage,
        string normalizedTitle,
        string normalizedSummary,
        OpportunityType opportunityType,
        string niche,
        string? originCountry,
        SourceType sourceType,
        string? sourceIdentifier,
        CurationStatus curationStatus = CurationStatus.PendingReview,
        string? contentHash = null,
        Guid? duplicateOfIdeaId = null)
    {
        return new Idea
        {
            OriginalLanguage = originalLanguage,
            OriginalTitle = originalTitle,
            OriginalContent = originalContent,
            WorkingLanguage = workingLanguage,
            NormalizedTitle = normalizedTitle,
            NormalizedSummary = normalizedSummary,
            OpportunityType = opportunityType,
            Niche = niche,
            OriginCountry = originCountry,
            ExternalReferenceUrl = "https://example.com/reference",
            SourceType = sourceType,
            SourceIdentifier = sourceIdentifier,
            PotentialScore = 8.50m,
            ValidationScore = 7.25m,
            CurationStatus = curationStatus,
            ContentHash = contentHash ?? ComputeSha256($"{originalLanguage}:{normalizedTitle}:{Guid.NewGuid()}"),
            DuplicateOfIdeaId = duplicateOfIdeaId
        };
    }

    private static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
