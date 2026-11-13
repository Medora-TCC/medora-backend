using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Audit;

public static class AuditTrailPolicy
{
    public static readonly HashSet<string> AuditedEntities =
    [
        "User", "Person", "Doctor", "Patient", "Foreigner",
        "Appointment", "TeleAppointment", "UserConsent",
        "Payment", "PayoutClosing", "DoctorPixKey",
        "MedicalRecord", "Prescription", "Signature",
        "RqeDoctor",
    ];

    private static readonly HashSet<string> FieldsWithValues =
    [
        "Status", "Type", "Priority", "Reason",
        "Amount", "Price", "TeleconsultationPrice", "Installments",
        "StartDateTime", "EndDateTime", "StartDate", "EndDate",
        "CapturedAt", "PaidAt", "DeletedAt",
        "IsActive", "IsEmailVerified",
    ];

    private static readonly HashSet<string> IgnoredFields = ["CreatedAt", "UpdatedAt"];

    public static bool IsIgnored(string field) => IgnoredFields.Contains(field);

    public static bool CanRecordValue(string field) => FieldsWithValues.Contains(field);
}
