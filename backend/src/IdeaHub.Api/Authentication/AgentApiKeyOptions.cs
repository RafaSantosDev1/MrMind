using Microsoft.AspNetCore.Authentication;

namespace IdeaHub.Api.Authentication;

/// <summary>
/// Configuration options for <see cref="AgentApiKeyAuthenticationHandler"/>.
/// </summary>
public sealed class AgentApiKeyOptions : AuthenticationSchemeOptions
{
    public string ApiKey { get; set; } = string.Empty;
}
