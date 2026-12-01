namespace IdeaHub.Application.Common;

/// <summary>
/// Centralized authorization policy names used across API endpoints.
/// </summary>
public static class AuthPolicies
{
    public const string PublicRead = "PublicRead";
    public const string ContributorWrite = "ContributorWrite";
    public const string AgentPipeline = "AgentPipeline";
}
