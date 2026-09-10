using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Application.Interfaces.Validators;

public interface ITeleAppointmentValidator
{
    Task<AppointmentRoomQuery> ValidateAndGetAppointment(
        AppointmentRoomQuery? appointment,
        TelemedicinePayload telemedicinePayload);
}