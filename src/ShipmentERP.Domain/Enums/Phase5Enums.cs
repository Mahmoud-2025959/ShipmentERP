namespace ShipmentERP.Domain.Enums;

public enum AttendanceStatus
{
    Present = 1,
    Late = 2,
    Absent = 3,
    OnLeave = 4
}

public enum ContractStatus
{
    Active = 1,
    Terminated = 2
}

public enum InteractionChannel
{
    Phone = 1,
    Email = 2,
    Meeting = 3,
    Message = 4,
    Other = 99
}

public enum InteractionDirection
{
    Inbound = 1,
    Outbound = 2
}
