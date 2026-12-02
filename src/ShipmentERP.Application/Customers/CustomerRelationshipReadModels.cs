using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

public sealed record CustomerContractDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, DateOnly StartDate, DateOnly EndDate, decimal DiscountRate, string? Terms,
    ContractStatus Status, bool IsEffective, string? TerminationReason);

/// <summary>One entry of a customer's communication history: a logged interaction or a notification the system sent.</summary>
public sealed record CommunicationEntryDto(
    DateTime OccurredAtUtc, CommunicationSource Source, string Channel, string? Direction, string Subject, string? Details, string? ContactName);

public enum CommunicationSource
{
    Interaction = 1,
    SystemNotification = 2
}
