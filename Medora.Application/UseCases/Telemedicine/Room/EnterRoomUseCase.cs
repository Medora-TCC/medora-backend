using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Validators;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class EnterRoomUseCase(
    IRoomService roomService, 
    ITeleAppointmentQueries teleAppointmentQueries, 
    IPatientQueries patientQueries)
{
    private readonly PatientTeleAppointmentValidator _validator = new PatientTeleAppointmentValidator(patientQueries);


    public async Task<long> Enter(TelemedicinePayload telemedicinePayload, string connectionId)
    {
        var appointment = await teleAppointmentQueries.GetAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        
        appointment = await _validator.ValidateAndGetAppointment(appointment, telemedicinePayload);
        
        var roomInput = new RoomInput(
            appointment.AppointmentId, 
            telemedicinePayload.UserId,
            connectionId,
            "patient");
        
        await roomService.EnterRoomAsync(roomInput);

        return appointment.AppointmentId;
    }
}