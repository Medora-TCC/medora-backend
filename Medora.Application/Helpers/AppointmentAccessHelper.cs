using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;

namespace Medora.Application.Helpers;

public record AppointmentAccess(Appointment Appointment, bool AsPatient, bool AsDoctor);

public class AppointmentAccessHelper(IPatientQueries patientQueries, IDoctorQueries doctorQueries, IAppointmentRepository appointmentRepository)
{
    public async Task<AppointmentAccess> Resolve(Guid userId, long appointmentId)
    {
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId) ?? throw new NotFoundException("Consulta não encontrada.");

        var patientId = await patientQueries.GetPatientIdByUserId(userId);
        var doctorId = await doctorQueries.GetDoctorIdByUserId(userId);

        var asPatient = patientId is not null && patientId == appointment.PatientId;
        var asDoctor = doctorId is not null && doctorId == appointment.DoctorId;

        if (!asPatient && !asDoctor)
            throw new NotFoundException("Consulta não encontrada.");

        return new AppointmentAccess(appointment, asPatient, asDoctor);
    }
}
