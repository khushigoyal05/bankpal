using BankPal.Data;
using BankPal.Models;
using BankPal.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BankPal.Tests;

/// <summary>
/// Customer data ownership: the same query helpers the customer pages use, run against a real
/// (in-memory SQLite) database with two customers.
/// </summary>
public class DataOwnershipTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly ApplicationDbContext _db;
    private const string Alice = "user-alice";
    private const string Bob = "user-bob";
    private int _aliceAppId, _bobAppId, _aliceTicketId, _bobTicketId;

    public DataOwnershipTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        Seed();
    }

    private void Seed()
    {
        foreach (var (id, name) in new[] { (Alice, "alice"), (Bob, "bob") })
            _db.Users.Add(new ApplicationUser { Id = id, UserName = name, Email = $"{name}@test", FullName = name });
        var product = new Product { Name = "Savings", Category = "account", Description = "d", IsActive = true };
        var pa = new CustomerProfile { UserId = Alice };
        var pb = new CustomerProfile { UserId = Bob };
        _db.AddRange(product, pa, pb);
        _db.SaveChanges();

        var appA = new ProductApplication { CustomerProfileId = pa.Id, ProductId = product.Id };
        var appB = new ProductApplication { CustomerProfileId = pb.Id, ProductId = product.Id };
        var tA = new SupportTicket { UserId = Alice, Subject = "Alice ticket" };
        var tB = new SupportTicket { UserId = Bob, Subject = "Bob ticket" };
        _db.AddRange(appA, appB, tA, tB,
            new Notification { UserId = Alice, Title = "a", Message = "a" },
            new Notification { UserId = Bob, Title = "b", Message = "b" },
            new Notification { UserId = Bob, Title = "b2", Message = "b2" });
        _db.SaveChanges();
        (_aliceAppId, _bobAppId, _aliceTicketId, _bobTicketId) = (appA.Id, appB.Id, tA.Id, tB.Id);
    }

    [Fact]
    public async Task Customer_CanLoadOwnApplication()
        => Assert.NotNull(await _db.ProductApplications.OwnedBy(Alice).FirstOrDefaultAsync(a => a.Id == _aliceAppId));

    [Fact]
    public async Task Customer_CannotLoadAnotherCustomersApplication_ById()
        => Assert.Null(await _db.ProductApplications.OwnedBy(Alice).FirstOrDefaultAsync(a => a.Id == _bobAppId));

    [Fact]
    public async Task ApplicationList_ContainsOnlyOwnApplications()
    {
        var ids = await _db.ProductApplications.OwnedBy(Alice).Select(a => a.Id).ToListAsync();
        Assert.Equal([_aliceAppId], ids);
    }

    [Fact]
    public async Task Customer_CannotLoadAnotherCustomersTicket_ById()
    {
        Assert.NotNull(await _db.SupportTickets.OwnedBy(Alice).FirstOrDefaultAsync(t => t.Id == _aliceTicketId));
        Assert.Null(await _db.SupportTickets.OwnedBy(Alice).FirstOrDefaultAsync(t => t.Id == _bobTicketId));
    }

    [Fact]
    public async Task Notifications_ContainOnlyOwnItems()
    {
        Assert.Equal(1, await _db.Notifications.OwnedBy(Alice).CountAsync());
        Assert.Equal(2, await _db.Notifications.OwnedBy(Bob).CountAsync());
    }

    [Fact]
    public async Task UnknownOrEmptyUser_SeesNothing()
    {
        Assert.Empty(await _db.ProductApplications.OwnedBy("").ToListAsync());
        Assert.Empty(await _db.SupportTickets.OwnedBy("someone-else").ToListAsync());
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}

public class KycDownloadAccessTests
{
    [Fact]
    public void Owner_CanDownload() => Assert.True(AccessRules.CanDownloadKyc("alice", "alice", false));

    [Fact]
    public void OtherCustomer_CannotDownload() => Assert.False(AccessRules.CanDownloadKyc("alice", "bob", false));

    [Fact]
    public void Admin_CanDownloadAnyDocument() => Assert.True(AccessRules.CanDownloadKyc("alice", "admin", true));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingUser_CannotDownload(string? user) => Assert.False(AccessRules.CanDownloadKyc("alice", user, false));
}

