namespace IdeaHub.Api.Authentication;

/// <summary>
/// Constants for the discovery agent API key authentication scheme.
/// </summary>
public static class AgentApiKeyDefaults
{
    public const string AuthenticationScheme = "AgentApiKey";
    public const string HeaderName = "X-Agent-Api-Key";
    public const string ScopeClaimType = "scope";
    public const string CandidatesScope = "ideas:candidates";
}
