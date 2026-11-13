using Medora.Api.Filters;
using Medora.Application.UseCases.Signatures;
using Medora.Application.UseCases.Signatures.AuthorizeSignature;
using Medora.Application.UseCases.Signatures.ListDoctorSignatures;
using Medora.Application.UseCases.Signatures.RetrySignature;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[ApiController]
[Authorize(Policy = "Doctor")]
public class SignatureController(
    AuthorizeSignatureUseCase authorizeUseCase,
    RetrySignatureUseCase retryUseCase,
    ListDoctorSignaturesUseCase listUseCase
) : ControllerBase
{
    // TODO: mesma coisa do DoctorScheduleController
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpGet("api/signatures/me")]
    public async Task<ActionResult<ListDoctorSignaturesOutput>> ListMine(
        [FromQuery] SignatureStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var output = await listUseCase.Execute(
            new ListDoctorSignaturesInput(CurrentUserId, status, page, pageSize), cancellationToken);

        return Ok(output);
    }

    [HttpPost("api/signatures/{id:long}/authorize")]
    [Audit(AuditProcesses.SignDocument, ResourceType = "Signature", ResourceIdRouteKey = "id", Critical = true)]
    public async Task<ActionResult<SignatureActionOutput>> Authorize(long id, CancellationToken cancellationToken)
    {
        var output = await authorizeUseCase.Execute(new AuthorizeSignatureInput(CurrentUserId, id), cancellationToken);

        return Ok(output);
    }

    [HttpPost("api/signatures/{id:long}/retry")]
    public async Task<ActionResult<SignatureActionOutput>> Retry(long id, CancellationToken cancellationToken)
    {
        var output = await retryUseCase.Execute(new RetrySignatureInput(CurrentUserId, id), cancellationToken);

        return Ok(output);
    }
}
