using System.Globalization;
using System.Security.Cryptography;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Signatures.CollectSignature;
using Medora.Application.Common.Extensions;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Domain.Enums;

namespace Medora.Application.ApplicationServices;

public class EmailDispatcherService(IRedisService redisService, IMessageBus messageBus, IAppointmentQueries appointmentQueries) : IEmailDispatcherService
{
    public async Task SendVerificationEmailAsync(string userId, string email, MfaAction action)
    {
        var secureNumber = RandomNumberGenerator.GetInt32(0, 1_000_000);

        var code = secureNumber.ToString("D6");

        await redisService.SetAsync($"{action.ToValue()}:{userId}", code, TimeSpan.FromMinutes(15), CacheCondition.Always);

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(email, "Código de verificação - Medora", "EmailVerificationCode",
                new Dictionary<string, string>
                {
                    ["action_type"] = action.ToValue(),
                    ["verification_code"] = code,
                    ["email"] = email,
                    ["expiration_time_minutes"] = "15"
                }));
    }

    public async Task SendNewLoginEmailAlert(string userEmail, string deviceInfo, string ipAddress)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
        var now = localNow.DateTime;

        await messageBus.PublishAsync("email_queue",
            new SendEmailMessage(userEmail, "Novo Login - Medora", "NewLoginAlert",
                new Dictionary<string, string>
                {
                    ["user_email"] =  userEmail,
                    ["device_info"] = deviceInfo,
                    ["login_time"] =  now.ToString("dd/MM/yyyy HH:mm:ss"),
                    ["ip_address"] = ipAddress
                })
            );
    }

    /// <summary>
    /// Resultado positivo da primeira verificação do CRM. Com <paramref name="needsSpecialtyReview"/>,
    /// o CRM foi confirmado mas há RQE aguardando revisão manual (o texto do e-mail muda).
    /// </summary>
    public async Task SendDoctorVerificationApprovedAsync(
        string email, string doctorFullName, bool needsSpecialtyReview, string loginUrl)
    {
        var subject = needsSpecialtyReview
            ? "Seu CRM foi confirmado - Medora"
            : "Seu cadastro foi aprovado - Medora";

        await messageBus.PublishAsync(QueueNames.Email,
            new SendEmailMessage(email, subject, "DoctorVerificationApproved",
                new Dictionary<string, string>
                {
                    ["doctor_name"] = FirstName(doctorFullName),
                    // Scriban trata qualquer string não vazia como verdadeira: o template compara com "true".
                    ["needs_specialty_review"] = needsSpecialtyReview ? "true" : "false",
                    ["login_url"] = loginUrl
                }));
    }

    /// <summary>
    /// Resultado negativo da primeira verificação. <paramref name="reason"/> é exibido ao médico.
    /// <paramref name="reviewUrl"/> é opcional: sem ele, o e-mail orienta a procurar o suporte.
    /// </summary>
    public async Task SendDoctorVerificationRejectedAsync(
        string email, string doctorFullName, string reason, string? reviewUrl = null)
    {
        await messageBus.PublishAsync(QueueNames.Email,
            new SendEmailMessage(email, "Não conseguimos confirmar seu cadastro - Medora", "DoctorVerificationRejected",
                new Dictionary<string, string>
                {
                    ["doctor_name"] = FirstName(doctorFullName),
                    ["reason"] = reason,
                    // Sempre enviado (vazio = sem botão): o template testa review_url != "".
                    ["review_url"] = reviewUrl ?? string.Empty
                }));
    }

    /// <summary>
    /// Receita assinada: vai para o paciente com o PDF selado em anexo e o código de acesso
    /// (o _secretCode da especificação), que ele mostra na farmácia junto com o QR Code.
    /// </summary>
    public async Task SendPrescriptionSignedAsync(
        PrescriptionEmailRecipient recipient, string bucketName, string signedObjectKey)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            string.IsNullOrWhiteSpace(recipient.TimeZoneId) ? "America/Sao_Paulo" : recipient.TimeZoneId);

        var expiration = TimeZoneInfo.ConvertTime(new DateTimeOffset(recipient.ExpirationDate, TimeSpan.Zero), timeZone);

        await messageBus.PublishAsync(QueueNames.Email,
            new SendEmailMessage(recipient.PatientEmail, "Sua receita está pronta - Medora", "PrescriptionSigned",
                new Dictionary<string, string>
                {
                    ["patient_name"] = FirstName(recipient.PatientName),
                    ["doctor_name"] = recipient.DoctorName,
                    ["appointment_datetime"] = ScheduleTime.FormatLocal(
                        new DateTimeOffset(recipient.AppointmentStart, TimeSpan.Zero), timeZone),
                    ["expiration_date"] = expiration.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    ["secret_code"] = recipient.SecretCode
                },
                [new EmailAttachment(bucketName, signedObjectKey,
                    $"receita-{recipient.PublicId.ToString()[..8]}.pdf", "application/pdf")]));
    }

    /// <summary>
    /// O médico confirmou a consulta (pela agenda ou, na teleconsulta paga, capturando o pagamento).
    /// Só o paciente recebe: quem confirmou foi o médico.
    /// </summary>
    public async Task SendAppointmentConfirmedAsync(long appointmentId, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            string.IsNullOrWhiteSpace(timeZoneId) ? "America/Sao_Paulo" : timeZoneId);

        foreach (var contact in await appointmentQueries.GetNotificationContacts([appointmentId]))
            await messageBus.PublishAsync(QueueNames.Email,
            new SendEmailMessage(contact.PatientEmail, "Consulta confirmada - Medora", "AppointmentConfirmed",
                new Dictionary<string, string>
                {
                    ["recipient_name"] = FirstName(contact.PatientName),
                    ["appointment_datetime"] = ScheduleTime.FormatLocal(
                        new DateTimeOffset(DateTime.SpecifyKind(contact.StartDateTime, DateTimeKind.Utc)), timeZone),
                    ["doctor_name"] = contact.DoctorName
                }));
    }

    private static string FirstName(string fullName)
    {
        var first = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();

        return string.IsNullOrEmpty(first) ? "doutor(a)" : first;
    }
}