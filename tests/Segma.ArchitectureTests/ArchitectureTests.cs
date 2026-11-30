using NetArchTest.Rules;
using Segma.Modules.Directory.Domain;
using Segma.Modules.Engagement.Domain;
using Xunit;

namespace Segma.ArchitectureTests;

/// <summary>Standards §1: these fail the build if a layer or module boundary is crossed.</summary>
public class ArchitectureTests
{
    private static readonly System.Reflection.Assembly Engagement = typeof(WaitlistEntry).Assembly;
    private static readonly System.Reflection.Assembly Directory = typeof(Person).Assembly;

    [Fact]
    public void Domain_does_not_depend_on_EF_or_AspNetCore()
    {
        foreach (var asm in new[] { Engagement, Directory })
        {
            var result = Types.InAssembly(asm)
                .That().ResideInNamespaceEndingWith(".Domain")
                .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
                .GetResult();
            Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
        }
    }

    [Fact]
    public void Engagement_uses_only_Directory_contracts()
    {
        var result = Types.InAssembly(Engagement)
            .ShouldNot().HaveDependencyOnAny(
                "Segma.Modules.Directory.Domain",
                "Segma.Modules.Directory.Infrastructure")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_does_not_depend_on_Endpoints()
    {
        var result = Types.InAssembly(Engagement)
            .That().ResideInNamespace("Segma.Modules.Engagement.Application")
            .ShouldNot().HaveDependencyOn("Segma.Modules.Engagement.Endpoints")
            .GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}
