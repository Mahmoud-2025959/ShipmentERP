using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Events;

public sealed record ApprovalRequestRejected
    (Guid ApprovalRequestId,
    ApprovableDocumentType DocumentType, Guid DocumentId, string DocumentNumber, Guid RejectedBy, string Reason) : DomainEvent;
