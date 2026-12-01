using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using IdeaHub.Application.Common;
using IdeaHub.Application.Interfaces;
using IdeaHub.Domain.Enums;

namespace IdeaHub.Application.Services;

/// <summary>
/// Deterministic MVP implementation of <see cref="IIdeaOrganizerService"/> that detects language,
/// removes tracking query parameters, computes a SHA-256 content hash, extracts preliminary tags/niche,
/// and always routes items to <see cref="CurationStatus.PendingReview"/>.
/// </summary>
public sealed partial class DeterministicIdeaOrganizerService : IIdeaOrganizerService
{
    private static readonly string[] SpanishWords =
        ["para", "una", "con", "sobre", "herramientas", "directorio", "negocio", "plataforma", "sin", "trabajo", "clientes", "mercado", "emprendimiento", "como", "entre", "desde"];

    private static readonly string[] PortugueseWords =
        ["uma", "com", "não", "são", "ideia", "negócio", "solução", "ferramentas", "diretório", "automação", "trabalho", "clientes", "mercado", "sobre", "como", "para"];

    private static readonly string[] FrenchWords =
        ["pour", "avec", "une", "chaîne", "idée", "plateforme", "français", "travail", "outils", "marché", "dans", "entre", "sans", "services"];

    private static readonly string[] GermanWords =
        ["für", "und", "mit", "eine", "plattform", "werkzeuge", "arbeit", "markt", "geschäft", "oder", "auf", "durch", "unternehmen"];

    private static readonly string[] ItalianWords =
        ["per", "con", "una", "piattaforma", "strumenti", "lavoro", "mercato", "clienti", "aziende", "senza", "servizi", "nicchia", "idea", "degli", "della"];

    private static readonly string[] DutchWords =
        ["voor", "met", "een", "het", "van", "naar", "werk", "markt", "klanten", "bedrijven", "zonder", "platform", "gereedschap", "oplossing"];

    private static readonly string[] PolishWords =
        ["dla", "oraz", "jest", "przez", "rynek", "praca", "narzędzia", "platforma", "firmy", "klientów", "pomysł", "bez", "usługi"];

    private static readonly string[] RomanianWords =
        ["pentru", "cu", "o", "piață", "muncă", "platformă", "instrumente", "afaceri", "clienți", "fără", "idee", "servicii", "despre"];

    private static readonly string[] TurkishWords =
        ["için", "ve", "ile", "bir", "pazar", "iş", "araçları", "platform", "müşteri", "çözüm", "hizmet", "fikir", "olmadan"];

    private static readonly string[] SwedishWords =
        ["för", "och", "med", "ett", "att", "marknad", "arbete", "verktyg", "plattform", "kunder", "tjänst", "utan", "företag"];

    private static readonly string[] DanishWords =
        ["for", "og", "med", "en", "et", "marked", "arbejde", "værktøjer", "platform", "kunder", "tjeneste", "uden", "virksomhed"];

    private static readonly string[] NorwegianWords =
        ["for", "og", "med", "en", "et", "marked", "arbeid", "verktøy", "plattform", "kunder", "tjeneste", "uten", "bedrift"];

    private static readonly string[] FinnishWords =
        ["ja", "sekä", "että", "työ", "markkina", "työkalut", "alusta", "asiakkaat", "palvelu", "ilman", "yritys", "idea"];

    private static readonly string[] CzechWords =
        ["pro", "a", "nebo", "bez", "trh", "práce", "nástroje", "platforma", "zákazníci", "služba", "nápad", "podnikání"];

    private static readonly string[] HungarianWords =
        ["és", "vagy", "egy", "piac", "munka", "eszközök", "platform", "ügyfelek", "szolgáltatás", "nélkül", "vállalkozás", "ötlet"];

    private static readonly string[] IndonesianWords =
        ["untuk", "dan", "dengan", "yang", "pasar", "kerja", "alat", "platform", "pelanggan", "bisnis", "layanan", "tanpa", "ide"];

    private static readonly string[] MalayWords =
        ["untuk", "dan", "dengan", "yang", "pasaran", "kerja", "alatan", "pelantar", "pelanggan", "perniagaan", "perkhidmatan", "tanpa"];

    private static readonly string[] VietnameseWords =
        ["cho", "và", "với", "một", "thị", "trường", "công", "cụ", "nền", "tảng", "khách", "hàng", "kinh", "doanh"];

    private static readonly string[] CatalanWords =
        ["per", "amb", "una", "mercat", "treball", "eines", "plataforma", "clients", "negoci", "sense", "serveis", "idea"];

