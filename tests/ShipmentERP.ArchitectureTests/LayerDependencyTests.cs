using System.Reflection;
using NetArchTest.Rules;

namespace ShipmentERP.ArchitectureTests;

public class LayerDependencyTests
{
    private const string DomainNs = "ShipmentERP.Domain";
    private const string ApplicationNs = "ShipmentERP.Application";
    private const string InfrastructureNs = "ShipmentERP.Infrastructure";
    private const string ApiNs = "ShipmentERP.API";

    private static readonly System.Reflection.Assembly Domain = typeof(ShipmentERP.Domain.Common.Entity).Assembly;
    private static readonly System.Reflection.Assembly Application = typeof(ShipmentERP.Application.DependencyInjection).Assembly;
    private static readonly System.Reflection.Assembly Infrastructure = typeof(ShipmentERP.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void Domain_does_not_depend_on_other_layers_or_frameworks()
    {
        var result = Types.InAssembly(Domain)
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNs, InfrastructureNs, ApiNs, "Microsoft.EntityFrameworkCore", "MediatR", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(Application)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNs, ApiNs, "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_api()
    {
        var result = Types.InAssembly(Infrastructure)
            .ShouldNot()
            .HaveDependencyOn(ApiNs)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Controllers_do_not_touch_persistence_directly()
    {
        var api = typeof(ShipmentERP.API.Controllers.ApiControllerBase).Assembly;

        var result = Types.InAssembly(api)
            .That().ResideInNamespace("ShipmentERP.API.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "ShipmentERP.Infrastructure.Persistence",
                "ShipmentERP.Application.Common.Interfaces.IApplicationDbContext")
            .GetResult();

        result.IsSuccessful.Should().BeTrue("workflows belong in the Application layer, not in controllers. " + Describe(result));
    }

    [Fact]
    public void Domain_entities_have_no_public_setters()
    {
        var offenders = Domain.GetTypes()
            .Where(t => t.IsClass && t.Namespace?.StartsWith(DomainNs) == true && !typeof(Exception).IsAssignableFrom(t))
            // DeclaredOnly: inherited framework members (e.g. Exception.HelpLink) are not business state;
            // base classes such as Entity are checked on their own because they are Domain types too.
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.SetMethod is { IsPublic: true } && !IsInitOnly(p))
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();

        offenders.Should().BeEmpty("business state must only change through domain methods");
    }

    private static bool IsInitOnly(System.Reflection.PropertyInfo property) =>
        property.SetMethod!.ReturnParameter.GetRequiredCustomModifiers()
            .Any(m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");

    private static string Describe(TestResult result) =>
        result.FailingTypeNames is null ? string.Empty : "Violations: " + string.Join(", ", result.FailingTypeNames);
}
