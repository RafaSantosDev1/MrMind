using IdeaHub.Application.Common;
using IdeaHub.Application.Contracts;

namespace IdeaHub.Application.Validation;

/// <summary>
/// Validates user comments submitted on an idea.
/// </summary>
public sealed class CreateIdeaCommentRequestValidator : IRequestValidator<CreateIdeaCommentRequest>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateIdeaCommentRequest request)
    {
        var errors = new ValidationErrorsBuilder();

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            errors.Add("content", "Comment content is required.");
        }
        else
        {
            var trimmedLength = request.Content.Trim().Length;
            if (trimmedLength < 2)
            {
                errors.Add("content", "Comment content must be at least 2 characters long.");
            }
            else if (trimmedLength > 2000)
            {
                errors.Add("content", "Comment content cannot exceed 2000 characters.");
            }
            else if (InputSanitizer.ContainsDangerousMarkup(request.Content))
            {
                errors.Add("content", "Comment content cannot contain script or active HTML payloads.");
            }
        }

        if (request.AuthorName is not null)
        {
            if (request.AuthorName.Trim().Length > 80)
            {
                errors.Add("authorName", "AuthorName cannot exceed 80 characters.");
            }
            else if (InputSanitizer.ContainsDangerousMarkup(request.AuthorName))
            {
                errors.Add("authorName", "AuthorName cannot contain script or active HTML payloads.");
            }
        }

        if (!string.IsNullOrWhiteSpace(request.LanguageCode))
        {
            var lang = request.LanguageCode.Trim();
            if (lang.Length > 10 || !ValidationHelpers.IsValidLanguageCode(lang))
            {
                errors.Add("languageCode", "LanguageCode must be a valid ISO language tag.");
            }
        }

        return errors.Build();
    }
}
