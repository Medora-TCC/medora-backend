using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Services;

public interface IAppointmentStateService
{
    void MoveToAwaitingPayment(Appointment appointment);

    void MoveToAwaitingConfirmation(Appointment appointment);

    void Confirm(Appointment appointment);

    void StartAppointment(Appointment appointment);

    void Complete(Appointment appointment);

    void MarkAsRescheduleNeeded(Appointment appointment);

    void Reject(Appointment appointment);
}
