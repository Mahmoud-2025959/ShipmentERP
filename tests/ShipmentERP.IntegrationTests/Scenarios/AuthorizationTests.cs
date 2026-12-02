using System.Net;
using ShipmentERP.IntegrationTests.Infrastructure;

namespace ShipmentERP.IntegrationTests.Scenarios;

/// <summary>ERP-11: authorization is enforced by the API, not by the frontend.</summary>
[Collection(ApiCollection.Name)]
public sealed class AuthorizationTests
{
    private const string LoginPath = "api/auth/login";
    private const string WrongPassword = "wrong-password";

    private readonly ShipmentErpFactory _factory;

    public AuthorizationTests(ShipmentErpFactory factory) => _factory = factory;

    [Fact]
    public async Task An_anonymous_caller_is_rejected()
    {
        var response = await ApiClient.Anonymous(_factory).GetRawAsync(ApiPaths.Customers);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_wrong_password_does_not_log_in()
    {
        var response = await ApiClient.Anonymous(_factory).PostRawAsync(LoginPath, new { email = DemoUsers.SalesAgent, password = WrongPassword });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(DemoUsers.SalesAgent, ApiPaths.AuditLogs)]
    [InlineData(DemoUsers.SalesAgent, ApiPaths.CustomerInvoices)]
    [InlineData(DemoUsers.OperationsAgent, ApiPaths.FinanceDashboard)]
    [InlineData(DemoUsers.WarehouseClerk, ApiPaths.ExecutiveDashboard)]
    [InlineData(DemoUsers.HrOfficer, ApiPaths.Shipments)]
    public async Task A_department_cannot_read_another_departments_restricted_data(string user, string path)
    {
        var client = await ApiClient.LoginAsync(_factory, user);

        var response = await client.GetRawAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Only_administration_can_change_approval_policies()
    {
        var manager = await ApiClient.LoginAsync(_factory, DemoUsers.GeneralManager);

        var response = await manager.PostRawAsync(ApiPaths.ApprovalPolicies, new { });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
