using System.Threading.RateLimiting;
using IdeaHub.Api.Authentication;
using IdeaHub.Api.Authorization;
using IdeaHub.Api.Endpoints;
using IdeaHub.Api.Middleware;
using IdeaHub.Application;
using IdeaHub.Application.Common;
using IdeaHub.Infrastructure;
using IdeaHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var problemDetailsService = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails = new ProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc6585#section-4",
                Title = "Too Many Requests",
                Status = StatusCodes.Status429TooManyRequests,
                Detail = "Rate limit exceeded. Please wait briefly before sending more requests.",
                Instance = context.HttpContext.Request.Path
            }
        });
    };

    var readLimit = builder.Configuration.GetValue<int?>("RateLimiting:ReadPermitLimit") ?? 120;
    var writeLimit = builder.Configuration.GetValue<int?>("RateLimiting:WritePermitLimit") ?? 20;

    options.AddPolicy("read-policy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientPartitionKey(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, readLimit),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("write-policy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientPartitionKey(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, writeLimit),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddCors();
builder.Services
    .AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
    .Configure<IConfiguration>((options, config) =>
    {
        var allowedOrigins = GetAllowedOrigins(config);

        options.AddPolicy("FrontendCors", policy =>
        {
            policy
                .SetIsOriginAllowed(origin => IsOriginAllowed(origin, allowedOrigins))
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
    });

builder.Services
    .AddAuthentication(AgentApiKeyDefaults.AuthenticationScheme)
    .AddScheme<AgentApiKeyOptions, AgentApiKeyAuthenticationHandler>(
        AgentApiKeyDefaults.AuthenticationScheme,
        options => builder.Configuration.GetSection("AgentAuth").Bind(options));

builder.Services.AddAuthorization(options =>
{
    // MVP: public read and human contributor submission policies are explicitly separated
    // so user-level JWT enforcement can be enabled later without changing endpoint contracts.
    options.AddPolicy(AuthPolicies.PublicRead, policy =>
        policy.RequireAssertion(_ => true));

    options.AddPolicy(AuthPolicies.ContributorWrite, policy =>
        policy.RequireAssertion(_ => true));

    options.AddPolicy(AuthPolicies.AgentPipeline, policy =>
        policy
            .AddAuthenticationSchemes(AgentApiKeyDefaults.AuthenticationScheme)
            .RequireAuthenticatedUser()
            .RequireClaim(AgentApiKeyDefaults.ScopeClaimType, AgentApiKeyDefaults.CandidatesScope));
});

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemDetailsAuthorizationResultHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "IdeaHub Multilingual Discovery API",
        Version = "v1",
        Description = "RESTful API for multilingual opportunity discovery, human submissions, and agent ingestion."
    });

    options.AddSecurityDefinition(AgentApiKeyDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Description = $"Discovery agent API key via '{AgentApiKeyDefaults.HeaderName}' header.",
        Name = AgentApiKeyDefaults.HeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = AgentApiKeyDefaults.AuthenticationScheme
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (dbContext.Database.IsSqlite())
    {
        await dbContext.Database.EnsureCreatedAsync();
        await SqliteSchemaHelper.EnsureSchemaUpToDateAsync(dbContext);

        if (app.Environment.IsDevelopment())
        {
            await DevelopmentSeeder.SeedAsync(dbContext);
        }
    }
    else if (dbContext.Database.IsNpgsql())
    {
        var autoMigrate = app.Configuration.GetValue<bool?>("Database:AutoMigrate") ?? true;
        if (autoMigrate)
        {
            await dbContext.Database.MigrateAsync();
        }

        var seedIfEmpty = app.Configuration.GetValue<bool?>("Database:SeedIfEmpty") ?? true;
        if (seedIfEmpty)
        {
            await DevelopmentSeeder.SeedAsync(dbContext);
        }
    }
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var hasHttpsPort = !string.IsNullOrWhiteSpace(app.Configuration["HTTPS_PORT"]) ||
                   !string.IsNullOrWhiteSpace(app.Configuration["ASPNETCORE_HTTPS_PORTS"]);
var isBehindProxyPort = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PORT"));

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing") && hasHttpsPort && !isBehindProxyPort)
{
    app.UseHttpsRedirection();
}

app.UseCors("FrontendCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous()
    .WithTags("Health");

app.MapIdeasEndpoints();

app.Run();

static string GetClientPartitionKey(HttpContext context)
{
    var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
    if (!string.IsNullOrWhiteSpace(forwardedFor))
    {
        var firstIp = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(firstIp))
        {
            return firstIp;
        }
    }

    return context.Connection.RemoteIpAddress?.ToString() ?? "local";
}

static string[] GetAllowedOrigins(IConfiguration config)
{
    var section = config.GetSection("Cors:AllowedOrigins");
    var singleValue = section.Value;
    if (!string.IsNullOrWhiteSpace(singleValue))
    {
        return singleValue
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
    }

    var arrayValues = section.Get<string[]>();
    if (arrayValues is { Length: > 0 })
    {
        return arrayValues
            .SelectMany(value => value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
    }

    return Array.Empty<string>();
}

static bool IsOriginAllowed(string origin, string[] configuredOrigins)
{
    if (string.IsNullOrWhiteSpace(origin) || configuredOrigins.Length == 0)
    {
        return false;
    }

    if (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri))
    {
        return false;
    }

    foreach (var pattern in configuredOrigins)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            continue;
        }

        var trimmed = pattern.Trim().TrimEnd('/');
        if (trimmed.Equals(origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Controlled wildcard support for Vercel preview deployments (e.g., https://*.vercel.app).
        const string wildcardPrefix = "https://*.";
        if (trimmed.StartsWith(wildcardPrefix, StringComparison.OrdinalIgnoreCase) &&
            originUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            var suffix = "." + trimmed[wildcardPrefix.Length..];
            if (originUri.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
    }

    return false;
}

public partial class Program
{
}
