using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Application.Finance;
using ShipmentERP.Application.Organization;
using ShipmentERP.Application.Procurement;
using ShipmentERP.Application.Sales;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Application.Warehousing;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>
/// Drives the 16-step scenario through the public API, each step as the user of the department that owns it.
/// The scenarios compose these steps; nothing here touches the database directly.
/// </summary>
public sealed class WorkflowDriver
{
    public const string DemoCustomerCode = "C-1001";
    public const string OriginCity = "Cairo";
    public const string DestinationCity = "Alexandria";
    public const string Country = "Egypt";
    public const string CairoWarehouseCode = "WH-CAI";
    public const string Currency = "EGP";
    private const string Sku = "IT-TEST-SKU";
    private const decimal WeightKg = 1_200m;
    private const decimal VolumeCbm = 8m;
    private const int Pieces = 40;
    private const decimal Freight = 10_000m;
    private const decimal Handling = 750m;
    private const decimal TaxRate = 0.14m;
    private const int QuoteValidityDays = 14;
    private const int DeliveryDays = 2;
    private const int VendorPaymentTermsDays = 30;
    private const string Note = "Integration test";
    private const string ReceivedBy = "Rania Farouk";

    private readonly ShipmentErpFactory _factory;

    public WorkflowDriver(ShipmentErpFactory factory) => _factory = factory;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public Task<ApiClient> As(string email) => ApiClient.LoginAsync(_factory, email);

    // ---------- Sales ----------

    public async Task<CustomerListItemDto> DemoCustomerAsync()
    {
        var sales = await As(DemoUsers.SalesAgent);
        var page = await sales.GetAsync<PagedResult<CustomerListItemDto>>(ApiPaths.Query(ApiPaths.Customers, (QueryParameters.Search, DemoCustomerCode)));
        return page.Items.Single(c => c.Code == DemoCustomerCode);
    }

    /// <summary>Steps 1–3: request, quotation, approval by the policy's role, sales order created by the outbox handler.</summary>
    public async Task<SalesOrderDto> SellAsync(Guid customerId)
    {
        var sales = await As(DemoUsers.SalesAgent);

        var request = await sales.PostAsync<CreatedResponse>(ApiPaths.ShipmentRequests, new CreateShipmentRequestCommand(
            customerId, null,
            new AddressDto(Note, OriginCity, Country, null), new AddressDto(Note, DestinationCity, Country, null),
            new CargoDto(Note, WeightKg, VolumeCbm, Pieces), Today, Note));

        var quotation = await sales.PostAsync<CreatedResponse>(ApiPaths.Quotations, new CreateQuotationCommand(
            request.Id, Currency, Today.AddDays(QuoteValidityDays), TaxRate,
            new[] { new QuotationLineInput(ChargeType.Freight, Note, 1, Freight), new QuotationLineInput(ChargeType.Handling, Note, 1, Handling) }));

        var submitted = await sales.PostAsync<SubmitQuotationResult>(ApiPaths.Of(ApiPaths.Quotations, quotation.Id, ApiActions.Submit));
        await ApproveAsync(submitted.ApprovalRequestId, submitted.RequiredRole);

        return await Eventually.GetAsync(async () =>
        {
            var orders = await sales.GetAsync<PagedResult<SalesOrderDto>>(ApiPaths.Query(ApiPaths.SalesOrders, (QueryParameters.CustomerId, customerId), (QueryParameters.PageSize, 100)));
            return orders.Items.FirstOrDefault(o => o.QuotationId == quotation.Id);
        }, "the sales order created from the approved quotation");
    }

    public async Task ApproveAsync(Guid? approvalRequestId, string? requiredRole)
    {
        if (approvalRequestId is null || requiredRole is null)
            return;   // auto-approved: no policy matched
        var approver = await As(DemoUsers.ByRole[requiredRole]);
        await approver.PostAsync(ApiPaths.Of(ApiPaths.Approvals, approvalRequestId.Value, ApiActions.Approve), new { comment = Note });
    }

    // ---------- Operations / Procurement ----------

    public async Task<Guid> CreateShipmentAsync(SalesOrderDto order)
    {
        var operations = await As(DemoUsers.OperationsAgent);
        var created = await operations.PostAsync<CreatedResponse>(ApiPaths.Shipments,
            new CreateShipmentFromSalesOrderCommand(order.Id, Today, Today.AddDays(DeliveryDays)));
        return created.Id;
    }

