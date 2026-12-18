namespace BankPal.Services;

/// <summary>
/// In-process change feed for open Blazor pages. When a ticket or a user's notifications change,
/// subscribed pages reload their data and re-render over their existing SignalR connection.
/// Works for a single app instance; a scaled-out deployment would need a backplane (e.g. Azure SignalR).
/// </summary>
public class LiveUpdates(ILogger<LiveUpdates> logger)
{
    /// <summary>Raised with the ticket id after a message or status change is saved.</summary>
    public event Func<int, Task>? TicketChanged;

    /// <summary>Raised with the user id after that user's notifications are added or marked read.</summary>
    public event Func<string, Task>? NotificationsChanged;

    public void PublishTicketChanged(int ticketId) => Raise(TicketChanged, ticketId);

    public void PublishNotificationsChanged(string userId) => Raise(NotificationsChanged, userId);

    private void Raise<T>(Func<T, Task>? handlers, T arg)
    {
        if (handlers == null) return;
        foreach (var handler in handlers.GetInvocationList().Cast<Func<T, Task>>())
        {
            // Each subscriber re-renders on its own circuit; one failing page must not affect the others.
            _ = Task.Run(async () =>
            {
                try { await handler(arg); }
                catch (Exception ex) { logger.LogDebug(ex, "Live update handler failed"); }
            });
        }
    }
}
