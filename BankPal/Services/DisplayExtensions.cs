using System.Text.RegularExpressions;

namespace BankPal.Services;

public static partial class DisplayExtensions
{
    private static readonly TimeSpan IstOffset = TimeSpan.FromMinutes(330);

    // Timestamps are stored in UTC; users in India expect IST (no daylight saving, so a fixed offset is exact).
    public static string ToIst(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(IstOffset).ToString("dd MMM yyyy, HH:mm") + " IST";

    public static string ToIstDate(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(IstOffset).ToString("dd MMM yyyy");

    public static string ToIstTime(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(IstOffset).ToString("dd MMM, HH:mm");

    public static string Humanize(this string pascalCase) =>
        WordBoundary().Replace(pascalCase, " ").Replace("Kyc", "KYC").Replace("Pan ", "PAN ");

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordBoundary();
}
