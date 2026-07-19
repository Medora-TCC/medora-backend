using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Enums;

public enum TableName
{
    None = 0,
    Users = 1,
    People = 2,
    ForeignerDetails = 3,
    Doctors = 4,
    Patients = 5,
    LegalGuardians = 6,
    DoctorHealthInsurances = 7,
    HealthInsurance = 8,
    Notifications = 9,
    ProfessionalRegistrations = 10,
    RqeDoctors = 11,
    Specialty = 12,
    DoctorScheduleRule = 13,
    Appointments = 14,
    TeleAppointmentDetails = 15,
    MedicalRecords =16,
    Prescriptions = 17,
    ConsentTerms = 18,
    UserConsents = 19,
    Roles = 20,
    UserRoles = 21
}
