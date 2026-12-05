using Nexus.Infrastructure.Security;

namespace Nexus.UnitTests.Security;

public sealed class SecretHasherTests
{
    private readonly Pbkdf2SecretHasher _hasher = new(iterations: 1_000);

    [Fact]
    public void Verify_AcceptsOriginalSecret()
    {
        var hash = _hasher.Hash("senha da mesa");
        Assert.True(_hasher.Verify("senha da mesa", hash));
    }

    [Fact]
    public void Verify_RejectsWrongSecretAndTamperedHash()
    {
        var hash = _hasher.Hash("senha da mesa");

        Assert.False(_hasher.Verify("Senha da mesa", hash));
        Assert.False(_hasher.Verify("senha da mesa", hash.Replace("pbkdf2", "md5", StringComparison.Ordinal)));
        Assert.False(_hasher.Verify("senha da mesa", "lixo"));
    }

    [Fact]
    public void Hash_UsesRandomSalt()
    {
        Assert.NotEqual(_hasher.Hash("igual"), _hasher.Hash("igual"));
    }
}
