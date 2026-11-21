using Medora.Domain.Constants;
using Medora.Infrastructure.Audit;

namespace Medora.Api.Tests.Unit;

public class AuditRetentionPolicyTests
{
    [Theory]
    [InlineData(AuditProcesses.Login, 365 * 5)]
    [InlineData(AuditProcesses.RefundPayment, 365 * 5)]
    [InlineData(AuditProcesses.ViewMedicalRecord, 365 * 20)]
    [InlineData(AuditProcesses.ViewPrescription, 365 * 20)]
    [InlineData(AuditProcesses.AcceptTelemedicineConsent, 365 * 20)]
    [InlineData(null, 365 * 5)]
    [InlineData("ProcessoQueNaoExiste", 365 * 5)]
    public void For_ReturnsRetentionOfTheProcessCategory(string? process, int expectedDays)
    {
        Assert.Equal(TimeSpan.FromDays(expectedDays), AuditRetentionPolicy.For(process));
    }
}