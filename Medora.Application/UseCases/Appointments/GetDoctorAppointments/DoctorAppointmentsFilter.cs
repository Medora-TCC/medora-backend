namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public enum DoctorAppointmentsFilter
{
    All,
    Recent,
    Today,
    Tomorrow,
    Week,

    //todo remover daqui esses filtros
    /// <summary>Paid teleconsultations waiting for the doctor to confirm or reject, any date.</summary>
    PendingConfirmation,

    /// <summary>Past appointments of the last 30 days not completed yet (to complete or mark as absent).</summary>
    ToComplete,

    /// <summary>Appointments from today to 30 days ahead.</summary>
    Upcoming
}