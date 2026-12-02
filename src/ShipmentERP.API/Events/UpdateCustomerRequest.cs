using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.API.Controllers;

public sealed partial class CustomersController
{
    public sealed record UpdateCustomerRequest(string Name, string Email, string? Phone, AddressDto BillingAddress);
}
