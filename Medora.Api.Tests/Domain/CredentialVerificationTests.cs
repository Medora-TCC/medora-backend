using Medora.Domain.Enums;
using Medora.Domain.Shared;

namespace Medora.Api.Tests.Domain;

public class CredentialVerificationTests
{
    private static readonly DateTime VerifiedAt = new(2026, 11, 2, 13, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Epsilon = TimeSpan.FromSeconds(1);

    private static DateTime DaysAfter(int days) => VerifiedAt.AddDays(days);

    [Fact]
    public void BadgeAt_NeverVerified_ReturnsNull()
    {
        Assert.Null(CredentialVerification.BadgeAt(DaysAfter(0), null, null));
    }

    [Fact]
    public void BadgeAt_RightAfterVerification_IsVerified()
    {
        Assert.Equal(VerificationBadge.Verified, CredentialVerification.BadgeAt(VerifiedAt, VerifiedAt));
    }

    [Fact]
    public void BadgeAt_Exactly30Days_IsStillVerified()
    {
        Assert.Equal(VerificationBadge.Verified, CredentialVerification.BadgeAt(VerifiedAt, DaysAfter(30)));
    }

    [Fact]
    public void BadgeAt_JustAfter30Days_IsPendingReverification()
    {
        Assert.Equal(VerificationBadge.PendingReverification, CredentialVerification.BadgeAt(VerifiedAt, DaysAfter(30) + Epsilon));
    }

    [Fact]
    public void BadgeAt_Exactly33Days_IsStillPendingReverification()
    {
        Assert.Equal(VerificationBadge.PendingReverification, CredentialVerification.BadgeAt(VerifiedAt, DaysAfter(33)));
    }

    [Fact]
    public void BadgeAt_JustAfter33Days_IsSuspended()
    {
        Assert.Equal(VerificationBadge.Suspended, CredentialVerification.BadgeAt(VerifiedAt, DaysAfter(33) + Epsilon));
    }

    [Fact]
    public void BadgeAt_LongAfter_IsSuspended()
    {
        Assert.Equal(VerificationBadge.Suspended, CredentialVerification.BadgeAt(VerifiedAt, DaysAfter(400)));
    }

    [Fact]
    public void Thresholds_AreThirtyDaysPlusThreeOfTolerance()
    {
        Assert.Equal(30, CredentialVerification.ValidityDays);
        Assert.Equal(3, CredentialVerification.ToleranceDays);
    }

    [Theory]
    [InlineData(DoctorStatus.Approved, true, true)]
    [InlineData(DoctorStatus.Approved, false, false)]
    [InlineData(DoctorStatus.Pending, true, false)]
    [InlineData(DoctorStatus.Pending, false, false)]
    [InlineData(DoctorStatus.Rejected, true, false)]
    public void IsPubliclyVisible_RequiresApprovalAndAVerification(DoctorStatus status, bool verified, bool expected)
    {
        Assert.Equal(expected, CredentialVerification.IsPubliclyVisible(status, verified ? VerifiedAt : null));
    }
}
