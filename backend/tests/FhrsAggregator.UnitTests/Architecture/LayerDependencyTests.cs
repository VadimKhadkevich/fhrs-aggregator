using FhrsAggregator.Application;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.UnitTests.Architecture;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Domain_HasNoExternalOrOuterLayerDependencies()
    {
        var referencedAssemblies = typeof(Establishment).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain(referencedAssemblies, name => name is not null && name.StartsWith("FhrsAggregator.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedAssemblies, name => name is not null && name.StartsWith("MongoDB.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedAssemblies, name => name is not null && name.StartsWith("Microsoft.", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrApi()
    {
        var referencedAssemblies = typeof(DependencyInjection).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.Contains("FhrsAggregator.Domain", referencedAssemblies);
        Assert.DoesNotContain("FhrsAggregator.Infrastructure", referencedAssemblies);
        Assert.DoesNotContain("FhrsAggregator.Api", referencedAssemblies);
        Assert.DoesNotContain(referencedAssemblies, name => name is not null && name.StartsWith("MongoDB.", StringComparison.Ordinal));
    }
}
