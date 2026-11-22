using Medora.Application.UseCases.Signatures.CollectSignature;
using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.ApplicationServices.Communication;

public interface IEmailDispatcherService
{
    Task SendVerificationEmailAsync(string userId, string email, MfaAction action);
    Task SendNewLoginEmailAlert(string userEmail, string? deviceInfo, string? ipAddress);
    Task SendDoctorVerificationApprovedAsync(string email, string doctorFullName, bool needsSpecialtyReview, string loginUrl);
    Task SendDoctorVerificationRejectedAsync(string email, string doctorFullName, string reason, string? reviewUrl = null);
    Task SendPrescriptionSignedAsync(PrescriptionEmailRecipient recipient, string bucketName, string signedObjectKey);
    Task SendAppointmentConfirmedAsync(long appointmentId, string timeZoneId);
}