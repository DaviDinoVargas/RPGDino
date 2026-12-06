using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexus.Application.Abstractions;
using Nexus.Infrastructure.Hosting;
using Nexus.Infrastructure.Network;
using Nexus.Infrastructure.Persistence;
using Nexus.Infrastructure.Security;
using Nexus.Infrastructure.Storage;

namespace Nexus.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, NexusPaths paths)
    {
        paths.EnsureCreated();
        services.AddSingleton(paths);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IHostSettingsStore, HostSettingsStore>();

        services.AddDbContext<NexusDbContext>(options =>
            options.UseSqlite($"Data Source={paths.Database};Foreign Keys=True;Pooling=True"));

        services.AddSingleton<ISecretHasher>(new Pbkdf2SecretHasher());
        services.AddSingleton<SigningKeyStore>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICampaignRepository, CampaignRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IIdentityRepository, IdentityRepository>();
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<IOperationLog, OperationLog>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddSingleton<ICampaignFileStore, CampaignFileStore>();
        services.AddSingleton<INetworkAddressProvider, NetworkAddressProvider>();
        services.AddSingleton<IQrCodeRenderer, QrCodeRenderer>();

        return services;
    }
}
