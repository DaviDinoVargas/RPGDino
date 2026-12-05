using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Application.Campaigns;
using Nexus.Application.Identity;

namespace Nexus.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IdentityService>();
        services.AddScoped<CampaignService>();
        return services;
    }
}
