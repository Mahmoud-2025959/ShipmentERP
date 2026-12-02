using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Procurement;
using ShipmentERP.IntegrationTests.Infrastructure;

namespace ShipmentERP.IntegrationTests.Scenarios;

/// <summary>
/// ERP-15: replacing the carrier provider is a DI change only. A different <see cref="ICarrierGateway"/> is plugged in
/// and the unchanged procurement workflow uses it for carriers without a contract rate.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class CarrierAdapterTests
{
    private const string Reason = "Integration test - second provider";

    private readonly ShipmentErpFactory _factory;

    public CarrierAdapterTests(ShipmentErpFactory factory) => _factory = factory;

    [Fact]
    public async Task A_new_carrier_provider_is_used_without_changing_the_procurement_workflow()
    {
        var workflow = new WorkflowDriver(_factory);
        var customer = await workflow.DemoCustomerAsync();
        var order = await workflow.SellAsync(customer.Id);
        var shipmentId = await workflow.CreateShipmentAsync(order);

        var operations = await workflow.As(DemoUsers.OperationsAgent);
        await operations.PostAsync(ApiPaths.Of(ApiPaths.Shipments, shipmentId, ApiActions.RequireExternalCarrier), new { reason = Reason });

        var procurement = await workflow.As(DemoUsers.ProcurementOfficer);
        var purchaseRequest = await Eventually.GetAsync(async () =>
            (await procurement.GetAsync<PagedResult<PurchaseRequestListItemDto>>(
                ApiPaths.Query(ApiPaths.PurchaseRequests, (QueryParameters.ShipmentId, shipmentId)))).Items.FirstOrDefault(),
            "the purchase request");

        await using var withOtherProvider = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<ICarrierGateway, FixedPriceCarrierGateway>()));
        var procurementOnOtherProvider = await ApiClient.LoginAsync(withOtherProvider, DemoUsers.ProcurementOfficer);
        await procurementOnOtherProvider.PostAsync<RequestCarrierQuotesResult>(
            ApiPaths.Of(ApiPaths.PurchaseRequests, purchaseRequest.Id, ApiActions.RequestQuotes));

        var details = await procurement.GetAsync<PurchaseRequestDetailsDto>(ApiPaths.Of(ApiPaths.PurchaseRequests, purchaseRequest.Id));
        details.Quotations.Should().Contain(q => q.Notes != null && q.Notes.Contains(FixedPriceCarrierGateway.Reference));
    }

    /// <summary>A second provider: one fixed price per carrier, recognisable by its reference.</summary>
    private sealed class FixedPriceCarrierGateway : ICarrierGateway
    {
        public const string Reference = "SECOND-PROVIDER";
        private const decimal Price = 4_321m;
        private const int TransitDays = 2;
        private const int ValidityDays = 7;

        public Task<IReadOnlyList<CarrierRate>> GetRatesAsync(
            CarrierRateRequest request, IReadOnlyCollection<CarrierAccount> carriers, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CarrierRate>>(carriers
                .Select(c => new CarrierRate(c.VendorId, Price, request.Currency, TransitDays, request.PickupDate.AddDays(ValidityDays), Reference))
                .ToList());
    }
}
