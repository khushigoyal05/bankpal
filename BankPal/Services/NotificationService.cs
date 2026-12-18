using BankPal.Data;
using BankPal.Models;

namespace BankPal.Services;

public class NotificationService(ApplicationDbContext db, LiveUpdates live)
{
    public async Task NotifyAsync(string userId, string title, string message)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message
        });
        await db.SaveChangesAsync();
        live.PublishNotificationsChanged(userId);
    }
}