    private static readonly string[] CroatianWords =
        ["za", "i", "ili", "bez", "tržište", "posao", "alati", "platforma", "klijenti", "usluga", "ideja", "tvrtke"];

    private static readonly string[] EnglishWords =
        ["the", "and", "for", "with", "platform", "tool", "tools", "market", "workflow", "business", "remote", "directory", "channel", "from", "into"];

    public Task<OrganizedIdeaResult> OrganizeAsync(
        OrganizeIdeaInput input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var originalLanguage = ResolveLanguage(input.DeclaredLanguage, input.RawTitle, input.RawContent);
        var workingLanguage = NormalizeLanguageCode(input.WorkingLanguage) ?? "pt";
        var cleanUrl = CleanTrackingParameters(input.ReferenceUrl);

        var cleanedContent = InputSanitizer.SanitizePlainText(input.RawContent);
        var cleanedTitle = string.IsNullOrWhiteSpace(input.RawTitle)
            ? null
            : InputSanitizer.SanitizePlainText(input.RawTitle);

        var normalizedTitle = BuildNormalizedTitle(cleanedTitle, cleanedContent);
        var normalizedSummary = Truncate(cleanedContent, 2000);
        var opportunityType = ResolveOpportunityType(input.SuggestedCategory, cleanedTitle, cleanedContent);
        var niche = ResolveNiche(cleanedTitle, cleanedContent);
        var originCountry = NormalizeCountryCode(input.OriginCountry);
        var tags = BuildTags(opportunityType, niche, originalLanguage, cleanedTitle, cleanedContent, input.TractionSignals);
        var contentHash = ComputeContentHash(normalizedTitle, cleanedContent);

        var signalCount = input.TractionSignals?.Count(s => !string.IsNullOrWhiteSpace(s)) ?? 0;
        var potentialScore = ComputePotentialScore(cleanUrl, cleanedContent, originCountry, signalCount);
        var validationScore = input.SourceType == SourceType.Agent
            ? Math.Round(Math.Min(10.0m, 3.0m + signalCount * 1.5m), 2)
            : 0.00m;

        var result = new OrganizedIdeaResult(
            OriginalLanguage: originalLanguage,
            OriginalTitle: string.IsNullOrWhiteSpace(input.RawTitle) ? null : input.RawTitle,
            OriginalContent: input.RawContent,
            WorkingLanguage: workingLanguage,
            NormalizedTitle: normalizedTitle,
            NormalizedSummary: normalizedSummary,
            OpportunityType: opportunityType,
            Niche: niche,
            OriginCountry: originCountry,
            CleanReferenceUrl: cleanUrl,
            ContentHash: contentHash,
            PotentialScore: potentialScore,
            ValidationScore: validationScore,
            Status: CurationStatus.PendingReview,
            Tags: tags);

        return Task.FromResult(result);
    }

    internal static string? CleanTrackingParameters(string? rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return null;
        }

        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        var builder = new UriBuilder(uri);
        if (uri.IsDefaultPort)
        {
            builder.Port = -1;
        }

        if (!string.IsNullOrEmpty(uri.Query))
        {
            var querySpan = uri.Query.TrimStart('?');
            var keptPairs = new List<string>();

            foreach (var segment in querySpan.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var eqIndex = segment.IndexOf('=');
                var rawKey = eqIndex >= 0 ? segment[..eqIndex] : segment;
                var decodedKey = Uri.UnescapeDataString(rawKey);

                if (decodedKey.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) ||
                    decodedKey.Equals("fbclid", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                keptPairs.Add(segment);
            }

            builder.Query = keptPairs.Count > 0 ? string.Join("&", keptPairs) : string.Empty;
        }

        return Truncate(builder.Uri.AbsoluteUri, 1000);
    }

    internal static string DetectBasicLanguage(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "en";
        }

        if (HasJapaneseKana(text))
        {
            return "ja";
        }

        if (HasKoreanHangul(text))
        {
            return "ko";
        }

        if (HasCjkIdeographs(text))
        {
            return "zh";
        }

        if (HasCyrillic(text))
        {
            if (text.IndexOfAny(['є', 'Є', 'і', 'І', 'ї', 'Ї', 'ґ', 'Ґ']) >= 0)
            {
                return "uk";
            }

            if (text.IndexOfAny(['ђ', 'Ђ', 'ј', 'Ј', 'љ', 'Љ', 'њ', 'Њ', 'ћ', 'Ћ', 'џ', 'Џ']) >= 0)
            {
                return "sr";
            }

            if (text.IndexOfAny(['ъ', 'Ъ']) >= 0 && text.Contains(" за ", StringComparison.OrdinalIgnoreCase))
            {
                return "bg";
            }

            return "ru";
        }

