using IdeaHub.Application.Contracts;
using IdeaHub.Application.Interfaces;
using IdeaHub.Application.Services;
using IdeaHub.Application.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaHub.Application;

/// <summary>
/// Registers application layer services and validators.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRequestValidator<GetIdeasQuery>, GetIdeasQueryValidator>();
        services.AddScoped<IRequestValidator<CreateIdeaSubmissionRequest>, CreateIdeaSubmissionRequestValidator>();
        services.AddScoped<IRequestValidator<CreateAgentCandidateRequest>, CreateAgentCandidateRequestValidator>();
        services.AddScoped<IRequestValidator<CreateIdeaCommentRequest>, CreateIdeaCommentRequestValidator>();

        services.AddScoped<IIdeaOrganizerService, DeterministicIdeaOrganizerService>();
        services.AddScoped<IIdeaService, IdeaService>();

        return services;
    }
}
