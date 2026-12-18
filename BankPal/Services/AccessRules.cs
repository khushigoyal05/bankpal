using BankPal.Models;

namespace BankPal.Services;

/// <summary>
/// Access and validation rules shared by pages and endpoints, kept here so they can be unit tested.
/// </summary>
public static class AccessRules
{
    // ---- Customer data ownership ----

    public static IQueryable<ProductApplication> OwnedBy(this IQueryable<ProductApplication> q, string userId)
        => q.Where(a => a.CustomerProfile.UserId == userId);

    public static IQueryable<SupportTicket> OwnedBy(this IQueryable<SupportTicket> q, string userId)
        => q.Where(t => t.UserId == userId);

    public static IQueryable<Notification> OwnedBy(this IQueryable<Notification> q, string userId)
        => q.Where(n => n.UserId == userId);

    // ---- Post-login redirect ----

    /// <summary>
    /// True if the signed-in user's roles allow the page they are being returned to.
    /// Area pages need their role; anything else (home, account pages) is allowed.
    /// </summary>
    public static bool IsReturnUrlAllowed(string? returnUrl, IEnumerable<string> roles)
    {
        if (string.IsNullOrWhiteSpace(returnUrl)) return true;
        var path = returnUrl.TrimStart('~').TrimStart('/').ToLowerInvariant();
        var r = roles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (path.StartsWith("customer")) return r.Contains("Customer");
        if (path.StartsWith("agent")) return r.Contains("Agent") || r.Contains("Admin");
        if (path.StartsWith("admin")) return r.Contains("Admin");
        return true;
    }

    // ---- KYC downloads ----

    /// <summary>Only the customer who owns the document, or an admin, may download it.</summary>
    public static bool CanDownloadKyc(string documentOwnerUserId, string? requestingUserId, bool requesterIsAdmin)
        => !string.IsNullOrEmpty(requestingUserId)
           && (requesterIsAdmin || documentOwnerUserId == requestingUserId);

    // ---- Role management ----

    /// <summary>Returns an error message if the role must not be removed, otherwise null.</summary>
    public static string? CheckRoleRemoval(string role, string targetUserId, string? currentUserId, int adminCount)
    {
        if (role != "Admin") return null;
        if (targetUserId == currentUserId) return "You cannot remove your own Admin role.";
        if (adminCount <= 1) return "Cannot remove the last Admin.";
        return null;
    }
}

/// <summary>Validation rules for KYC document uploads.</summary>
public static class KycFileRules
{
    public static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];
    public static readonly string[] AllowedContentTypes = ["application/pdf", "image/jpeg", "image/png"];
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    /// <summary>Checks name, size and declared type. Returns an error message, or null if acceptable.</summary>
    public static string? ValidateMetadata(string fileName, long size, string contentType)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return "Only PDF, JPG, and PNG files are allowed.";
        if (size > MaxFileSizeBytes) return "File must be under 5MB.";
        if (!AllowedContentTypes.Contains(contentType)) return "Invalid file type.";
        return null;
    }

    /// <summary>Checks that the file's first bytes match its extension.</summary>
    public static bool HasValidSignature(ReadOnlySpan<byte> header, string fileName)
    {
        if (header.Length < 4) return false;
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => header[0] == 0x25 && header[1] == 0x50,              // %P
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8,
            ".png" => header[0] == 0x89 && header[1] == 0x50,
            _ => false
        };
    }
}
