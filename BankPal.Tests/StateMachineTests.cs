using BankPal.Models;
using Xunit;

namespace BankPal.Tests;

public class StateMachineTests
{
    [Theory]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.UnderReview)]
    [InlineData(ApplicationStatus.UnderReview, ApplicationStatus.KycVerified)]
    [InlineData(ApplicationStatus.UnderReview, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.KycVerified, ApplicationStatus.Approved)]
    [InlineData(ApplicationStatus.KycVerified, ApplicationStatus.Rejected)]
    public void ValidTransitions_ShouldNotThrow(ApplicationStatus from, ApplicationStatus to)
    {
        var ex = Record.Exception(() => ApplicationStatusTransition.Validate(from, to));
        Assert.Null(ex);
    }

    [Theory]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.Approved)]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.KycVerified)]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.UnderReview, ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.Approved, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Rejected, ApplicationStatus.Approved)]
    public void InvalidTransitions_ShouldThrow(ApplicationStatus from, ApplicationStatus to)
    {
        Assert.Throws<InvalidOperationException>(() => ApplicationStatusTransition.Validate(from, to));
    }

    [Fact]
    public void Approved_HasNoAllowedNextTransitions()
    {
        var next = ApplicationStatusTransition.GetAllowedNext(ApplicationStatus.Approved);
        Assert.Empty(next);
    }

    [Fact]
    public void Rejected_HasNoAllowedNextTransitions()
    {
        var next = ApplicationStatusTransition.GetAllowedNext(ApplicationStatus.Rejected);
        Assert.Empty(next);
    }

    [Fact]
    public void Submitted_CanOnlyTransitionToUnderReview()
    {
        var next = ApplicationStatusTransition.GetAllowedNext(ApplicationStatus.Submitted);
        Assert.Single(next);
        Assert.Equal(ApplicationStatus.UnderReview, next[0]);
    }
}
