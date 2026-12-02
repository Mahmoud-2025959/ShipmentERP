using System.Globalization;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Procurement;

/// <summary>Texts written on purchase requests that Procurement opens automatically.</summary>
internal static class PurchaseRequestTexts
{
    private const string DateFormat = "yyyy-MM-dd";

    public static string ForShipment(ShipmentRequiresExternalCarrier e) =>
        $"External carrier needed for {e.Number}: {e.OriginCity} to {e.DestinationCity}, " +
        $"{e.WeightKg.ToString(CultureInfo.InvariantCulture)} kg, pickup {e.PlannedPickupDate.ToString(DateFormat, CultureInfo.InvariantCulture)}.";
}
