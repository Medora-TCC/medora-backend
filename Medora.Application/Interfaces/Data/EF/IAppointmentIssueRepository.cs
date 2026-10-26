using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IAppointmentIssueRepository
{
    Task AddAsync(AppointmentIssue issue);

    Task<AppointmentIssue?> GetByIdAsync(long issueId);

    Task<AppointmentIssue?> GetByAppointmentIdAsync(long appointmentId);

    Task<bool> HasOpenIssueAsync(long appointmentId);
}
