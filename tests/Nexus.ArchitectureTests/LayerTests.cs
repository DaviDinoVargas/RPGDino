using System.Reflection;
using NetArchTest.Rules;

namespace Nexus.ArchitectureTests;

/// <summary>Garante as dependências da Clean Architecture entre as camadas.</summary>
public sealed class LayerTests
{
    private static readonly Assembly SharedKernel = typeof(Nexus.SharedKernel.Guard).Assembly;
    private static readonly Assembly Domain = typeof(Nexus.Domain.CampaignId).Assembly;
    private static readonly Assembly Application = typeof(Nexus.Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(Nexus.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void SharedKernel_DependsOnNoOtherLayer() =>
        AssertNoDependency(SharedKernel, "Nexus.Domain", "Nexus.Application", "Nexus.Infrastructure", "Nexus.Api");

    [Fact]
    public void Domain_DependsOnlyOnSharedKernel() =>
        AssertNoDependency(Domain, "Nexus.Application", "Nexus.Infrastructure", "Nexus.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore");

    [Fact]
    public void Application_DoesNotKnowInfrastructureOrWeb() =>
        AssertNoDependency(Application, "Nexus.Infrastructure", "Nexus.Api", "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Infrastructure_DoesNotDependOnApi() =>
        AssertNoDependency(Infrastructure, "Nexus.Api");

    [Fact]
    public void DomainTypes_ExposeNoPublicSetters()
    {
        var offenders = Domain.GetTypes()
            .Where(t => t.IsClass && !IsRecord(t))
            .SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => $"{p.DeclaringType!.Name}.{p.Name}")
            .ToList();

        Assert.Empty(offenders);
    }

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
        Assert.True(result.IsSuccessful, "Dependências proibidas: " + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
