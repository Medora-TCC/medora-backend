using Medora.Domain.Enums;

namespace Medora.Application.UseCases.AppointmentIssues;

public static class AppointmentIssueLabels
{
    /// <summary>
    /// Gets the Portuguese label of a reason, used as the payout hold reason.
    /// </summary>
    public static string Of(AppointmentIssueReason reason) => reason switch
    {
        AppointmentIssueReason.DoctorNoShow => "Médico não compareceu",
        AppointmentIssueReason.CallDropped => "Chamada caiu",
        AppointmentIssueReason.AudioOrVideoProblem => "Problema de áudio ou vídeo",
        AppointmentIssueReason.DoctorLate => "Médico atrasou muito",
        AppointmentIssueReason.EndedEarly => "Consulta encerrada antes do tempo",
        _ => reason.ToString()
    };
}
