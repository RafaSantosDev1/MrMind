using IdeaHub.Application.Interfaces;
using IdeaHub.Application.Services;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Tests;

public sealed class DeterministicIdeaOrganizerServiceTests
{
    private readonly DeterministicIdeaOrganizerService _organizer = new();

    [Theory]
    [InlineData("https://example.com/idea?utm_source=twitter&utm_medium=social&fbclid=IwAR123", "https://example.com/idea")]
    [InlineData("https://example.com/idea?utm_campaign=launch&ref=hn&fbclid=xyz", "https://example.com/idea?ref=hn")]
    [InlineData("https://example.com/clean", "https://example.com/clean")]
    public async Task Strips_Utm_And_Fbclid_Parameters_Without_Breaking_Valid_Params(
        string inputUrl,
        string expectedCleanUrl)
    {
        var input = new OrganizeIdeaInput(
            RawContent: "Curated directory of AI tools for small clinics.",
            RawTitle: "AI Clinic Tools",
            DeclaredLanguage: "en",
            ReferenceUrl: inputUrl,
            SuggestedCategory: "Site",
            OriginCountry: "US",
            SourceIdentifier: "test",
            SourceType: SourceType.Human);

        var result = await _organizer.OrganizeAsync(input);

        Assert.Equal(expectedCleanUrl, result.CleanReferenceUrl);
    }

    [Fact]
    public async Task Preserves_OriginalContent_And_Detects_Japanese_And_Spanish()
    {
        const string spanishRaw = "  Directorio de herramientas de inteligencia artificial para clínicas dentales en España.  ";
        const string japaneseRaw = "日本の地方にある空き家を改装し、デジタルノマド向けのワークスペースとして提供する。";

        var spanishResult = await _organizer.OrganizeAsync(new OrganizeIdeaInput(
            RawContent: spanishRaw,
            RawTitle: null,
            DeclaredLanguage: null,
            ReferenceUrl: null,
            SuggestedCategory: null,
            OriginCountry: "es",
            SourceIdentifier: "human-web",
            SourceType: SourceType.Human));

        var japaneseResult = await _organizer.OrganizeAsync(new OrganizeIdeaInput(
            RawContent: japaneseRaw,
            RawTitle: "地方空き家リモートワーク拠点",
            DeclaredLanguage: null,
            ReferenceUrl: null,
            SuggestedCategory: "InternationalAdaptation",
            OriginCountry: "jp",
            SourceIdentifier: "agent-jp",
            SourceType: SourceType.Agent,
            TractionSignals: new[] { "Growing regional subsidy" }));

        Assert.Equal(spanishRaw, spanishResult.OriginalContent);
        Assert.Equal("es", spanishResult.OriginalLanguage);
        Assert.Equal(CurationStatus.PendingReview, spanishResult.Status);
        Assert.Equal(64, spanishResult.ContentHash.Length);

        Assert.Equal(japaneseRaw, japaneseResult.OriginalContent);
        Assert.Equal("ja", japaneseResult.OriginalLanguage);
        Assert.Equal("JP", japaneseResult.OriginCountry);
        Assert.Equal(CurationStatus.PendingReview, japaneseResult.Status);
        Assert.Equal(OpportunityType.InternationalAdaptation, japaneseResult.OpportunityType);
    }

    [Fact]
    public async Task Always_Outputs_PendingReview_Never_Curated()
    {
        var result = await _organizer.OrganizeAsync(new OrganizeIdeaInput(
            RawContent: "YouTube faceless channel analyzing historical architecture.",
            RawTitle: "Architecture Faceless Channel",
            DeclaredLanguage: "en",
            ReferenceUrl: "https://youtube.com/watch?v=123&fbclid=abc",
            SuggestedCategory: "YouTubeNiche",
            OriginCountry: "GB",
            SourceIdentifier: "yt-agent",
            SourceType: SourceType.Agent,
            TractionSignals: new[] { "200k views" }));

        Assert.Equal(CurationStatus.PendingReview, result.Status);
        Assert.NotEqual(CurationStatus.Curated, result.Status);
        Assert.Equal("https://youtube.com/watch?v=123", result.CleanReferenceUrl);
    }

    [Theory]
    [InlineData("Piattaforma B2B per cliniche veterinarie in Italia senza barriere.", "it")]
    [InlineData("Een duurzaam platform voor lokale bouwbedrijven en klanten in Nederland.", "nl")]
    [InlineData("Platforma B2B dla polskich firm budowlanych oraz narzędzia dla klientów.", "pl")]
    [InlineData("Türkiye için küçük işletmelere yönelik yapay zeka destekli pazar çözümü.", "tr")]
    [InlineData("Платформа для пошуку локальних майстрів та ремонту в Україні.", "uk")]
    [InlineData("भारत में छोटे व्यवसायों के लिए स्थानीय सेवा मंच।", "hi")]
    [InlineData("แพลตฟอร์มสำหรับธุรกิจขนาดเล็กในประเทศไทย", "th")]
    [InlineData("Nền tảng dịch vụ hỗ trợ doanh nghiệp nhỏ tại Việt Nam.", "vi")]
    [InlineData("פלטפורמה חדשה לניהול מרפאות וטרינריות בישראל.", "he")]
    [InlineData("Πλατφόρμα εύρεσης τοπικών τεχνιτών στην Ελλάδα.", "el")]
    [InlineData("한국의 소상공인을 위한 맞춤형 구독 플랫폼.", "ko")]
    [InlineData("منصة رقمية لدعم المشاريع الصغيرة في الشرق الأوسط.", "ar")]
    [InlineData("پلتفرم آنلاین برای خدمات محلی و کسب‌وکارهای کوچک.", "fa")]
    public async Task Detects_Wide_Variety_Of_World_Languages_Automatically(string rawContent, string expectedLanguage)
    {
        var result = await _organizer.OrganizeAsync(new OrganizeIdeaInput(
            RawContent: rawContent,
            RawTitle: null,
            DeclaredLanguage: null,
            ReferenceUrl: null,
            SuggestedCategory: null,
            OriginCountry: null,
            SourceIdentifier: "human-web",
            SourceType: SourceType.Human));

        Assert.Equal(expectedLanguage, result.OriginalLanguage);
        Assert.Equal(rawContent, result.OriginalContent);
    }
}
