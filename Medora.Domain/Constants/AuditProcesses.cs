using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Constants;

public static class AuditProcesses
{
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string EnterTeleconsultation = "EnterTeleconsultation";
    public const string AcceptTelemedicineConsent = "AcceptTelemedicineConsent";
    public const string ViewMedicalRecord = "ViewMedicalRecord";
    public const string UpdateMedicalRecord = "UpdateMedicalRecord";
    public const string CapturePayment = "CapturePayment";
    public const string RefundPayment = "RefundPayment";
    public const string ViewAuditLog = "ViewAuditLog";
}