        if (HasHebrew(text))
        {
            return "he";
        }

        if (HasArabicScript(text))
        {
            if (text.IndexOfAny(['ٹ', 'ڈ', 'ڑ', 'ے', 'ں', 'ہ']) >= 0)
            {
                return "ur";
            }

            if (text.IndexOfAny(['پ', 'چ', 'ژ', 'گ', 'ی', 'ک']) >= 0)
            {
                return "fa";
            }

            return "ar";
        }

        if (HasGreek(text))
        {
            return "el";
        }

        if (HasDevanagari(text))
        {
            return "hi";
        }

        if (HasBengali(text))
        {
            return "bn";
        }

        if (HasTamil(text))
        {
            return "ta";
        }

        if (HasTelugu(text))
        {
            return "te";
        }

        if (HasThai(text))
        {
            return "th";
        }

        if (HasGeorgian(text))
        {
            return "ka";
        }

        if (HasArmenian(text))
        {
            return "hy";
        }

        if (HasEthiopic(text))
        {
            return "am";
        }

        var lower = text.ToLowerInvariant();
        var tokens = WordRegex().Matches(lower).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);

        var scores = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["es"] = CountWordMatches(tokens, SpanishWords)
                + (lower.IndexOfAny(['ñ', '¿', '¡']) >= 0 ? 4 : 0),
            ["pt"] = CountWordMatches(tokens, PortugueseWords)
                + (lower.IndexOfAny(['ã', 'õ']) >= 0 ? 4 : 0),
            ["fr"] = CountWordMatches(tokens, FrenchWords)
                + (lower.Contains('œ') || lower.Contains("çà") || lower.Contains("l'") || lower.Contains("d'") ? 3 : 0),
            ["de"] = CountWordMatches(tokens, GermanWords)
                + (lower.Contains('ß') ? 5 : 0),
            ["it"] = CountWordMatches(tokens, ItalianWords)
                + (lower.Contains("gli ") || lower.Contains("zione") || lower.Contains("perché") ? 3 : 0),
            ["nl"] = CountWordMatches(tokens, DutchWords)
                + (lower.Contains("ij") && tokens.Contains("voor") ? 2 : 0),
            ["pl"] = CountWordMatches(tokens, PolishWords)
                + (lower.IndexOfAny(['ł', 'ą', 'ę', 'ś', 'ć', 'ż', 'ź', 'ń']) >= 0 ? 4 : 0),
            ["ro"] = CountWordMatches(tokens, RomanianWords)
                + (lower.IndexOfAny(['ă', 'ș', 'ț', 'ş', 'ţ']) >= 0 ? 4 : 0),
            ["tr"] = CountWordMatches(tokens, TurkishWords)
                + (lower.IndexOfAny(['ğ', 'ş', 'ı', 'İ']) >= 0 ? 4 : 0),
            ["sv"] = CountWordMatches(tokens, SwedishWords)
                + (lower.Contains('å') && lower.Contains('ä') ? 3 : 0),
            ["da"] = CountWordMatches(tokens, DanishWords)
                + (lower.IndexOfAny(['æ', 'ø']) >= 0 && tokens.Contains("og") ? 3 : 0),
            ["no"] = CountWordMatches(tokens, NorwegianWords)
                + (lower.IndexOfAny(['æ', 'ø']) >= 0 && tokens.Contains("arbeid") ? 3 : 0),
            ["fi"] = CountWordMatches(tokens, FinnishWords)
                + (lower.Contains("ää") || lower.Contains("öö") ? 4 : 0),
            ["cs"] = CountWordMatches(tokens, CzechWords)
                + (lower.IndexOfAny(['ř', 'ě', 'ů', 'č', 'š', 'ž']) >= 0 ? 4 : 0),
            ["hu"] = CountWordMatches(tokens, HungarianWords)
                + (lower.IndexOfAny(['ő', 'ű']) >= 0 ? 5 : 0),
            ["vi"] = CountWordMatches(tokens, VietnameseWords)
                + (lower.IndexOfAny(['đ', 'ơ', 'ư', 'ă', 'ệ', 'ộ', 'ả', 'ạ']) >= 0 ? 5 : 0),
            ["id"] = CountWordMatches(tokens, IndonesianWords),
            ["ms"] = CountWordMatches(tokens, MalayWords),
            ["ca"] = CountWordMatches(tokens, CatalanWords)
                + (lower.Contains("l·l") ? 5 : 0),
            ["hr"] = CountWordMatches(tokens, CroatianWords),
            ["en"] = CountWordMatches(tokens, EnglishWords)
        };

        var best = scores.OrderByDescending(kvp => kvp.Value).First();
        return best.Value > 0 ? best.Key : "en";
    }

    private static string ResolveLanguage(string? declaredLanguage, string? rawTitle, string rawContent)
    {
        var normalizedDeclared = NormalizeLanguageCode(declaredLanguage);
        if (normalizedDeclared is not null)
        {
            return normalizedDeclared;
        }

        var sample = string.IsNullOrWhiteSpace(rawTitle) ? rawContent : $"{rawTitle} {rawContent}";
        return DetectBasicLanguage(sample);
    }

    private static string? NormalizeLanguageCode(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return null;
        }

        return Truncate(language.Trim().ToLowerInvariant(), 10);
    }

    private static string? NormalizeCountryCode(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return null;
        }

        var trimmed = country.Trim().ToUpperInvariant();
        return trimmed.Length == 2 ? trimmed : null;
    }

    private static string BuildNormalizedTitle(string? cleanedTitle, string cleanedContent)
    {
        if (!string.IsNullOrWhiteSpace(cleanedTitle))
        {
            return Truncate(cleanedTitle, 120);
        }

        var firstSentenceEnd = cleanedContent.IndexOfAny(['.', '!', '?', '。', '\n']);
        var candidate = firstSentenceEnd > 8
            ? cleanedContent[..firstSentenceEnd]
            : cleanedContent;

        return Truncate(candidate.Trim(), 120);
    }

    private static OpportunityType ResolveOpportunityType(
        string? suggestedCategory,
        string? cleanedTitle,
        string cleanedContent)
    {
        if (OpportunityTypeParser.TryParse(suggestedCategory, out var parsed))
        {
            return parsed;
        }

        var combined = $"{cleanedTitle} {cleanedContent}".ToLowerInvariant();

        if (ContainsAny(combined, "youtube", "faceless", "channel", "canal", "vídeo", "video"))
        {
            return OpportunityType.YouTubeNiche;
        }

        if (ContainsAny(combined, "international", "adapt", "adaptação", "country", "país", "japan", "japão", "europe", "europa"))
        {
            return OpportunityType.InternationalAdaptation;
        }

        if (ContainsAny(combined, "work model", "freelance", "productized", "agency", "remote work", "trabalho", "agência", "serviço"))
        {
            return OpportunityType.WorkModel;
        }

        if (ContainsAny(combined, "rising", "emerging", "ascensão", "emergente", "trend", "tendência"))
        {
            return OpportunityType.RisingField;
        }

        return OpportunityType.Site;
    }

    private static string ResolveNiche(string? cleanedTitle, string cleanedContent)
    {
        var combined = $"{cleanedTitle} {cleanedContent}".ToLowerInvariant();

        if (ContainsAny(combined, "dental", "clinic", "clínica", "health", "saúde", "medical", "odont"))
        {
            return "healthtech";
        }

        if (ContainsAny(combined, "ai", "ia", "llm", "automation", "automação", "agent"))
        {
            return "ai-automation";
        }

        if (ContainsAny(combined, "youtube", "creator", "newsletter", "podcast", "canal", "content"))
        {
            return "creator-economy";
        }

        if (ContainsAny(combined, "remote", "nomad", "freelance", "work", "trabalho", "remoto"))
        {
            return "remote-work";
        }

        if (ContainsAny(combined, "ecommerce", "shopify", "store", "loja", "marketplace"))
        {
            return "ecommerce";
        }

        if (ContainsAny(combined, "saas", "micro-saas", "directory", "diretório", "directorio", "software"))
        {
            return "micro-saas";
        }

        return "general-opportunity";
    }

    private static IReadOnlyList<string> BuildTags(
        OpportunityType opportunityType,
        string niche,
        string originalLanguage,
        string? cleanedTitle,
        string cleanedContent,
        IReadOnlyList<string>? tractionSignals)
    {
        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void TryAddTag(string rawTag)
        {
            if (tags.Count >= 6)
            {
                return;
            }

            var slug = ToAsciiSlug(rawTag);
            if (slug.Length >= 2 && slug.Length <= 100 && seen.Add(slug))
            {
                tags.Add(slug);
            }
        }

        TryAddTag(opportunityType.ToString());
        TryAddTag(niche);
        TryAddTag($"lang-{originalLanguage}");

        var combined = $"{cleanedTitle} {cleanedContent}".ToLowerInvariant();
        if (ContainsAny(combined, "ai", "ia"))
        {
            TryAddTag("ai");
        }

        if (ContainsAny(combined, "b2b", "saas", "micro-saas"))
        {
            TryAddTag("b2b");
        }

        if (tractionSignals is not null)
        {
            foreach (var signal in tractionSignals)
            {
                if (tags.Count >= 6)
                {
                    break;
                }

                var firstToken = WordRegex().Match(signal.ToLowerInvariant()).Value;
                if (!string.IsNullOrWhiteSpace(firstToken))
                {
                    TryAddTag(firstToken);
                }
            }
        }

        return tags;
    }

    private static decimal ComputePotentialScore(
        string? cleanUrl,
        string cleanedContent,
        string? originCountry,
        int signalCount)
    {
        var score = 5.0m;

        if (!string.IsNullOrWhiteSpace(cleanUrl))
        {
            score += 0.75m;
        }

        if (cleanedContent.Length >= 80)
        {
            score += 1.00m;
        }

        if (!string.IsNullOrWhiteSpace(originCountry))
        {
            score += 0.50m;
        }

        if (signalCount > 0)
        {
            score += Math.Min(2.50m, signalCount * 0.75m);
        }

        return Math.Round(Math.Clamp(score, 0m, 10m), 2);
    }

    private static string ComputeContentHash(string normalizedTitle, string cleanedContent)
    {
        var canonical = $"{normalizedTitle.Trim().ToLowerInvariant()}|{cleanedContent.Trim().ToLowerInvariant()}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string CollapseWhitespace(string value)
        => WhitespaceRegex().Replace(value.Trim(), " ");

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static string ToAsciiSlug(string input)
    {
        var normalized = input.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
            else if (ch is ' ' or '-' or '_')
            {
                if (builder.Length > 0 && builder[^1] != '-')
                {
                    builder.Append('-');
                }
            }
        }

        return builder.ToString().Trim('-');
    }

    private static bool ContainsAny(string text, params string[] terms)
        => terms.Any(t => text.Contains(t, StringComparison.Ordinal));

    private static int CountWordMatches(IReadOnlySet<string> tokens, IEnumerable<string> vocabulary)
        => vocabulary.Count(tokens.Contains);

    private static bool HasJapaneseKana(string text)
        => text.Any(c => (c >= '\u3040' && c <= '\u309F') || (c >= '\u30A0' && c <= '\u30FF'));

    private static bool HasKoreanHangul(string text)
        => text.Any(c => (c >= '\uAC00' && c <= '\uD7AF') || (c >= '\u1100' && c <= '\u11FF'));

    private static bool HasCjkIdeographs(string text)
        => text.Any(c => c >= '\u4E00' && c <= '\u9FFF');

    private static bool HasCyrillic(string text)
        => text.Any(c => c >= '\u0400' && c <= '\u04FF');

    private static bool HasArabicScript(string text)
        => text.Any(c => (c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F'));

    private static bool HasHebrew(string text)
        => text.Any(c => c >= '\u0590' && c <= '\u05FF');

    private static bool HasGreek(string text)
        => text.Any(c => c >= '\u0370' && c <= '\u03FF');

    private static bool HasDevanagari(string text)
        => text.Any(c => c >= '\u0900' && c <= '\u097F');

    private static bool HasBengali(string text)
        => text.Any(c => c >= '\u0980' && c <= '\u09FF');

    private static bool HasTamil(string text)
        => text.Any(c => c >= '\u0B80' && c <= '\u0BFF');

    private static bool HasTelugu(string text)
        => text.Any(c => c >= '\u0C00' && c <= '\u0C7F');

    private static bool HasThai(string text)
        => text.Any(c => c >= '\u0E00' && c <= '\u0E7F');

    private static bool HasGeorgian(string text)
        => text.Any(c => c >= '\u10A0' && c <= '\u10FF');

    private static bool HasArmenian(string text)
        => text.Any(c => c >= '\u0530' && c <= '\u058F');

    private static bool HasEthiopic(string text)
        => text.Any(c => c >= '\u1200' && c <= '\u137F');

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[\p{L}\p{N}_-]+", RegexOptions.CultureInvariant)]
    private static partial Regex WordRegex();
}
