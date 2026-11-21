using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace Medora.Domain.Constants;

public static class AuditProcesses
{
    [Description("Consultou os logs do worker")]
    public const string ViewWorkerLogs = "ViewWorkerLogs";

    [Description("Login")]
    public const string Login = "Login";

    [Description("Logout")]
    public const string Logout = "Logout";

    [Description("ForgotPassword")]
    public const string ForgotPassword = "ForgotPassword";

    [Description("ResetPassword")]
    public const string ResetPassword = "ResetPassword";

    [Description("ConfigureMfa")]
    public const string ConfigureMfa = "ConfigureMfa";

    [Description("UseBackupCode")]
    public const string UseBackupCode = "UseBackupCode";

    [Description("ViewPersonalData")]
    public const string ViewPersonalData = "ViewPersonalData";

    [Description("UpdatePersonalData")]
    public const string UpdatePersonalData = "UpdatePersonalData";

    [Description("ScheduleAppointment")]
    public const string ScheduleAppointment = "ScheduleAppointment";

    [Description("ChangeAppointmentStatus")]
    public const string ChangeAppointmentStatus = "ChangeAppointmentStatus";

    [Description("EnterTeleconsultation")]
    public const string EnterTeleconsultation = "EnterTeleconsultation";

    [Description("AcceptTelemedicineConsent")]
    public const string AcceptTelemedicineConsent = "AcceptTelemedicineConsent";

    [Description("ViewMedicalRecord")]
    public const string ViewMedicalRecord = "ViewMedicalRecord";

    [Description("UpdateMedicalRecord")]
    public const string UpdateMedicalRecord = "UpdateMedicalRecord";

    [Description("FinalizeMedicalRecord")]
    public const string FinalizeMedicalRecord = "FinalizeMedicalRecord";

    [Description("IssuePrescription")]
    public const string IssuePrescription = "IssuePrescription";

    [Description("ViewPrescription")]
    public const string ViewPrescription = "ViewPrescription";

    [Description("SignDocument")]
    public const string SignDocument = "SignDocument";

    [Description("CapturePayment")]
    public const string CapturePayment = "CapturePayment";

    [Description("RefundPayment")]
    public const string RefundPayment = "RefundPayment";

    [Description("RequestPayout")]
    public const string RequestPayout = "RequestPayout";

    [Description("ReportAppointmentIssue")]
    public const string ReportAppointmentIssue = "ReportAppointmentIssue";

    [Description("ReleasePayout")]
    public const string ReleasePayout = "ReleasePayout";

    [Description("AuthorizePayment")]
    public const string AuthorizePayment = "AuthorizePayment";

    [Description("ConfirmTeleconsultation")]
    public const string ConfirmTeleconsultation = "ConfirmTeleconsultation";

    [Description("RejectTeleconsultation")]
    public const string RejectTeleconsultation = "RejectTeleconsultation";

    [Description("UpdatePixKey")]
    public const string UpdatePixKey = "UpdatePixKey";

    [Description("GeneratePayoutClosings")]
    public const string GeneratePayoutClosings = "GeneratePayoutClosings";

    [Description("ApprovePayoutClosing")]
    public const string ApprovePayoutClosing = "ApprovePayoutClosing";

    [Description("MarkPayoutClosingAsPaid")]
    public const string MarkPayoutClosingAsPaid = "MarkPayoutClosingAsPaid";

    [Description("DiscardPayoutClosing")]
    public const string DiscardPayoutClosing = "DiscardPayoutClosing";

    [Description("HoldPayout")]
    public const string HoldPayout = "HoldPayout";

    [Description("ReleaseHeldPayout")]
    public const string ReleaseHeldPayout = "ReleaseHeldPayout";

    [Description("RegisterPatient")]
    public const string RegisterPatient = "RegisterPatient";

    [Description("DataChange")]
    public const string DataChange = "DataChange";

    [Description("ViewAuditLog")]
    public const string ViewAuditLog = "ViewAuditLog";

    [Description("AuditRetentionPurge")]
    public const string AuditRetentionPurge = "AuditRetentionPurge";

    [Description("Consultou a lista de usuários")]
    public const string ViewUsers = "ViewUsers";

    [Description("Alterou o status de um usuário")]
    public const string ChangeUserStatus = "ChangeUserStatus";

    [Description("Encerrou as sessões de um usuário")]
    public const string RevokeUserSessions = "RevokeUserSessions";

    [Description("Disparou a verificação dos médicos pendentes")]
    public const string TriggerDoctorVerification = "TriggerDoctorVerification";
}