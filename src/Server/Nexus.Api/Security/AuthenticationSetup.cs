using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Nexus.Application.Abstractions;
using Nexus.Infrastructure.Security;

namespace Nexus.Api.Security;

internal static class AuthenticationSetup
{
    public const string IdentityRateLimit = "identidade";
    public const string JoinRateLimit = "entrada";

    public static IServiceCollection AddNexusSecurity(this IServiceCollection services)
    {
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<SigningKeyStore>((options, keys) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = NexusClaims.Issuer,
                    ValidAudience = NexusClaims.Issuer,
                    IssuerSigningKey = JwtTokenIssuer.SecurityKey(keys),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = NexusClaims.Name,
                };
                options.Events = new JwtBearerEvents
                {
                    // O SignalR envia o token pela query string ao abrir o WebSocket.
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(NexusClaims.HostPolicy, policy => policy.RequireClaim(NexusClaims.Host, "true"));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(IdentityRateLimit, context => PerAddress(context, permits: 20));
            options.AddPolicy(JoinRateLimit, context => PerAddress(context, permits: 12));
        });

        return services;
    }

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
}
