namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>
/// Waits for an eventually-consistent result (outbox handlers run in the background within seconds).
/// </summary>
public static class Eventually
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    public static async Task<T> GetAsync<T>(Func<Task<T?>> probe, string what) where T : class
    {
        var deadline = DateTime.UtcNow + Timeout;
        while (DateTime.UtcNow < deadline)
        {
            var result = await probe();
            if (result is not null)
                return result;
            await Task.Delay(Interval);
        }

        throw new TimeoutException($"Timed out waiting for {what}.");
    }
}
