using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.UnitTests.Domain;

public class AgreementsAndHrTests
{
    private static readonly AttendancePolicy Policy = new(new TimeOnly(9, 0), GraceMinutes: 15);

    private static Employee NewEmployee() =>
        Employee.Hire("E900", "Mona", "Adel", "mona.adel@nileexpress.test", null, Guid.NewGuid(), Guid.NewGuid(), TestData.Today);

    private static Vendor NewCarrier() =>
        Vendor.Register("V-CAR-99", "Test Carrier", VendorType.Carrier, "ops@carrier.test", null, Address.Create("1 Road", "Cairo", "Egypt"));

    [Fact]
    public void A_check_in_after_the_grace_period_is_late_and_hours_are_counted_at_check_out()
    {
        var employee = NewEmployee();

        var onTime = AttendanceRecord.CheckIn(employee, TestData.Today, TestData.Now, new TimeOnly(9, 10), Policy);
        var late = AttendanceRecord.CheckIn(employee, TestData.Today.AddDays(1), TestData.Now, new TimeOnly(9, 16), Policy);
        onTime.CheckOut(TestData.Now.AddHours(8.5));

        onTime.Status.Should().Be(AttendanceStatus.Present);
        late.Status.Should().Be(AttendanceStatus.Late);
        onTime.WorkedHours.Should().Be(8.5m);
    }

    [Fact]
    public void An_employee_on_leave_cannot_check_in_and_returns_to_active()
    {
        var employee = NewEmployee();
        employee.ChangeStatus(EmploymentStatus.OnLeave);

        var act = () => AttendanceRecord.CheckIn(employee, TestData.Today, TestData.Now, new TimeOnly(9, 0), Policy);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(AttendanceErrors.EmployeeNotActive);
        employee.ChangeStatus(EmploymentStatus.Active);
        employee.Status.Should().Be(EmploymentStatus.Active);
    }

    [Fact]
    public void A_terminated_employee_cannot_change_status_again()
    {
        var employee = NewEmployee();
        employee.ChangeStatus(EmploymentStatus.Terminated);

        var act = () => employee.ChangeStatus(EmploymentStatus.Active);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(EmployeeErrors.Terminated);
    }

    [Fact]
    public void A_check_out_without_check_in_is_rejected()
    {
        var record = AttendanceRecord.RecordAbsence(Guid.NewGuid(), TestData.Today, AttendanceStatus.OnLeave, "Annual leave");

        var act = () => record.CheckOut(TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(AttendanceErrors.NotCheckedIn);
    }

    [Fact]
    public void A_contract_rate_prices_by_weight_with_a_minimum_charge()
    {
        var contract = VendorContract.Sign("vc-test-01", NewCarrier(), TestData.Today.AddDays(-10), TestData.Today.AddDays(300), 30, "egp");
        contract.AddRate("Cairo", "Alexandria", 2.5m, 1_500m, 1);

        var rate = contract.RateFor("cairo", "alexandria");

        contract.Number.Should().Be("VC-TEST-01");
        contract.IsEffectiveOn(TestData.Today).Should().BeTrue();
        rate!.PriceFor(1_000m).Should().Be(2_500m);
        rate.PriceFor(100m).Should().Be(1_500m);
        contract.RateFor("Cairo", "Aswan").Should().BeNull();
    }

    [Fact]
    public void A_route_can_only_be_priced_once_per_contract_and_a_terminated_contract_is_not_effective()
    {
        var contract = VendorContract.Sign("VC-TEST-02", NewCarrier(), TestData.Today, TestData.Today.AddDays(30), 30, "EGP");
        contract.AddRate("Cairo", "Suez", 2.9m, 1_000m, 1);

        var duplicate = () => contract.AddRate("CAIRO", "SUEZ", 3m, 1_000m, 1);
        duplicate.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(VendorContractErrors.DuplicateRoute("CAIRO", "SUEZ"));

        contract.Terminate("Service quality");
        contract.IsEffectiveOn(TestData.Today).Should().BeFalse();
    }

    [Fact]
    public void A_customer_discount_above_the_maximum_is_rejected()
    {
        var customer = Customer.Create("C-9001", "Test Customer", "buyer@test.test", null, Address.Create("1 St", "Cairo", "Egypt"), 100_000m, 30);

        var act = () => CustomerContract.Sign("CC-1", customer, TestData.Today, TestData.Today.AddDays(365), 0.6m, null);

        act.Should().Throw<BusinessRuleException>();
        CustomerContract.Sign("CC-2", customer, TestData.Today, TestData.Today.AddDays(365), 0.05m, null).IsEffectiveOn(TestData.Today).Should().BeTrue();
    }

    [Fact]
    public void Approval_policies_for_the_same_document_type_must_not_overlap()
    {
        var low = ApprovalPolicy.Create("PO below 20K", ApprovableDocumentType.PurchaseOrder, 0m, 20_000m, "OperationsManager");
        var high = ApprovalPolicy.Create("PO 20K and above", ApprovableDocumentType.PurchaseOrder, 20_000m, null, "GeneralManager");
        var clashing = ApprovalPolicy.Create("PO 10K-30K", ApprovableDocumentType.PurchaseOrder, 10_000m, 30_000m, "GeneralManager");
        var otherType = ApprovalPolicy.Create("Quotations", ApprovableDocumentType.Quotation, 0m, null, "SalesManager");

        low.Overlaps(high).Should().BeFalse();
        clashing.Overlaps(low).Should().BeTrue();
        clashing.Overlaps(high).Should().BeTrue();
        otherType.Overlaps(low).Should().BeFalse();
    }
}
