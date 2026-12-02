using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Organization;

public sealed record DepartmentDto(Guid Id, string Code, string Name, bool IsActive, int EmployeeCount);

public sealed record EmployeeDto(Guid Id, string EmployeeNumber, string FullName, string Email, string Department, string JobTitle, EmploymentStatus Status);

public sealed record DriverDto(Guid Id, DriverType Type, string Name, string? CarrierName, string LicenseNumber, DateOnly LicenseExpiry, bool IsAvailable);
