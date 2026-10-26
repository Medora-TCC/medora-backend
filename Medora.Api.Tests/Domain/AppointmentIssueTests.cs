using Medora.Application.UseCases.AppointmentIssues;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class AppointmentIssueTests
{
    [Fact]
    public void Open_StartsOpenWithoutResolution()
    {
        var issue = AppointmentIssue.Open(10, Guid.NewGuid(), AppointmentIssueReason.DoctorNoShow);

        Assert.Equal(AppointmentIssueStatus.Open, issue.Status);
        Assert.Null(issue.Resolution);
    }

    [Fact]
    public void Open_RejectsUnknownReason()
    {
        Assert.Throws<ArgumentException>(() => AppointmentIssue.Open(10, Guid.NewGuid(), (AppointmentIssueReason)99));
    }

    [Fact]
    public void Resolve_RecordsDecisionOnlyOnce()
    {
        var admin = Guid.NewGuid();
        var issue = AppointmentIssue.Open(10, Guid.NewGuid(), AppointmentIssueReason.CallDropped);

        issue.Resolve(AppointmentIssueResolution.PatientRefunded, admin);

        Assert.Equal(AppointmentIssueStatus.Resolved, issue.Status);
        Assert.Equal(AppointmentIssueResolution.PatientRefunded, issue.Resolution);
        Assert.Equal(admin, issue.ResolvedByUserId);
        Assert.Throws<InvalidOperationException>(() => issue.Resolve(AppointmentIssueResolution.PayoutReleased, admin));
    }

    [Fact]
    public void EveryReason_HasPortugueseLabel()
    {
        foreach (var reason in Enum.GetValues<AppointmentIssueReason>())
            Assert.NotEqual(reason.ToString(), AppointmentIssueLabels.Of(reason));
    }
}
