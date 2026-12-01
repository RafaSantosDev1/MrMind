using IdeaHub.Application.Contracts;
using IdeaHub.Application.Validation;

namespace IdeaHub.Application.Tests;

public sealed class ValidatorsTests
{
    private readonly CreateIdeaSubmissionRequestValidator _submissionValidator = new();
    private readonly CreateAgentCandidateRequestValidator _candidateValidator = new();
    private readonly GetIdeasQueryValidator _queryValidator = new();
    private readonly CreateIdeaCommentRequestValidator _commentValidator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    public void SubmissionValidator_Fails_When_RawContent_Is_Empty_Or_Too_Short(string rawContent)
    {
        var request = new CreateIdeaSubmissionRequest(rawContent, null, null, null);

        var errors = _submissionValidator.Validate(request);

        Assert.True(errors.ContainsKey("rawContent"));
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("ftp://example.com/resource")]
    [InlineData("/relative/path")]
    public void SubmissionValidator_Fails_When_ReferenceUrl_Is_Invalid(string referenceUrl)
    {
        var request = new CreateIdeaSubmissionRequest(
            "Directório de ferramentas de IA para clínicas dentárias",
            "pt",
            referenceUrl,
            null);

        var errors = _submissionValidator.Validate(request);

        Assert.True(errors.ContainsKey("referenceUrl"));
    }

    [Fact]
    public void SubmissionValidator_Passes_For_Valid_Japanese_FreeText_Without_DeclaredLanguage()
    {
        var request = new CreateIdeaSubmissionRequest(
            "地方の空き家をリモートワーク拠点に変えるサービス",
            null,
            "https://example.com/ref?utm_source=x",
            "Visto no Japão");

        var errors = _submissionValidator.Validate(request);

        Assert.Empty(errors);
    }

    [Fact]
    public void CandidateValidator_Fails_When_TractionSignals_Is_Empty()
    {
        var request = new CreateAgentCandidateRequest(
            RawTitle: "AI Dental Triage Directory",
            RawDescription: "Curated directory of AI workflow tools for dental clinics.",
            DetectedLanguage: "en",
            SuggestedCategory: "Site",
            OriginCountry: "US",
            SourceUrl: "https://news.ycombinator.com/item?id=123",
            SourceName: "hn-scout",
            TractionSignals: Array.Empty<string>(),
            AdaptationNotes: null);

        var errors = _candidateValidator.Validate(request);

        Assert.True(errors.ContainsKey("tractionSignals"));
    }

    [Fact]
    public void CandidateValidator_Fails_When_SourceUrl_Or_Country_Is_Invalid()
    {
        var request = new CreateAgentCandidateRequest(
            RawTitle: "AI Dental Triage Directory",
            RawDescription: "Curated directory of AI workflow tools for dental clinics.",
            DetectedLanguage: "en",
            SuggestedCategory: "Site",
            OriginCountry: "USA",
            SourceUrl: "invalid-url",
            SourceName: "hn-scout",
            TractionSignals: new[] { "150 upvotes in 24h" },
            AdaptationNotes: null);

        var errors = _candidateValidator.Validate(request);

        Assert.True(errors.ContainsKey("sourceUrl"));
        Assert.True(errors.ContainsKey("originCountry"));
    }

    [Fact]
    public void CandidateValidator_Passes_For_Valid_Payload()
    {
        var request = new CreateAgentCandidateRequest(
            RawTitle: "Faceless European Urbanism Channel",
            RawDescription: "Canal de YouTube sin rostro explicando diseño urbano europeo.",
            DetectedLanguage: "es",
            SuggestedCategory: "YouTubeNiche",
            OriginCountry: "ES",
            SourceUrl: "https://youtube.com/@urbanism-es?utm_source=feed",
            SourceName: "yt-hunter",
            TractionSignals: new[] { "45k views in 7 days" },
            AdaptationNotes: "Adaptable to Portugal and Brazil.");

        var errors = _candidateValidator.Validate(request);

        Assert.Empty(errors);
    }

    [Fact]
    public void QueryValidator_Fails_When_Page_Is_Less_Than_One_Or_Invalid_Status()
    {
        var query = new GetIdeasQuery(Page: 0, PageSize: 20, Status: "InvalidStatus");

        var errors = _queryValidator.Validate(query);

        Assert.True(errors.ContainsKey("page"));
        Assert.True(errors.ContainsKey("status"));
    }

    [Fact]
    public void CommentValidator_Fails_When_Content_Is_Too_Short_And_Passes_For_Valid_Multilingual_Comment()
    {
        var invalid = _commentValidator.Validate(new CreateIdeaCommentRequest("Ana", "a", null));
        Assert.True(invalid.ContainsKey("content"));

        var valid = _commentValidator.Validate(new CreateIdeaCommentRequest(null, "Muy buena idea para España!", "es"));
        Assert.Empty(valid);
    }

    [Fact]
    public void QueryValidator_Rejects_Unknown_SortBy_And_Accepts_MostLiked()
    {
        var invalid = _queryValidator.Validate(new GetIdeasQuery(SortBy: "random"));
        Assert.True(invalid.ContainsKey("sortBy"));

        var valid = _queryValidator.Validate(new GetIdeasQuery(SortBy: "mostLiked"));
        Assert.Empty(valid);
    }

    [Fact]
    public void Validators_Reject_Xss_Script_And_Event_Handlers()
    {
        var badSubmission = _submissionValidator.Validate(
            new CreateIdeaSubmissionRequest("<script>alert('xss')</script> Idea", "pt", null, null));
        Assert.True(badSubmission.ContainsKey("rawContent"));

        var badComment = _commentValidator.Validate(
            new CreateIdeaCommentRequest("Tester", "Hello javascript:alert(1)", null));
        Assert.True(badComment.ContainsKey("content"));
    }
}
