using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class AppointmentIssueRepository(AppDbContext context) : IAppointmentIssueRepository
{
    public async Task AddAsync(AppointmentIssue issue) => await context.AppointmentIssues.AddAsync(issue);

    public async Task<AppointmentIssue?> GetByIdAsync(long issueId) =>
        await context.AppointmentIssues.FirstOrDefaultAsync(i => i.Id == issueId);

    public async Task<AppointmentIssue?> GetByAppointmentIdAsync(long appointmentId) =>
        await context.AppointmentIssues.FirstOrDefaultAsync(i => i.AppointmentId == appointmentId);

    public async Task<bool> HasOpenIssueAsync(long appointmentId) =>
        await context.AppointmentIssues.AnyAsync(i => i.AppointmentId == appointmentId && i.Status == AppointmentIssueStatus.Open);
}
