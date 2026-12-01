using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace IdeaHub.Api.Authentication;

/// <summary>
/// Authenticates automated discovery agents via the <c>X-Agent-Api-Key</c> request header.
/// </summary>
public sealed class AgentApiKeyAuthenticationHandler : AuthenticationHandler<AgentApiKeyOptions>
{
    private readonly IProblemDetailsService _problemDetailsService;

    public AgentApiKeyAuthenticationHandler(
        IOptionsMonitor<AgentApiKeyOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IProblemDetailsService problemDetailsService)
        : base(options, logger, encoder)
    {
        _problemDetailsService = problemDetailsService;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(AgentApiKeyDefaults.HeaderName, out var headerValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var providedKey = headerValues.ToString().Trim();
        if (string.IsNullOrEmpty(providedKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var configuredKey = Options.ApiKey;
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("Agent API key is not configured."));
        }

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));

        if (!CryptographicOperations.FixedTimeEquals(providedHash, configuredHash))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid agent API key."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "agent-pipeline"),
            new Claim(ClaimTypes.Name, "Discovery Agent"),
            new Claim(AgentApiKeyDefaults.ScopeClaimType, AgentApiKeyDefaults.CandidatesScope)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = $"A valid '{AgentApiKeyDefaults.HeaderName}' header is required to access this endpoint.",
                Instance = Request.Path
            }
        });
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
                Title = "Forbidden",
                Status = StatusCodes.Status403Forbidden,
                Detail = "You do not have permission to perform this action.",
                Instance = Request.Path
            }
        });
    }
}
