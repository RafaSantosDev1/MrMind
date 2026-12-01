using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdeaHub.Api.Authentication;
using IdeaHub.Application.Contracts;
using IdeaHub.Domain.Entities;
using IdeaHub.Domain.Enums;
using IdeaHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaHub.Api.Tests;

public sealed class IdeasEndpointsIntegrationTests : IClassFixture<IdeaHubWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IdeaHubWebApplicationFactory _factory;

    public IdeasEndpointsIntegrationTests(IdeaHubWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetIdeas_Returns_Paginated_And_Filtered_Results_With_AsNoTracking()
    {
        await _factory.ResetDatabaseAsync();
        await SeedIdeasAsync();

        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/ideas?page=1&pageSize=2&opportunityType=YouTubeNiche&originalLanguage=es&status=Curated&sourceType=Agent&q=urbanismo");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<IdeaSummaryResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Equal(1, paged.Page);
        Assert.Equal(2, paged.PageSize);
        Assert.Equal(1, paged.TotalCount);
        Assert.Equal(1, paged.TotalPages);
        Assert.False(paged.HasNext);

        var item = Assert.Single(paged.Items);
        Assert.Equal("es", item.OriginalLanguage);
        Assert.Equal("YouTubeNiche", item.OpportunityType);
        Assert.Equal("Curated", item.Status);
        Assert.Equal("Agent", item.SourceType);
        Assert.Contains("urbanism", item.Tags);
    }

    [Fact]
    public async Task GetIdeas_Caps_PageSize_At_50_And_Supports_Category_Alias()
    {
        await _factory.ResetDatabaseAsync();
        await SeedIdeasAsync();

        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/ideas?page=1&pageSize=200&category=Site");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<IdeaSummaryResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Equal(50, paged.PageSize);
        Assert.Equal(1, paged.TotalCount);
        Assert.Equal("Site", paged.Items[0].OpportunityType);
    }

    [Fact]
    public async Task PostSubmission_Accepts_Spanish_And_Japanese_Preserves_OriginalContent_And_Leaves_PendingReview()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var spanishRequest = new CreateIdeaSubmissionRequest(
            RawContent: "Directorio de herramientas de inteligencia artificial para clínicas dentales en España.",
            DeclaredLanguage: null,
            ReferenceUrl: "https://example.com/clinicas?utm_source=x&fbclid=fb123",
            AuthorNotes: "Observado en Madrid");

        var spanishResponse = await client.PostAsJsonAsync("/api/v1/ideas/submissions", spanishRequest);

        Assert.Equal(HttpStatusCode.Created, spanishResponse.StatusCode);
        Assert.NotNull(spanishResponse.Headers.Location);

        var spanishDetail = await spanishResponse.Content.ReadFromJsonAsync<IdeaDetailResponse>(JsonOptions);
        Assert.NotNull(spanishDetail);
        Assert.Equal(spanishRequest.RawContent, spanishDetail.OriginalContent);
        Assert.Equal("es", spanishDetail.OriginalLanguage);
        Assert.Equal("https://example.com/clinicas", spanishDetail.ReferenceUrl);
        Assert.Equal("PendingReview", spanishDetail.Status);
        Assert.Equal("Human", spanishDetail.SourceType);

        var japaneseRequest = new CreateIdeaSubmissionRequest(
            RawContent: "日本の地方にある空き家を改装し、世界中のデジタルノマド向けの滞在型ワークスペースとして提供するビジネスモデル。",
            DeclaredLanguage: null,
            ReferenceUrl: null,
            AuthorNotes: null);

        var japaneseResponse = await client.PostAsJsonAsync("/api/v1/ideas/submissions", japaneseRequest);

        Assert.Equal(HttpStatusCode.Created, japaneseResponse.StatusCode);

        var japaneseDetail = await japaneseResponse.Content.ReadFromJsonAsync<IdeaDetailResponse>(JsonOptions);
        Assert.NotNull(japaneseDetail);
        Assert.Equal(japaneseRequest.RawContent, japaneseDetail.OriginalContent);
        Assert.Equal("ja", japaneseDetail.OriginalLanguage);
        Assert.Equal("PendingReview", japaneseDetail.Status);

        var getResponse = await client.GetAsync($"/api/v1/ideas/{japaneseDetail.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<IdeaDetailResponse>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(japaneseRequest.RawContent, fetched.OriginalContent);
        Assert.Equal(0.00m, fetched.ValidationScore);
    }

    [Fact]
    public async Task PostCandidate_Without_ApiKey_Returns_401_ProblemDetails()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var request = CreateValidCandidateRequest();

        var response = await client.PostAsJsonAsync("/api/v1/ideas/candidates", request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
    }

    [Fact]
    public async Task PostCandidate_With_Invalid_ApiKey_Returns_401_ProblemDetails()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(AgentApiKeyDefaults.HeaderName, "wrong-key");

        var response = await client.PostAsJsonAsync("/api/v1/ideas/candidates", CreateValidCandidateRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PostCandidate_With_Valid_ApiKey_Returns_201_And_Never_Publishes_As_Curated()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(AgentApiKeyDefaults.HeaderName, IdeaHubWebApplicationFactory.TestAgentApiKey);

        var request = CreateValidCandidateRequest();

        var response = await client.PostAsJsonAsync("/api/v1/ideas/candidates", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<IdeaDetailResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("PendingReview", created.Status);
        Assert.NotEqual("Curated", created.Status);
        Assert.Equal("Agent", created.SourceType);
        Assert.Equal(request.RawTitle, created.OriginalTitle);
        Assert.Equal(request.RawDescription, created.OriginalContent);
        Assert.Equal("https://youtube.com/@urbanism-es", created.ReferenceUrl);
        Assert.True(created.ValidationScore > 0m);
    }

    [Fact]
    public async Task Validation_Error_Returns_400_With_ProblemDetails()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var invalidSubmission = new CreateIdeaSubmissionRequest(
            RawContent: "   ",
            DeclaredLanguage: null,
            ReferenceUrl: "invalid-url",
            AuthorNotes: null);

        var response = await client.PostAsJsonAsync("/api/v1/ideas/submissions", invalidSubmission);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.True(problem.Errors.ContainsKey("rawContent"));
        Assert.True(problem.Errors.ContainsKey("referenceUrl"));
    }

    [Fact]
    public async Task Missing_Idea_Id_Returns_404_With_ProblemDetails()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/ideas/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task Cors_Allows_Configured_Localhost_And_Vercel_Origins_And_Blocks_Unknown()
    {
        using var client = _factory.CreateClient();

        using var allowedLocalRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/ideas");
        allowedLocalRequest.Headers.Add("Origin", "http://localhost:4200");
        var allowedLocalResponse = await client.SendAsync(allowedLocalRequest);
        Assert.True(allowedLocalResponse.Headers.TryGetValues("Access-Control-Allow-Origin", out var localValues));
        Assert.Contains("http://localhost:4200", localValues);

        using var allowedVercelRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/ideas");
        allowedVercelRequest.Headers.Add("Origin", "https://mrmind-preview.vercel.app");
        var allowedVercelResponse = await client.SendAsync(allowedVercelRequest);
        Assert.True(allowedVercelResponse.Headers.TryGetValues("Access-Control-Allow-Origin", out var vercelValues));
        Assert.Contains("https://mrmind-preview.vercel.app", vercelValues);

        using var disallowedRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/ideas");
        disallowedRequest.Headers.Add("Origin", "https://evil.example.com");
        var disallowedResponse = await client.SendAsync(disallowedRequest);
        Assert.False(disallowedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Like_And_Comment_Endpoints_Persist_And_Sort_By_MostLiked()
    {
        await _factory.ResetDatabaseAsync();
        await SeedIdeasAsync();

        using var client = _factory.CreateClient();

        var initialList = await client.GetFromJsonAsync<PagedResponse<IdeaSummaryResponse>>("/api/v1/ideas", JsonOptions);
        Assert.NotNull(initialList);
        Assert.Equal(2, initialList.Items.Count);

        var olderIdea = initialList.Items.Single(i => i.OriginalLanguage == "es");
        var newerIdea = initialList.Items.Single(i => i.OriginalLanguage == "pt");

        var like1 = await client.PostAsync($"/api/v1/ideas/{olderIdea.Id}/like", content: null);
        Assert.Equal(HttpStatusCode.OK, like1.StatusCode);
        var likePayload1 = await like1.Content.ReadFromJsonAsync<IdeaLikeResponse>(JsonOptions);
        Assert.Equal(1, likePayload1?.LikeCount);

        var like2 = await client.PostAsync($"/api/v1/ideas/{olderIdea.Id}/like", content: null);
        Assert.Equal(HttpStatusCode.OK, like2.StatusCode);
        var likePayload2 = await like2.Content.ReadFromJsonAsync<IdeaLikeResponse>(JsonOptions);
        Assert.Equal(2, likePayload2?.LikeCount);

        var commentResp = await client.PostAsJsonAsync(
            $"/api/v1/ideas/{olderIdea.Id}/comments",
            new CreateIdeaCommentRequest("Sofia", "Excelente nicho para adaptar em PT!", "pt"));
        Assert.Equal(HttpStatusCode.Created, commentResp.StatusCode);

        var sortedList = await client.GetFromJsonAsync<PagedResponse<IdeaSummaryResponse>>(
            "/api/v1/ideas?sortBy=mostLiked",
            JsonOptions);
        Assert.NotNull(sortedList);
        Assert.Equal(olderIdea.Id, sortedList.Items[0].Id);
        Assert.Equal(2, sortedList.Items[0].LikeCount);
        Assert.Equal(1, sortedList.Items[0].CommentCount);
        Assert.Equal(newerIdea.Id, sortedList.Items[1].Id);
        Assert.Equal(0, sortedList.Items[1].LikeCount);

        var detail = await client.GetFromJsonAsync<IdeaDetailResponse>($"/api/v1/ideas/{olderIdea.Id}", JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(2, detail.LikeCount);
        Assert.Equal(1, detail.CommentCount);
        Assert.Single(detail.Comments);
        Assert.Equal("Sofia", detail.Comments[0].AuthorName);

        var missingLike = await client.PostAsync($"/api/v1/ideas/{Guid.NewGuid()}/like", content: null);
        Assert.Equal(HttpStatusCode.NotFound, missingLike.StatusCode);

        var badComment = await client.PostAsJsonAsync(
            $"/api/v1/ideas/{olderIdea.Id}/comments",
            new CreateIdeaCommentRequest("Sofia", " ", null));
        Assert.Equal(HttpStatusCode.BadRequest, badComment.StatusCode);

        var unlikeResp = await client.DeleteAsync($"/api/v1/ideas/{olderIdea.Id}/like");
        Assert.Equal(HttpStatusCode.OK, unlikeResp.StatusCode);
        var unlikePayload = await unlikeResp.Content.ReadFromJsonAsync<IdeaLikeResponse>(JsonOptions);
        Assert.Equal(1, unlikePayload?.LikeCount);
    }

    [Fact]
    public async Task Responses_Include_Security_Headers_And_Reject_Xss_Payloads()
    {
        await _factory.ResetDatabaseAsync();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/ideas");
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.True(response.Headers.Contains("Content-Security-Policy"));

        var xssResponse = await client.PostAsJsonAsync(
            "/api/v1/ideas/submissions",
            new CreateIdeaSubmissionRequest("<script>alert(1)</script> Plataforma maliciosa", "pt", null, null));

        Assert.Equal(HttpStatusCode.BadRequest, xssResponse.StatusCode);
    }

    [Fact]
    public async Task Write_Endpoints_Enforce_Rate_Limiting_With_429_ProblemDetails()
    {
        await using var limitedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:WritePermitLimit"] = "2"
                });
            });
        });

        using var client = limitedFactory.CreateClient();

        var r1 = await client.PostAsJsonAsync(
            "/api/v1/ideas/submissions",
            new CreateIdeaSubmissionRequest("Primeira ideia válida para testar rate limiting.", "pt", null, null));
        var r2 = await client.PostAsJsonAsync(
            "/api/v1/ideas/submissions",
            new CreateIdeaSubmissionRequest("Segunda ideia válida para testar rate limiting.", "pt", null, null));
        var r3 = await client.PostAsJsonAsync(
            "/api/v1/ideas/submissions",
            new CreateIdeaSubmissionRequest("Terceira ideia deve atingir o limite de taxa.", "pt", null, null));

        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Created, r2.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, r3.StatusCode);

        var problem = await r3.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(429, problem.Status);
    }

    private static CreateAgentCandidateRequest CreateValidCandidateRequest()
        => new(
            RawTitle: "Canal de urbanismo europeo sin rostro",
            RawDescription: "Canal educativo en YouTube explicando movilidad y diseño urbano en Europa.",
            DetectedLanguage: "es",
            SuggestedCategory: "YouTubeNiche",
            OriginCountry: "ES",
            SourceUrl: "https://youtube.com/@urbanism-es?utm_source=agent&fbclid=fb99",
            SourceName: "idea-hunter-yt",
            TractionSignals: new[] { "120k views in 14 days", "High RPM sponsorship interest" },
            AdaptationNotes: "Easy adaptation for Portuguese-speaking markets.");

    private async Task SeedIdeasAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var urbanTag = new Tag { Id = Guid.NewGuid(), Slug = "urbanism", Name = "urbanism" };
        var saasTag = new Tag { Id = Guid.NewGuid(), Slug = "saas", Name = "saas" };
        db.Tags.AddRange(urbanTag, saasTag);

        var esIdea = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = "es",
            OriginalTitle = "Canal sobre urbanismo europeo",
            OriginalContent = "Canal de YouTube explicando urbanismo y trenes europeos.",
            WorkingLanguage = "pt",
            NormalizedTitle = "Canal faceless sobre urbanismo europeu",
            NormalizedSummary = "Canal educativo focado em urbanismo e mobilidade na Europa.",
            OpportunityType = OpportunityType.YouTubeNiche,
            Niche = "urbanism-media",
            OriginCountry = "ES",
            ExternalReferenceUrl = "https://youtube.com/@urbanism-es",
            SourceType = SourceType.Agent,
            SourceIdentifier = "yt-scout",
            PotentialScore = 8.50m,
            ValidationScore = 7.50m,
            CurationStatus = CurationStatus.Curated,
            ContentHash = new string('a', 64),
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            UpdatedAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        };
        esIdea.IdeaTags.Add(new IdeaTag { IdeaId = esIdea.Id, TagId = urbanTag.Id, Tag = urbanTag });

        var ptIdea = new Idea
        {
            Id = Guid.NewGuid(),
            OriginalLanguage = "pt",
            OriginalTitle = "Diretório de micro-SaaS para clínicas",
            OriginalContent = "Diretório curado de software de automação para clínicas dentárias.",
            WorkingLanguage = "pt",
            NormalizedTitle = "Diretório de micro-SaaS para clínicas",
            NormalizedSummary = "Diretório B2B focado em clínicas dentárias.",
            OpportunityType = OpportunityType.Site,
            Niche = "healthtech",
            OriginCountry = "PT",
            ExternalReferenceUrl = "https://example.com/clinics",
            SourceType = SourceType.Human,
            SourceIdentifier = "human-web",
            PotentialScore = 7.25m,
            ValidationScore = 0.00m,
            CurationStatus = CurationStatus.PendingReview,
            ContentHash = new string('b', 64),
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            UpdatedAt = DateTimeOffset.UtcNow.AddMinutes(-1)
        };
        ptIdea.IdeaTags.Add(new IdeaTag { IdeaId = ptIdea.Id, TagId = saasTag.Id, Tag = saasTag });

        db.Ideas.AddRange(esIdea, ptIdea);
        await db.SaveChangesAsync();
    }
}
