using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.UnitTests.Application;

public class PermissionsTests
{
    [Fact]
    public void Every_role_has_a_permission_bundle()
    {
        Permissions.ByRole.Keys.Should().BeEquivalentTo(Roles.All);
    }

    [Fact]
    public void Role_bundles_only_contain_known_permissions()
    {
        Permissions.ByRole.Values.SelectMany(p => p).Should().OnlyContain(p => Permissions.All.Contains(p));
    }

    [Fact] // ERP-11 (rule level): departments only get what they need
    public void Sales_agents_cannot_see_finance_or_audit_data()
    {
        var sales = Permissions.ByRole[Roles.SalesAgent];

        sales.Should().NotContain(new[] { Permissions.FinanceRead, Permissions.AuditRead, Permissions.ApprovalsDecide });
    }

    [Fact]
    public void Admin_has_every_permission()
    {
        Permissions.ByRole[Roles.Admin].Should().BeEquivalentTo(Permissions.All);
    }
}
