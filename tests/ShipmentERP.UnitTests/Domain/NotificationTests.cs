using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Notifications;

namespace ShipmentERP.UnitTests.Domain;

public class NotificationTests
{
    private static Notification NewEmail() => Notification.Email(
        NotificationTopic.ShipmentDelivered, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Rania.Farouk@DeltaElectronics.test", "Shipment SH-2026-000001 delivered", "Delivered.");

    [Fact]
    public void A_new_email_is_pending_with_a_normalised_recipient()
    {
        var notification = NewEmail();

        notification.Status.Should().Be(NotificationStatus.Pending);
        notification.Recipient.Should().Be("rania.farouk@deltaelectronics.test");
    }

    [Fact]
    public void A_sent_notification_is_not_retried()
    {
        var notification = NewEmail();

        notification.MarkSent(TestData.Now);

        notification.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAtUtc.Should().Be(TestData.Now);
        notification.CanRetry.Should().BeFalse();
    }

    [Fact]
    public void Failures_are_retried_until_the_maximum_number_of_attempts()
    {
        var notification = NewEmail();

        for (var attempt = 1; attempt < Notification.MaxAttempts; attempt++)
            notification.MarkFailed("SMTP timeout");
        notification.CanRetry.Should().BeTrue();

        notification.MarkFailed("SMTP timeout");
        notification.CanRetry.Should().BeFalse();
        notification.LastError.Should().Be("SMTP timeout");
    }
}
