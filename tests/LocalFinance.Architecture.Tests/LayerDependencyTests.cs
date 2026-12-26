using System.Reflection;

using FluentAssertions;

using NetArchTest.Rules;

using Xunit;

namespace LocalFinance.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = Load("LocalFinance.Domain");
    private static readonly Assembly XCutting = Load("LocalFinance.XCutting");
    private static readonly Assembly ApplicationContracts = Load("LocalFinance.Application.Contracts");
    private static readonly Assembly ApplicationImpl = Load("LocalFinance.Application.Impl");
    private static readonly Assembly Infrastructure = Load("LocalFinance.Infrastructure.Impl");
    private static readonly Assembly PresentationContracts = Load("LocalFinance.Presentation.Contracts");
    private static readonly Assembly WebApi = Load("LocalFinance.Presentation.WebApi");

    [Fact]
    public void Domain_should_not_depend_on_outer_layers()
    {
        AssertNoDependency(Domain, "LocalFinance.Application", "LocalFinance.Infrastructure", "LocalFinance.Presentation");
    }

    [Fact]
    public void Domain_should_not_depend_on_infrastructure_frameworks()
    {
        AssertNoDependency(Domain, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore");
    }

    [Fact]
    public void XCutting_should_not_depend_on_any_local_finance_project()
    {
        AssertNoDependency(XCutting, "LocalFinance.Domain", "LocalFinance.Application", "LocalFinance.Infrastructure", "LocalFinance.Presentation");
    }

    [Fact]
    public void ApplicationContracts_should_not_depend_on_implementation_or_outer_layers()
    {
        AssertNoDependency(ApplicationContracts, "LocalFinance.Application.Impl", "LocalFinance.Infrastructure", "LocalFinance.Presentation");
    }

    [Fact]
    public void ApplicationImpl_should_not_depend_on_infrastructure_or_presentation()
    {
        AssertNoDependency(ApplicationImpl, "LocalFinance.Infrastructure", "LocalFinance.Presentation");
    }

    [Fact]
    public void Infrastructure_should_not_depend_on_presentation()
    {
        AssertNoDependency(Infrastructure, "LocalFinance.Presentation");
    }

    [Fact]
    public void PresentationContracts_should_not_depend_on_infrastructure_or_application_impl()
    {
        AssertNoDependency(PresentationContracts, "LocalFinance.Infrastructure", "LocalFinance.Application.Impl");
    }

    [Fact]
    public void Production_assemblies_should_load()
    {
        Assembly[] assemblies = [Domain, XCutting, ApplicationContracts, ApplicationImpl, Infrastructure, PresentationContracts, WebApi];

        assemblies.Should().HaveCount(7);
        assemblies.Should().OnlyContain(assembly => assembly.GetName().Name!.StartsWith("LocalFinance.", StringComparison.Ordinal));
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbiddenNamespaces)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenNamespaces)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "tipos con dependencias prohibidas: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    private static Assembly Load(string name)
    {
        return Assembly.Load(new AssemblyName(name));
    }
}
