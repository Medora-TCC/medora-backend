namespace Medora.Application.UseCases.Signatures.CollectSignature;

/// <summary>O que o email da receita assinada precisa saber do paciente e da consulta.</summary>
public class PrescriptionEmailRecipient
{
    public Guid PublicId { get; set; }
    public string SecretCode { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public string PatientEmail { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public DateTime AppointmentStart { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
}
