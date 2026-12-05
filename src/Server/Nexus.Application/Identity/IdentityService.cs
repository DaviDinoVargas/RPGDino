using System.Security.Cryptography;
using FluentValidation;
using Nexus.Application.Abstractions;
using Nexus.Domain;
using Nexus.Domain.Identity;

namespace Nexus.Application.Identity;

public sealed record RegisterIdentityRequest(string DisplayName);

public sealed record AuthenticateIdentityRequest(Guid IdentityId, string Secret);

public sealed record RenameIdentityRequest(string DisplayName);

/// <summary>Credenciais entregues uma única vez ao navegador do jogador.</summary>
public sealed record IdentityCredentials(Guid IdentityId, string DisplayName, string Secret, string AccessToken, DateTimeOffset ExpiresAt);

public sealed record IdentitySession(Guid IdentityId, string DisplayName, bool IsHost, string AccessToken, DateTimeOffset ExpiresAt);

public sealed record IdentityProfile(Guid IdentityId, string DisplayName, bool IsHost);

public sealed class RegisterIdentityValidator : AbstractValidator<RegisterIdentityRequest>
{
    public RegisterIdentityValidator() =>
        RuleFor(r => r.DisplayName).NotEmpty().MaximumLength(PlayerIdentity.DisplayNameMaxLength);
}

public sealed class RenameIdentityValidator : AbstractValidator<RenameIdentityRequest>
{
    public RenameIdentityValidator() =>
        RuleFor(r => r.DisplayName).NotEmpty().MaximumLength(PlayerIdentity.DisplayNameMaxLength);
}

/// <summary>Identidades persistentes sem cadastro externo e sessão do mestre.</summary>
public sealed class IdentityService(
    IIdentityRepository identities,
    IUnitOfWork unitOfWork,
    ISecretHasher hasher,
    ITokenIssuer tokens,
    IValidator<RegisterIdentityRequest> registerValidator,
    IValidator<RenameIdentityRequest> renameValidator,
    TimeProvider clock)
{
    public const string HostDefaultName = "Mestre";

    public async Task<IdentityCredentials> RegisterAsync(RegisterIdentityRequest request, CancellationToken cancellationToken = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);
        var secret = NewSecret();
        var identity = PlayerIdentity.Create(request.DisplayName, hasher.Hash(secret), clock.GetUtcNow());
        identities.Add(identity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = tokens.IssueIdentityToken(identity);
        return new IdentityCredentials(identity.Id.Value, identity.DisplayName, secret, token.Token, token.ExpiresAt);
    }

    public async Task<IdentitySession> AuthenticateAsync(AuthenticateIdentityRequest request, CancellationToken cancellationToken = default)
    {
        var identity = await identities.FindAsync(new IdentityId(request.IdentityId), cancellationToken);
        if (identity is null || identity.IsRevoked || identity.IsHost
            || string.IsNullOrEmpty(request.Secret) || !hasher.Verify(request.Secret, identity.SecretHash))
        {
            throw new AuthenticationFailedException();
        }

        identity.MarkSeen(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToSession(identity);
    }

    /// <summary>
    /// Sessão do mestre. Só deve ser chamada depois de confirmar que a requisição veio
    /// do próprio computador anfitrião (ver HostOnlyRequest na API).
    /// </summary>
    public async Task<IdentitySession> OpenHostSessionAsync(CancellationToken cancellationToken = default)
    {
        var host = await EnsureHostAsync(cancellationToken);
        host.MarkSeen(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToSession(host);
    }

    public async Task<PlayerIdentity> EnsureHostAsync(CancellationToken cancellationToken = default)
    {
        var host = await identities.FindHostAsync(cancellationToken);
        if (host is not null)
        {
            return host;
        }

        // O segredo do mestre nunca sai do servidor: o acesso dele é pelo computador anfitrião.
        host = PlayerIdentity.Create(HostDefaultName, hasher.Hash(NewSecret()), clock.GetUtcNow(), isHost: true);
        identities.Add(host);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return host;
    }

    public async Task<IdentityProfile> GetProfileAsync(Actor actor, CancellationToken cancellationToken = default)
    {
        var identity = await LoadActiveAsync(actor, cancellationToken);
        return new IdentityProfile(identity.Id.Value, identity.DisplayName, identity.IsHost);
    }

    public async Task<IdentityProfile> RenameAsync(Actor actor, RenameIdentityRequest request, CancellationToken cancellationToken = default)
    {
        await renameValidator.ValidateAndThrowAsync(request, cancellationToken);
        var identity = await LoadActiveAsync(actor, cancellationToken);
        identity.Rename(request.DisplayName);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new IdentityProfile(identity.Id.Value, identity.DisplayName, identity.IsHost);
    }

    public async Task<PlayerIdentity> LoadActiveAsync(Actor actor, CancellationToken cancellationToken = default)
    {
        var identity = await identities.FindAsync(actor.Id, cancellationToken);
        if (identity is null || identity.IsRevoked || identity.IsHost != actor.IsHost)
        {
            throw new AuthenticationFailedException("Identidade inexistente ou revogada.");
        }

        return identity;
    }

    private IdentitySession ToSession(PlayerIdentity identity)
    {
        var token = tokens.IssueIdentityToken(identity);
        return new IdentitySession(identity.Id.Value, identity.DisplayName, identity.IsHost, token.Token, token.ExpiresAt);
    }

    private static string NewSecret() => Base64Url(RandomNumberGenerator.GetBytes(32));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
