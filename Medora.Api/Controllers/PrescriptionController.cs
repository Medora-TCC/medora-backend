using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.Prescriptions.GetPdf;
using Medora.Application.UseCases.Prescriptions.Issue;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize(Policy = "Doctor")]
public class PrescriptionController(
    IssuePrescriptionUseCase issueUseCase,
    GetPrescriptionPdfUseCase getPdfUseCase
) : ControllerBase
{
    // TODO: mesma coisa do DoctorScheduleController
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpPost("api/medical-records/{medicalRecordId:long}/prescriptions")]
    [Audit(AuditProcesses.IssuePrescription, ResourceType = "MedicalRecord", ResourceIdRouteKey = "medicalRecordId", Critical = true)]
    public async Task<ActionResult<IssuePrescriptionOutput>> Issue(long medicalRecordId, [FromBody] IssuePrescriptionRequest request, CancellationToken cancellationToken)
    {
        var output = await issueUseCase.Execute(
            new IssuePrescriptionInput(medicalRecordId, CurrentUserId, request.ContentText, request.ValidForDays, request.Mode),
            cancellationToken);

        return Ok(output);
    }

    [HttpGet("api/prescriptions/{publicId:guid}/pdf")]
    [Audit(AuditProcesses.ViewPrescription, ResourceType = "Prescription", ResourceIdRouteKey = "publicId")]
    public async Task<ActionResult<GetPrescriptionPdfOutput>> GetPdf(Guid publicId, CancellationToken cancellationToken)
    {
        var output = await getPdfUseCase.Execute(new GetPrescriptionPdfInput(CurrentUserId, publicId), cancellationToken);

        return Ok(output);
    }
}
