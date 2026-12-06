using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Nexus.Application.Administration;
using Nexus.Application.Campaigns;
using Nexus.Application.Identity;
using Nexus.Application.Rooms;

namespace Nexus.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<IdentityService>();
        services.AddScoped<CampaignService>();
        services.AddScoped<RoomService>();
        services.AddScoped<InviteService>();
        services.AddScoped<AdministrationService>();
        return services;
    }
}
