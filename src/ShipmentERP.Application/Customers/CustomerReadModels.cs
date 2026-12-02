using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

public sealed record CustomerListItemDto(Guid Id, string Code, string Name, string Email, string? Phone, string City, bool IsActive);

public sealed record CustomerContactDto(Guid Id, string FullName, string Email, string? Phone, string? JobTitle, bool IsPrimary);

public sealed record CustomerActivityDto(int ShipmentRequests, int Quotations, int SalesOrders, int Shipments, int DeliveredShipments);

public sealed record CustomerDetailsDto(
    Guid Id, string Code, string Name, string Email, string? Phone, string? TaxNumber, AddressDto BillingAddress,
    decimal CreditLimit, int PaymentTermsDays, bool IsActive, DateTime CreatedAtUtc,
    IReadOnlyList<CustomerContactDto> Contacts, CustomerActivityDto Activity);
