using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BankPal.Models;

namespace BankPal.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductApplication> ProductApplications => Set<ProductApplication>();
    public DbSet<KycDocument> KycDocuments => Set<KycDocument>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();
    public DbSet<AiInsight> AiInsights => Set<AiInsight>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CustomerProfile>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<ApplicationUser>().WithOne(u => u.CustomerProfile)
                .HasForeignKey<CustomerProfile>(x => x.UserId);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasOne<ApplicationUser>().WithMany(u => u.Notifications)
                .HasForeignKey(x => x.UserId);
            e.HasIndex(x => x.UserId);
        });

        builder.Entity<SupportTicket>(e =>
        {
            e.HasOne<ApplicationUser>().WithMany(u => u.SupportTickets)
                .HasForeignKey(x => x.UserId);
            e.HasIndex(x => x.UserId);
        });

        builder.Entity<AiInsight>(e =>
        {
            e.HasIndex(x => x.TicketId).IsUnique();
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.Timestamp);
        });
    }
}
