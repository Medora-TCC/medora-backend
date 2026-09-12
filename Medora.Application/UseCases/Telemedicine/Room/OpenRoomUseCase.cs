
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Application.UseCases.Telemedicine.Validators;

namespace Medora.Application.UseCases.Telemedicine.Room;

public class OpenRoomUseCase(IRoomService roomService, ITeleAppointmentQueries teleAppointmentQueries, IDoctorQueries doctorQueries)
{
    private readonly DoctorTeleAppointmentValidator _validator = new DoctorTeleAppointmentValidator(doctorQueries);
    
    public async Task Open(TelemedicinePayload telemedicinePayload)
    {
        
        var appointment = await teleAppointmentQueries.GetAppointmentByMeetingCode(telemedicinePayload.MeetingCode);
        
        
        appointment = await _validator.ValidateAndGetAppointment(appointment, telemedicinePayload);

        //todo validar data e status da consulta

        var roomInput = new RoomInput(appointment.AppointmentId, telemedicinePayload.UserId);
        await roomService.OpenRoomAsync(roomInput);
    }


    
}