using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Vendors;

/// <summary>
/// A framework agreement with a vendor: validity, payment terms and agreed service rates per route.
/// Procurement prices carrier quotations from the effective contract before asking the market.
/// </summary>
public sealed class VendorContract : AuditableEntity
{
    private readonly List<VendorServiceRate> _rates = new();

    public string Number { get; private set; } = default!;
    public Guid VendorId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public int PaymentTermsDays { get; private set; }
    public string Currency { get; private set; } = default!;
    public ContractStatus Status { get; private set; }
    public string? TerminationReason { get; private set; }

    public IReadOnlyCollection<VendorServiceRate> Rates => _rates.AsReadOnly();

    private VendorContract() { }

    public static VendorContract Sign(
        string number, Vendor vendor, DateOnly startDate, DateOnly endDate, int paymentTermsDays, string currency)
    {
        if (vendor.Status == VendorStatus.Blocked)
            throw new BusinessRuleException(VendorContractErrors.VendorBlocked);
        if (endDate < startDate)
            throw new BusinessRuleException(VendorContractErrors.InvalidPeriod);

        return new VendorContract
        {
            Number = Guard.NotEmpty(number, VendorContractFields.Number).ToUpperInvariant(),
            VendorId = vendor.Id,
            StartDate = startDate,
            EndDate = endDate,
            PaymentTermsDays = Guard.InRange(paymentTermsDays, MinPaymentTermsDays, MaxPaymentTermsDays, VendorContractFields.PaymentTermsDays),
            Currency = Guard.NotEmpty(currency, VendorContractFields.Currency).ToUpperInvariant(),
            Status = ContractStatus.Active
        };
    }

    public const int MinPaymentTermsDays = 0;
    public const int MaxPaymentTermsDays = 365;

    public VendorServiceRate AddRate(string originCity, string destinationCity, decimal ratePerKg, decimal minimumCharge, int transitDays)
    {
        EnsureActive();
        var rate = new VendorServiceRate(Id, originCity, destinationCity, ratePerKg, minimumCharge, transitDays);
        if (_rates.Any(r => r.Serves(rate.OriginCity, rate.DestinationCity)))
            throw new BusinessRuleException(VendorContractErrors.DuplicateRoute(rate.OriginCity, rate.DestinationCity));

        _rates.Add(rate);
        return rate;
    }

    public bool IsEffectiveOn(DateOnly date) => Status == ContractStatus.Active && date >= StartDate && date <= EndDate;

    /// <summary>The agreed rate for a route, if the contract covers it.</summary>
    public VendorServiceRate? RateFor(string originCity, string destinationCity) =>
        _rates.FirstOrDefault(r => r.Serves(originCity, destinationCity));

    public void Terminate(string reason)
    {
        EnsureActive();
        Status = ContractStatus.Terminated;
        TerminationReason = Guard.NotEmpty(reason, VendorContractFields.TerminationReason);
    }

    private void EnsureActive()
    {
        if (Status != ContractStatus.Active)
            throw new BusinessRuleException(VendorContractErrors.NotActive);
    }
}

/// <summary>Agreed price of one route: rate per kg with a minimum charge per shipment.</summary>
public sealed class VendorServiceRate : Entity
{
    private const int MoneyDecimals = 2;

    public Guid VendorContractId { get; private set; }
    public string OriginCity { get; private set; } = default!;
    public string DestinationCity { get; private set; } = default!;
    public decimal RatePerKg { get; private set; }
    public decimal MinimumCharge { get; private set; }
    public int TransitDays { get; private set; }

    private VendorServiceRate() { }

    internal VendorServiceRate(Guid contractId, string originCity, string destinationCity, decimal ratePerKg, decimal minimumCharge, int transitDays)
    {
        VendorContractId = contractId;
        OriginCity = Guard.NotEmpty(originCity, VendorServiceRateFields.OriginCity);
        DestinationCity = Guard.NotEmpty(destinationCity, VendorServiceRateFields.DestinationCity);
        RatePerKg = Guard.Positive(ratePerKg, VendorServiceRateFields.RatePerKg);
        MinimumCharge = Guard.NotNegative(minimumCharge, VendorServiceRateFields.MinimumCharge);
        TransitDays = (int)Guard.Positive(transitDays, VendorServiceRateFields.TransitDays);
    }

    public bool Serves(string originCity, string destinationCity) =>
        string.Equals(OriginCity, originCity.Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(DestinationCity, destinationCity.Trim(), StringComparison.OrdinalIgnoreCase);

    public decimal PriceFor(decimal weightKg) => Math.Max(Math.Round(RatePerKg * weightKg, MoneyDecimals), MinimumCharge);
}

public static class VendorContractFields
{
    public static readonly TextField Number = TextField.Of<VendorContract>(nameof(VendorContract.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<VendorContract>(nameof(VendorContract.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField TerminationReason = TextField.Of<VendorContract>(nameof(VendorContract.TerminationReason), FieldLengths.Reason);
    public static readonly Field PaymentTermsDays = Field.Of<VendorContract>(nameof(VendorContract.PaymentTermsDays));
}

public static class VendorServiceRateFields
{
    public static readonly TextField OriginCity = TextField.Of<VendorServiceRate>(nameof(VendorServiceRate.OriginCity), FieldLengths.ShortName);
    public static readonly TextField DestinationCity = TextField.Of<VendorServiceRate>(nameof(VendorServiceRate.DestinationCity), FieldLengths.ShortName);
    public static readonly Field RatePerKg = Field.Of<VendorServiceRate>(nameof(VendorServiceRate.RatePerKg));
    public static readonly Field MinimumCharge = Field.Of<VendorServiceRate>(nameof(VendorServiceRate.MinimumCharge));
    public static readonly Field TransitDays = Field.Of<VendorServiceRate>(nameof(VendorServiceRate.TransitDays));
}

public static class VendorContractErrors
{
    public static readonly Error VendorBlocked = Error.For<VendorContract>(nameof(VendorBlocked), "A blocked vendor cannot sign a contract.");

    public static readonly Error InvalidPeriod = Error.For<VendorContract>(nameof(InvalidPeriod), "The end date must not be before the start date.");

    public static readonly Error NotActive = Error.For<VendorContract>(nameof(NotActive), "The contract is no longer active.");

    public static Error DuplicateNumber(string number) => Error.For<VendorContract>(nameof(DuplicateNumber), $"Contract {number} already exists.");

    public static Error DuplicateRoute(string origin, string destination) => Error.For<VendorContract>(
        nameof(DuplicateRoute), $"The contract already has a rate for {origin} → {destination}.");
}
