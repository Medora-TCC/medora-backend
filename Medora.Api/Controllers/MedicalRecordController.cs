using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.MedicalRecords;
using Medora.Application.UseCases.MedicalRecords.Finalize;
using Medora.Application.UseCases.MedicalRecords.GetByAppointment;
using Medora.Application.UseCases.MedicalRecords.GetByPatient;
using Medora.Application.UseCases.MedicalRecords.GetPdf;
using Medora.Application.UseCases.MedicalRecords.SaveDraft;
using Medora.Domain.Constants;
using Medora.Application.UseCases.MedicalRecords.Search;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize(Policy = "Doctor")]
public class MedicalRecordController(
    GetMedicalRecordByAppointmentUseCase getByAppointmentUseCase,
    GetMedicalRecordByPatientUseCase getByPatientUseCase,
    SaveMedicalRecordDraftUseCase saveDraftUseCase,
    FinalizeMedicalRecordUseCase finalizeUseCase,
    GetMedicalRecordPdfUseCase getPdfUseCase,
    SearchMedicalRecordsUseCase searchUseCase
) : ControllerBase
{
    // TODO: mesma coisa do DoctorScheduleController
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpGet("api/appointments/{appointmentId:long}/medical-record")]
    [Audit(AuditProcesses.ViewMedicalRecord, ResourceType = "Appointment", ResourceIdRouteKey = "appointmentId")]
    public async Task<ActionResult<AppointmentMedicalRecordOutput>> GetByAppointment(long appointmentId, CancellationToken cancellationToken)
    {
        var output = await getByAppointmentUseCase.Execute(new GetMedicalRecordByAppointmentInput(CurrentUserId, appointmentId), cancellationToken);

        return Ok(output);
    }

    [HttpPut("api/appointments/{appointmentId:long}/medical-record")]
    [Audit(AuditProcesses.UpdateMedicalRecord, ResourceType = "Appointment", ResourceIdRouteKey = "appointmentId")]
    public async Task<ActionResult<MedicalRecordOutput>> SaveDraft(long appointmentId, [FromBody] SaveMedicalRecordRequest request, CancellationToken cancellationToken)
    {
        var output = await saveDraftUseCase.Execute(new SaveMedicalRecordDraftInput(CurrentUserId, appointmentId, request.ContentJson), cancellationToken);

        return Ok(output);
    }

    [HttpPost("api/medical-records/{id:long}/finalize")]
    [Audit(AuditProcesses.FinalizeMedicalRecord, ResourceType = "MedicalRecord", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<ActionResult<FinalizeMedicalRecordOutput>> Finalize(
        long id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FinalizeMedicalRecordRequest? request,
        CancellationToken cancellationToken)
    {
        var output = await finalizeUseCase.Execute(new FinalizeMedicalRecordInput(id, CurrentUserId, request?.Mode ?? SigningMode.Automatic), cancellationToken);

        return Ok(output);
    }

    [HttpGet("api/medical-records/patient/{patientId:guid}/")]
    [Audit(AuditProcesses.ViewMedicalRecord, ResourceType = "Patient", ResourceIdRouteKey = "patientId")]
    public async Task<ActionResult<IEnumerable<PatientMedicalRecordOutput>>> GetByPatient(Guid patientId, CancellationToken cancellationToken)
    {
        var records = await getByPatientUseCase.GetMedicalRecordsByPatientId(patientId, CurrentUserId);

        return Ok(records);
    }

    [HttpGet("api/medical-records/search")]
    public async Task<ActionResult<SearchMedicalRecordsOutput>> Search([FromQuery] SearchMedicalRecordsRequest request, CancellationToken cancellationToken)
    {
        var output = await searchUseCase.Execute(
            new SearchMedicalRecordsInput(
                CurrentUserId,
                request.Page,
                request.PageSize,
                request.Name,
                request.Cpf,
                request.Status,
                request.DateFrom,
                request.DateTo),
            cancellationToken);

        return Ok(output);
    }

    [HttpGet("api/medical-records/{id:long}/pdf")]
    [Audit(AuditProcesses.ViewMedicalRecord, ResourceType = "MedicalRecord", ResourceIdRouteKey = "id")]
    public async Task<ActionResult<GetMedicalRecordPdfOutput>> GetPdf(long id, CancellationToken cancellationToken)
    {
        var output = await getPdfUseCase.Execute(new GetMedicalRecordPdfInput(CurrentUserId, id), cancellationToken);

        return Ok(output);
    }
}
