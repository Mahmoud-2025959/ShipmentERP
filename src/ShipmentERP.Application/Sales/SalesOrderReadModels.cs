using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record SalesOrderDto(
    Guid Id, string Number, Guid QuotationId, string QuotationNumber, Guid CustomerId, string CustomerName,
    AddressDto Origin, AddressDto Destination, CargoDto Cargo, DateOnly RequestedPickupDate,
    string Currency, decimal Subtotal, decimal TaxAmount, decimal Total, SalesOrderStatus Status,
    Guid? ShipmentId, string? ShipmentNumber, DateTime CreatedAtUtc);

/// <summary>The sales order read model, shared by the list and detail queries so both always show the same data.</summary>
internal static class SalesOrderProjection
{
    public static IQueryable<SalesOrderDto> ProjectSalesOrders(this IApplicationDbContext db, IQueryable<SalesOrder> orders) =>
        from o in orders
        join c in db.Customers on o.CustomerId equals c.Id
        join q in db.Quotations on o.QuotationId equals q.Id
        join s in db.Shipments on o.Id equals s.SalesOrderId into shipments
        from s in shipments.DefaultIfEmpty()
        orderby o.CreatedAtUtc descending
        select new SalesOrderDto(
            o.Id, o.Number, o.QuotationId, q.Number, o.CustomerId, c.Name,
            new AddressDto(o.Origin.Line1, o.Origin.City, o.Origin.Country, o.Origin.PostalCode),
            new AddressDto(o.Destination.Line1, o.Destination.City, o.Destination.Country, o.Destination.PostalCode),
            new CargoDto(o.Cargo.Description, o.Cargo.WeightKg, o.Cargo.VolumeCbm, o.Cargo.Pieces),
            o.RequestedPickupDate, o.Currency, o.Subtotal, o.TaxAmount, o.Total, o.Status,
            s != null ? (Guid?)s.Id : null, s != null ? s.Number : null,
            o.CreatedAtUtc);
}
