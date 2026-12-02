using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Application.Common.Validation;

namespace ShipmentERP.Application.Sales;

public sealed record ShipmentRequestDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, AddressDto Origin, AddressDto Destination, CargoDto Cargo,
    DateOnly RequestedPickupDate, string? Notes, ShipmentRequestStatus Status, DateTime CreatedAtUtc);
