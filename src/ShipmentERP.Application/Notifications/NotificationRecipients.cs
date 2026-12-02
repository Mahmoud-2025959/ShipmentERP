using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.Application.Notifications;

/// <summary>Finds who should receive a notification, from master data owned by other modules.</summary>
public interface INotificationRecipients
{
    /// <summary>The customer's primary contact, or the customer's own e-mail when there is none.</summary>
    Task<string?> CustomerEmailAsync(Guid customerId, CancellationToken cancellationToken);

    /// <summary>Active users holding <paramref name="role"/>, limited to a department when given.</summary>
    Task<IReadOnlyList<string>> UserEmailsAsync(string role, Guid? departmentId, CancellationToken cancellationToken);
}

internal sealed class NotificationRecipients : INotificationRecipients
{
    private readonly IApplicationDbContext _db;
    private readonly IIdentityService _identity;

    public NotificationRecipients(IApplicationDbContext db, IIdentityService identity)
    {
        _db = db;
        _identity = identity;
    }

    public async Task<string?> CustomerEmailAsync(Guid customerId, CancellationToken cancellationToken) =>
        await _db.CustomerContacts.Where(c => c.CustomerId == customerId && c.IsPrimary).Select(c => c.Email).FirstOrDefaultAsync(cancellationToken)
        ?? await _db.Customers.Where(c => c.Id == customerId).Select(c => c.Email).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> UserEmailsAsync(string role, Guid? departmentId, CancellationToken cancellationToken)
    {
        var users = await _identity.GetUsersAsync(cancellationToken);
        return users
            .Where(u => u.IsActive && u.Roles.Contains(role) && (departmentId is null || u.DepartmentId == departmentId))
            .Select(u => u.Email)
            .ToList();
    }
}
