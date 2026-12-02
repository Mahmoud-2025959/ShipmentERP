using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record VendorDto(Guid Id, string Code, string Name, VendorType Type, VendorStatus Status, string Email, string? Phone, string City, string? BlockReason);