public class RoleRemovalTests
{
    [Fact]
    public void Admin_CannotRemoveOwnAdminRole()
        => Assert.NotNull(AccessRules.CheckRoleRemoval("Admin", "admin-1", "admin-1", adminCount: 3));

    [Fact]
    public void LastAdmin_CannotBeRemoved()
        => Assert.NotNull(AccessRules.CheckRoleRemoval("Admin", "admin-2", "admin-1", adminCount: 1));

    [Fact]
    public void Admin_CanRemoveAnotherAdmin_WhenOthersRemain()
        => Assert.Null(AccessRules.CheckRoleRemoval("Admin", "admin-2", "admin-1", adminCount: 2));

    [Fact]
    public void NonAdminRoles_CanAlwaysBeRemoved()
        => Assert.Null(AccessRules.CheckRoleRemoval("Agent", "admin-1", "admin-1", adminCount: 1));
}

public class KycFileRulesTests
{
    private static readonly byte[] Pdf = [0x25, 0x50, 0x44, 0x46];  // %PDF
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];
    private static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0x00];  // MZ (Windows executable)

    [Theory]
    [InlineData("aadhaar.pdf", "application/pdf")]
    [InlineData("pan.JPG", "image/jpeg")]
    [InlineData("photo.png", "image/png")]
    public void AllowedFiles_PassMetadataCheck(string name, string type)
        => Assert.Null(KycFileRules.ValidateMetadata(name, 1024, type));

    [Theory]
    [InlineData("virus.exe", "application/octet-stream")]
    [InlineData("doc.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("script.pdf.js", "text/javascript")]
    [InlineData("noextension", "application/pdf")]
    public void DisallowedExtensions_AreRejected(string name, string type)
        => Assert.NotNull(KycFileRules.ValidateMetadata(name, 1024, type));

    [Fact]
    public void FileOver5MB_IsRejected()
        => Assert.NotNull(KycFileRules.ValidateMetadata("big.pdf", KycFileRules.MaxFileSizeBytes + 1, "application/pdf"));

    [Fact]
    public void FileOfExactly5MB_IsAccepted()
        => Assert.Null(KycFileRules.ValidateMetadata("ok.pdf", KycFileRules.MaxFileSizeBytes, "application/pdf"));

    [Fact]
    public void MismatchedContentType_IsRejected()
        => Assert.NotNull(KycFileRules.ValidateMetadata("doc.pdf", 1024, "text/html"));

    [Fact]
    public void RealFiles_HaveValidSignatures()
    {
        Assert.True(KycFileRules.HasValidSignature(Pdf, "a.pdf"));
        Assert.True(KycFileRules.HasValidSignature(Jpg, "a.jpeg"));
        Assert.True(KycFileRules.HasValidSignature(Png, "a.png"));
    }

    [Theory]
    [InlineData("renamed.pdf")]
    [InlineData("renamed.jpg")]
    [InlineData("renamed.png")]
    public void ExecutableRenamedToAllowedExtension_IsRejected(string name)
        => Assert.False(KycFileRules.HasValidSignature(Exe, name));

    [Fact]
    public void PngContentNamedAsPdf_IsRejected()
        => Assert.False(KycFileRules.HasValidSignature(Png, "fake.pdf"));

    [Fact]
    public void TooShortFile_IsRejected()
        => Assert.False(KycFileRules.HasValidSignature(new byte[] { 0x25, 0x50 }, "tiny.pdf"));
}

public class ReturnUrlTests
{
    [Theory]
    [InlineData("/customer/profile", "Agent", false)]
    [InlineData("customer/profile", "Customer", true)]
    [InlineData("/agent/tickets", "Customer", false)]
    [InlineData("/agent/tickets", "Agent", true)]
    [InlineData("/agent/tickets/3", "Admin", true)]
    [InlineData("/admin/users", "Agent", false)]
    [InlineData("/admin/users", "Admin", true)]
    [InlineData("/", "Agent", true)]
    [InlineData(null, "Customer", true)]
    [InlineData("Account/Manage", "Customer", true)]
    public void ReturnUrl_IsAllowedOnlyForMatchingRole(string? url, string role, bool expected)
        => Assert.Equal(expected, AccessRules.IsReturnUrlAllowed(url, [role]));
}
