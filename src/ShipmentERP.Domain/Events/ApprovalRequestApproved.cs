using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Events;

public sealed record ApprovalRequestApproved
    (Guid ApprovalRequestId, ApprovableDocumentType DocumentType, Guid DocumentId, string DocumentNumber, Guid ApprovedBy) : DomainEvent;
