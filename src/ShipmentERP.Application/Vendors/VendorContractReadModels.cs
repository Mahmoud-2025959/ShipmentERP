using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Vendors;

public sealed record VendorServiceRateInput(string OriginCity, string DestinationCity, decimal RatePerKg, decimal MinimumCharge, int TransitDays);

public sealed record VendorServiceRateDto(
    Guid Id, string OriginCity, string DestinationCity, decimal RatePerKg, decimal MinimumCharge, int TransitDays);

public sealed record VendorContractDto(
    Guid Id, string Number, Guid VendorId, string VendorName, DateOnly StartDate, DateOnly EndDate, int PaymentTermsDays, string Currency,
    ContractStatus Status, bool IsEffective, string? TerminationReason, IReadOnlyList<VendorServiceRateDto> Rates);
