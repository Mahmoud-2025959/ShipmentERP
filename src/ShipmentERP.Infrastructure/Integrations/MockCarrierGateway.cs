using System.Globalization;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Procurement;

namespace ShipmentERP.Infrastructure.Integrations;

/// <summary>
/// Mock carrier rate API with the same contract as a real one. Prices are deterministic (base fare + weight + volume,
/// with a stable per-carrier variation), so demos and tests always produce the same quotations.
/// A real adapter (e.g. a carrier's REST API) implements <see cref="ICarrierGateway"/> the same way.
/// </summary>
internal sealed class MockCarrierGateway : ICarrierGateway
{
    private const decimal BaseFare = 2_500m;
    private const decimal PricePerKg = 2.5m;
    private const decimal PricePerCbm = 120m;
    private const int VariationSteps = 10;
    private const decimal VariationPerStep = 0.03m;
    private const int MinTransitDays = 1;
    private const int TransitDaySpread = 3;
    private const int QuoteValidityDays = 7;
    private const int AmountDecimals = 2;
    private const string ReferencePrefix = "MOCK";
    private const string ReferenceSeparator = "-";
    private const string HashFormat = "X8";

    // FNV-1a: a stable hash (string.GetHashCode changes between processes).
    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    private readonly TimeProvider _timeProvider;

    public MockCarrierGateway(TimeProvider timeProvider) => _timeProvider = timeProvider;

    public Task<IReadOnlyList<CarrierRate>> GetRatesAsync(
        CarrierRateRequest request, IReadOnlyCollection<CarrierAccount> carriers, CancellationToken cancellationToken)
    {
        var validUntil = _timeProvider.UtcToday().AddDays(QuoteValidityDays);
        var basePrice = BaseFare + request.WeightKg * PricePerKg + request.VolumeCbm * PricePerCbm;

        IReadOnlyList<CarrierRate> rates = carriers
            .Select(carrier =>
            {
                var hash = StableHash(string.Join(ReferenceSeparator, carrier.VendorCode, request.OriginCity, request.DestinationCity));
                var factor = decimal.One + (hash % VariationSteps) * VariationPerStep;
                var amount = Math.Round(basePrice * factor, AmountDecimals, MidpointRounding.AwayFromZero);
                var transitDays = MinTransitDays + (int)(hash % TransitDaySpread);
                var reference = string.Join(ReferenceSeparator, ReferencePrefix, carrier.VendorCode,
                    hash.ToString(HashFormat, CultureInfo.InvariantCulture));
                return new CarrierRate(carrier.VendorId, amount, request.Currency, transitDays, validUntil, reference);
            })
            .ToList();

        return Task.FromResult(rates);
    }

    private static uint StableHash(string text)
    {
        var hash = FnvOffsetBasis;
        foreach (var c in text.ToUpperInvariant())
        {
            hash ^= c;
            hash = unchecked(hash * FnvPrime);
        }
        return hash;
    }
}