    /// <summary>Steps 6–8: external carrier needed → purchase request (outbox) → quotes (contract + carrier API) → PO → approval.</summary>
    public async Task<PurchaseOrderDto> BuyCarrierAsync(Guid shipmentId)
    {
        var operations = await As(DemoUsers.OperationsAgent);
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.RequireExternalCarrier), new { reason = Note });

        var procurement = await As(DemoUsers.ProcurementOfficer);
        var purchaseRequest = await Eventually.GetAsync(async () =>
        {
            var page = await procurement.GetAsync<PagedResult<PurchaseRequestListItemDto>>(
                ApiPaths.Query(ApiPaths.PurchaseRequests, (QueryParameters.ShipmentId, shipmentId)));
            return page.Items.FirstOrDefault();
        }, "the purchase request opened for the shipment");

        await procurement.PostAsync<RequestCarrierQuotesResult>(ApiPaths.Of(ApiPaths.PurchaseRequests, purchaseRequest.Id, ApiActions.RequestQuotes));
        var details = await procurement.GetAsync<PurchaseRequestDetailsDto>(ApiPaths.Of(ApiPaths.PurchaseRequests, purchaseRequest.Id));
        var cheapest = details.Quotations.OrderBy(q => q.Amount).First();

        var order = await procurement.PostAsync<CreatedResponse>(
            ApiPaths.Of(ApiPaths.PurchaseRequests, purchaseRequest.Id, ApiActions.SelectQuotation(cheapest.Id)));
        var submitted = await procurement.PostAsync<SubmitPurchaseOrderResult>(ApiPaths.Of(ApiPaths.PurchaseOrders, order.Id, ApiActions.Submit));
        await ApproveAsync(submitted.ApprovalRequestId, submitted.RequiredRole);

        return await Eventually.GetAsync(async () =>
        {
            var po = await procurement.GetAsync<PurchaseOrderDto>(ApiPaths.Of(ApiPaths.PurchaseOrders, order.Id));
            return po.Status == PurchaseOrderStatus.Approved ? po : null;
        }, "the approved purchase order");
    }

    /// <summary>Step 9: assign the ordered carrier and one of its drivers.</summary>
    public async Task AssignCarrierAsync(Guid shipmentId, Guid carrierId)
    {
        var operations = await As(DemoUsers.OperationsAgent);
        var drivers = await operations.GetAsync<IReadOnlyList<DriverDto>>(ApiPaths.Query(ApiPaths.Drivers, (QueryParameters.CarrierVendorId, carrierId)));
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.Assign),
            new { carrierVendorId = carrierId, driverId = drivers.First().Id, vehiclePlate = (string?)null });
    }

    // ---------- Warehouse ----------

    public async Task<WarehouseDto> CairoWarehouseAsync()
    {
        var warehouse = await As(DemoUsers.WarehouseClerk);
        var all = await warehouse.GetAsync<IReadOnlyList<WarehouseDto>>(ApiPaths.Warehouses);
        return all.Single(w => w.Code == CairoWarehouseCode);
    }

    /// <summary>Incoming goods for the customer, then step 10: dispatch them for the shipment.</summary>
    public async Task<Guid> ReceiveAndDispatchAsync(Guid shipmentId, Guid customerId, decimal quantity)
    {
        var warehouse = await As(DemoUsers.WarehouseClerk);
        var cairo = await CairoWarehouseAsync();

        var itemId = await warehouse.PostAsync<Guid>(ApiPaths.Of(ApiPaths.Warehouses, cairo.Id, ApiActions.Receipts),
            new { customerId, sku = Sku, description = Note, volumePerUnitCbm = 0.01m, quantity, reference = Note });
        await warehouse.PostAsync(ApiPaths.Of(ApiPaths.Warehouses, cairo.Id, ApiActions.Dispatches),
            new { shipmentId, lines = new[] { new DispatchLine(itemId, quantity) }, location = OriginCity });
        return itemId;
    }

    // ---------- Transport ----------

    public async Task DeliverAsync(Guid shipmentId)
    {
        var operations = await As(DemoUsers.OperationsAgent);
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.Status), new { status = ShipmentStatus.InTransit, location = OriginCity });
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.Status), new { status = ShipmentStatus.OutForDelivery, location = DestinationCity });
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.Deliver), new { receivedByName = ReceivedBy, location = DestinationCity });
    }

    // ---------- Finance ----------

    public async Task<CustomerInvoiceDto> WaitForInvoiceAsync(Guid shipmentId)
    {
        var finance = await As(DemoUsers.FinanceOfficer);
        return await Eventually.GetAsync(async () =>
        {
            var page = await finance.GetAsync<PagedResult<CustomerInvoiceDto>>(ApiPaths.Query(ApiPaths.CustomerInvoices, (QueryParameters.ShipmentId, shipmentId)));
            return page.Items.FirstOrDefault();
        }, "the customer invoice issued on delivery");
    }

    public async Task PayInvoiceAsync(CustomerInvoiceDto invoice)
    {
        var finance = await As(DemoUsers.FinanceOfficer);
        await finance.PostAsync<CreatedResponse>(ApiPaths.Of(ApiPaths.CustomerInvoices, invoice.Id, ApiActions.Payments),
            new { amount = invoice.Total, currency = invoice.Currency, method = PaymentMethod.BankTransfer, paidOn = Today, reference = Note });
    }

    /// <summary>Step 15: Procurement records the carrier bill, Finance approves (policy) and pays it.</summary>
    public async Task<VendorInvoiceDto> SettleCarrierAsync(PurchaseOrderDto order)
    {
        var procurement = await As(DemoUsers.ProcurementOfficer);
        var received = await procurement.PostAsync<ReceiveVendorInvoiceResult>(ApiPaths.VendorInvoices,
            new ReceiveVendorInvoiceCommand(order.Id, order.Number, order.Amount, Today, Today.AddDays(VendorPaymentTermsDays)));
        await ApproveAsync(received.ApprovalRequestId, received.RequiredRole);

        var finance = await As(DemoUsers.FinanceOfficer);
        var approved = await Eventually.GetAsync(async () =>
        {
            var invoice = await finance.GetAsync<VendorInvoiceDto>(ApiPaths.Of(ApiPaths.VendorInvoices, received.Id));
            return invoice.Status == VendorInvoiceStatus.Approved ? invoice : null;
        }, "the approved vendor invoice");

        await finance.PostAsync<CreatedResponse>(ApiPaths.Of(ApiPaths.VendorInvoices, approved.Id, ApiActions.Payments),
            new { amount = approved.Total, currency = approved.Currency, method = PaymentMethod.BankTransfer, paidOn = Today, reference = Note });
        return approved;
    }

    public async Task<ShipmentProfitabilityDto> ProfitabilityAsync(Guid shipmentId)
    {
        var finance = await As(DemoUsers.FinanceOfficer);
        return await finance.GetAsync<ShipmentProfitabilityDto>(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.Profitability));
    }
}
