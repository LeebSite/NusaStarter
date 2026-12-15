using FluentAssertions;
using NusaStarter.Application.Features.Auth;
using NusaStarter.Domain.Identity;

namespace NusaStarter.Tests.Unit;

// Pemeriksaan assembly manual tanpa package tambahan.
// Tujuannya menjaga arah dependensi Clean Architecture.
public class ArchitectureTests
{
    [Fact]
    public void Domain_ShouldNotDependOnOtherLayers()
    {
        var references = typeof(AppUser).Assembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        references.Should().NotContain("NusaStarter.Application");
        references.Should().NotContain("NusaStarter.Infrastructure");
        references.Should().NotContain("NusaStarter.Api");
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        var references = typeof(LoginCommand).Assembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        references.Should().NotContain("NusaStarter.Infrastructure");
        references.Should().NotContain("NusaStarter.Api");
    }
}
