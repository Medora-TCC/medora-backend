using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Validators;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class EnterRoomUseCase(IRoomService roomService, ITeleAppointmentQueries teleAppointmentQueries, IPatientQueries patientQueries)
{
    //todo implementar uma patient queries
    private readonly PatientTeleAppointmentValidator _validator = new PatientTeleAppointmentValidator(patientQueries);


    public async Task Enter(TelemedicinePayload telemedicinePayload)
    {
        var appointment = await teleAppointmentQueries.GetAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        
        appointment = await _validator.ValidateAndGetAppointment(appointment, telemedicinePayload);

        //todo validar data e status da consulta

        var roomInput = new RoomInput(appointment.AppointmentId, telemedicinePayload.UserId);
        await roomService.EnterRoomAsync(roomInput);
    }
}