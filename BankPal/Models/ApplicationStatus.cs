namespace BankPal.Models;

public enum ApplicationStatus
{
    Submitted,
    UnderReview,
    KycVerified,
    Approved,
    Rejected
}

public static class ApplicationStatusTransition
{
    private static readonly Dictionary<ApplicationStatus, ApplicationStatus[]> AllowedTransitions = new()
    {
        [ApplicationStatus.Submitted] = [ApplicationStatus.UnderReview],
        [ApplicationStatus.UnderReview] = [ApplicationStatus.KycVerified, ApplicationStatus.Rejected],
        [ApplicationStatus.KycVerified] = [ApplicationStatus.Approved, ApplicationStatus.Rejected],
        [ApplicationStatus.Approved] = [],
        [ApplicationStatus.Rejected] = [],
    };

    public static void Validate(ApplicationStatus from, ApplicationStatus to)
    {
        if (!AllowedTransitions.TryGetValue(from, out var allowed) || !allowed.Contains(to))
            throw new InvalidOperationException($"Cannot transition from {from} to {to}.");
    }

    public static bool IsAllowed(ApplicationStatus from, ApplicationStatus to)
    {
        return AllowedTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
    }

    public static ApplicationStatus[] GetAllowedNext(ApplicationStatus current)
    {
        return AllowedTransitions.TryGetValue(current, out var allowed) ? allowed : [];
    }
}
