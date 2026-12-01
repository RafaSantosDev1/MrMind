using System.Text.RegularExpressions;
using IdeaHub.Application.Common.Exceptions;

namespace IdeaHub.Application.Validation;

/// <summary>
/// Contract for explicit synchronous request validators.
/// </summary>
public interface IRequestValidator<in TRequest>
{
    IReadOnlyDictionary<string, string[]> Validate(TRequest request);
}

internal sealed class ValidationErrorsBuilder
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = new List<string>();
            _errors[field] = messages;
        }

        messages.Add(message);
    }

    public IReadOnlyDictionary<string, string[]> Build()
        => _errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
}

internal static partial class ValidationHelpers
{
    public static void EnsureValid<TRequest>(IRequestValidator<TRequest> validator, TRequest request)
    {
        var errors = validator.Validate(request);
        if (errors.Count > 0)
        {
            throw new AppValidationException(errors);
        }
    }

    public static bool IsValidHttpUrl(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsValidLanguageCode(string value)
        => LanguageCodeRegex().IsMatch(value.Trim());

    public static bool IsValidCountryCode(string value)
        => CountryCodeRegex().IsMatch(value.Trim());

    [GeneratedRegex("^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8}){0,2}$", RegexOptions.CultureInvariant)]
    private static partial Regex LanguageCodeRegex();

    [GeneratedRegex("^[a-zA-Z]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex CountryCodeRegex();
}
