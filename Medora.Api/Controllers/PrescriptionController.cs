using System.Security.Claims;
using Medora.Api.Contracts;
using Medora.Application.UseCases.Prescriptions.GetPdf;
using Medora.Application.UseCases.Prescriptions.Issue;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    public async Task<ActionResult<IssuePrescriptionOutput>> Issue(long medicalRecordId, [FromBody] IssuePrescriptionRequest request, CancellationToken cancellationToken)
    {
        var output = await issueUseCase.Execute(
            new IssuePrescriptionInput(medicalRecordId, CurrentUserId, request.ContentText, request.ValidForDays, request.Mode),
            cancellationToken);

        return Ok(output);
    }

    [HttpGet("api/prescriptions/{publicId:guid}/pdf")]
    public async Task<ActionResult<GetPrescriptionPdfOutput>> GetPdf(Guid publicId, CancellationToken cancellationToken)
    {
        var output = await getPdfUseCase.Execute(new GetPrescriptionPdfInput(CurrentUserId, publicId), cancellationToken);

        return Ok(output);
    }
}
