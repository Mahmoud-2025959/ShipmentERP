namespace ShipmentERP.Application.Common.Validation;

/// <summary>Custom messages used by FluentValidation rules (the default messages cover everything else).</summary>
public static class ValidationMessages
{
    public const string RejectionReasonRequired = "A rejection reason is required.";
    public const string PickupDateInPast = "Pickup date cannot be in the past.";
    public const string UseDedicatedStatusEndpoint =
        "Use this endpoint for InTransit / OutForDelivery. Dispatch, delay, delivery and cancellation have dedicated endpoints.";
}
