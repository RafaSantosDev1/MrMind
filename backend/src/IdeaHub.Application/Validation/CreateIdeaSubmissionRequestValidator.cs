using IdeaHub.Application.Common;
using IdeaHub.Application.Contracts;

namespace IdeaHub.Application.Validation;

/// <summary>
/// Validates human free-text multilingual idea submissions.
/// </summary>
public sealed class CreateIdeaSubmissionRequestValidator : IRequestValidator<CreateIdeaSubmissionRequest>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateIdeaSubmissionRequest request)
    {
        var errors = new ValidationErrorsBuilder();

        if (string.IsNullOrWhiteSpace(request.RawContent))
        {
            errors.Add("rawContent", "RawContent is required and cannot be empty.");
        }
        else
        {
            var trimmedLength = request.RawContent.Trim().Length;
            if (trimmedLength < 5)
            {
                errors.Add("rawContent", "RawContent must be at least 5 characters long.");
            }
            else if (trimmedLength > 10_000)
            {
                errors.Add("rawContent", "RawContent cannot exceed 10,000 characters.");
            }
            else if (InputSanitizer.ContainsDangerousMarkup(request.RawContent))
            {
                errors.Add("rawContent", "RawContent cannot contain script or active HTML payloads.");
            }
        }

        if (!string.IsNullOrWhiteSpace(request.DeclaredLanguage))
        {
            var lang = request.DeclaredLanguage.Trim();
            if (lang.Length > 10 || !ValidationHelpers.IsValidLanguageCode(lang))
            {
                errors.Add("declaredLanguage", "DeclaredLanguage must be a valid ISO language tag (e.g. 'pt', 'en', 'es', 'ja').");
            }
        }

        if (!string.IsNullOrWhiteSpace(request.ReferenceUrl))
        {
            var url = request.ReferenceUrl.Trim();
            if (url.Length > 1000)
            {
                errors.Add("referenceUrl", "ReferenceUrl cannot exceed 1000 characters.");
            }
            else if (!ValidationHelpers.IsValidHttpUrl(url))
            {
                errors.Add("referenceUrl", "ReferenceUrl must be a valid absolute HTTP or HTTPS URL.");
            }
        }

        if (request.AuthorNotes is not null)
        {
            if (request.AuthorNotes.Trim().Length > 2000)
            {
                errors.Add("authorNotes", "AuthorNotes cannot exceed 2000 characters.");
            }
            else if (InputSanitizer.ContainsDangerousMarkup(request.AuthorNotes))
            {
                errors.Add("authorNotes", "AuthorNotes cannot contain script or active HTML payloads.");
            }
        }

        return errors.Build();
    }
}
