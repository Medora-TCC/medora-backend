namespace Medora.Application.UseCases.MedicalRecords.Search;

public record SearchPatientOutput(
    Guid Id,
    string Name,
    string BirthDate,
    string Sex,
    string? Cpf);

public record SearchMedicalRecordSummaryOutput(
    long Id,
    long AppointmentId,
    string JsonContent,
    DateTime Date,
    bool IsFinalized,
    bool IsDeleted);

public record MedicalRecordSearchItemOutput(
    SearchPatientOutput PatientSummary,
    SearchMedicalRecordSummaryOutput MedicalRecord);

public record SearchMedicalRecordsOutput(
    IReadOnlyList<MedicalRecordSearchItemOutput> Items,
    int TotalCount,
    int Page,
    int PageSize);

public record MedicalRecordSearchFilter(
    Guid DoctorId,
    string? Name,
    string? Cpf,
    bool? IsFinalized,
    DateOnly? DateFrom,
    DateOnly? DateTo,
    int Offset,
    int Limit);

public record MedicalRecordSearchPage(
    IReadOnlyList<MedicalRecordSearchItemOutput> Items,
    int TotalCount);