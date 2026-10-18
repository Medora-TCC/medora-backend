using Medora.Domain.Enums;

namespace Medora.Application.UseCases.MedicalRecords.GetByAppointment;

public record AppointmentMedicalRecordOutput(
    MedicalRecordOutput? Record,
    AppointmentStatus AppointmentStatus,
    bool IsWritable);
