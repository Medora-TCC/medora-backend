using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Constants;

public static class AuditProcesses
{
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string ForgotPassword = "ForgotPassword";
    public const string ResetPassword = "ResetPassword";
    public const string ConfigureMfa = "ConfigureMfa";
    public const string UseBackupCode = "UseBackupCode";

    public const string ViewPersonalData = "ViewPersonalData";
    public const string UpdatePersonalData = "UpdatePersonalData";

    public const string ScheduleAppointment = "ScheduleAppointment";
    public const string ChangeAppointmentStatus = "ChangeAppointmentStatus";
    public const string EnterTeleconsultation = "EnterTeleconsultation";
    public const string AcceptTelemedicineConsent = "AcceptTelemedicineConsent";

    public const string ViewMedicalRecord = "ViewMedicalRecord";
    public const string UpdateMedicalRecord = "UpdateMedicalRecord";
    public const string IssuePrescription = "IssuePrescription";

    public const string ViewPrescription = "ViewPrescription";
    public const string SignDocument = "SignDocument";

    public const string CapturePayment = "CapturePayment";
    public const string RefundPayment = "RefundPayment";
    public const string RequestPayout = "RequestPayout";
    public const string ReportAppointmentIssue = "ReportAppointmentIssue";
    public const string ReleasePayout = "ReleasePayout";

    public const string AuthorizePayment = "AuthorizePayment";
    public const string ConfirmTeleconsultation = "ConfirmTeleconsultation";
    public const string RejectTeleconsultation = "RejectTeleconsultation";

    public const string UpdatePixKey = "UpdatePixKey";

    public const string GeneratePayoutClosings = "GeneratePayoutClosings";
    public const string ApprovePayoutClosing = "ApprovePayoutClosing";
    public const string MarkPayoutClosingAsPaid = "MarkPayoutClosingAsPaid";
    public const string DiscardPayoutClosing = "DiscardPayoutClosing";
    public const string HoldPayout = "HoldPayout";
    public const string ReleaseHeldPayout = "ReleaseHeldPayout";

    public const string RegisterPatient = "RegisterPatient";

    public const string DataChange = "DataChange";
    public const string ViewAuditLog = "ViewAuditLog";
    public const string AuditRetentionPurge = "AuditRetentionPurge";
}