using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class DoctorVerificationTests
{
    private static readonly DateTime LastVerifiedAt = new(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    // Médico já verificado uma vez e com nova verificação em andamento (como o job deixa antes de enfileirar).
    private static Doctor VerifiedDoctorInProgress(DoctorStatus status)
    {
        var doctor = new Doctor();
        doctor.RegisterConclusiveVerification(status, LastVerifiedAt);
        doctor.VerificationStatus = VerificationStatus.Pending;
        return doctor;
    }

    [Theory]
    [InlineData(DoctorStatus.Approved)]
    [InlineData(DoctorStatus.Rejected)]
    public void RegisterInconclusive_DoesNotChangeStatusNorVerificationDate(DoctorStatus status)
    {
        var doctor = VerifiedDoctorInProgress(status);

        doctor.RegisterInconclusiveVerification(Now);

        Assert.Equal(status, doctor.Status);
        Assert.Equal(LastVerifiedAt, doctor.VerificationDate);
    }

    [Fact]
    public void RegisterInconclusive_RepeatedlyDuringThe72Hours_NeverChangesStatusNorVerificationDate()
    {
        var doctor = VerifiedDoctorInProgress(DoctorStatus.Approved);
        var now = Now;

        for (var i = 0; i < 12; i++)
        {
            doctor.VerificationStatus = VerificationStatus.Pending;
            doctor.RegisterInconclusiveVerification(now);
            now = doctor.NextVerificationAttemptAt!.Value;
        }

        Assert.Equal(DoctorStatus.Approved, doctor.Status);
        Assert.Equal(LastVerifiedAt, doctor.VerificationDate);
        Assert.Equal(12, doctor.InconclusiveVerificationAttempts);
    }

    [Fact]
    public void RegisterInconclusive_FirstTime_StartsTheWindowAndSchedulesOneHourLater()
    {
        var doctor = VerifiedDoctorInProgress(DoctorStatus.Approved);

        doctor.RegisterInconclusiveVerification(Now);

        Assert.Equal(1, doctor.InconclusiveVerificationAttempts);
        Assert.Equal(Now, doctor.FirstInconclusiveVerificationAt);
        Assert.Equal(Now.AddHours(1), doctor.NextVerificationAttemptAt);
        Assert.Equal(VerificationStatus.Inconclusive, doctor.VerificationStatus);
    }

    [Fact]
    public void RegisterInconclusive_InSequence_KeepsTheFirstInconclusiveAsAnchor()
    {
        var doctor = VerifiedDoctorInProgress(DoctorStatus.Approved);
        var offsets = new List<double>();
        var now = Now;

        for (var i = 0; i < 10; i++)
        {
            doctor.VerificationStatus = VerificationStatus.Pending;
            doctor.RegisterInconclusiveVerification(now);
            now = doctor.NextVerificationAttemptAt!.Value;
            offsets.Add((now - Now).TotalHours);
        }

        Assert.Equal(Now, doctor.FirstInconclusiveVerificationAt);
        Assert.Equal([1, 3, 7, 15, 27, 39, 51, 63, 75, 87], offsets);
    }

    [Fact]
    public void RegisterConclusive_AfterInconclusives_UpdatesVerificationDateAndClearsTheSchedule()
    {
        var doctor = VerifiedDoctorInProgress(DoctorStatus.Approved);
        doctor.RegisterInconclusiveVerification(Now);
        doctor.VerificationStatus = VerificationStatus.Pending;
        var answeredAt = Now.AddHours(1);

        doctor.RegisterConclusiveVerification(DoctorStatus.Approved, answeredAt);

        Assert.Equal(DoctorStatus.Approved, doctor.Status);
        Assert.Equal(answeredAt, doctor.VerificationDate);
        Assert.Equal(VerificationStatus.Completed, doctor.VerificationStatus);
        Assert.Equal(0, doctor.InconclusiveVerificationAttempts);
        Assert.Null(doctor.FirstInconclusiveVerificationAt);
        Assert.Null(doctor.NextVerificationAttemptAt);
    }

    [Fact]
    public void RegisterConclusive_Irregular_RejectsTheDoctor()
    {
        var doctor = VerifiedDoctorInProgress(DoctorStatus.Approved);
        doctor.RegisterInconclusiveVerification(Now);
        doctor.VerificationStatus = VerificationStatus.Pending;

        doctor.RegisterConclusiveVerification(DoctorStatus.Rejected, Now.AddHours(3));

        Assert.Equal(DoctorStatus.Rejected, doctor.Status);
        Assert.Null(doctor.NextVerificationAttemptAt);
    }
}
