using Medora.Api.Configuration;
using Medora.Api.Contracts;
using Medora.Application.UseCases.Prescriptions.ItiValidator;
using Medora.Application.UseCases.Prescriptions.Verify;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Medora.Api.Controllers;

/// <summary>
/// Para onde o QR Code impresso na receita aponta.
///
/// Quem confere uma receita é a farmácia, que não tem conta no Medora ((por isso AllowAnonymous). 
///
/// Duas rotas:
///
/// - <c>GET /prescriptions/{id}</c> entrega o arquivo para o aplicativo do ITI conferir.
/// - <c>GET /prescriptions/{id}/verification</c> mostra o que o certificado diz, direto.
/// </summary>
[ApiController]
[AllowAnonymous]
[RequireHttps]
[Route("prescriptions")]
[EnableRateLimiting(RateLimitPolicies.PrescriptionLookup)]
public class PrescriptionValidatorController(ResolveSignedPrescriptionUseCase resolve, VerifyPrescriptionUseCase verify, IConfiguration configuration) : ControllerBase
{
    private const string ItiFormat = "application/validador-iti+json";

    [HttpGet("{publicId:guid}")]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        // A especificação escreve este parâmetro de dois jeitos: `_format` na tabela do
        // item 9.1 e `format` no exemplo do 9.2.2. Aceitamos os dois. 
        var format = Request.Query["_format"].FirstOrDefault() ?? Request.Query["format"].FirstOrDefault();

        if (!string.Equals(format, ItiFormat, StringComparison.OrdinalIgnoreCase))
        {
            var portal = configuration["Signatures:PatientPortalUrl"];

            if (string.IsNullOrWhiteSpace(portal))
            {
                throw new InvalidOperationException(
                    "Signatures:PatientPortalUrl não está configurado; não há para onde " +
                    "redirecionar o paciente.");
            }

            return Redirect($"{portal.TrimEnd('/')}/prescriptions/{publicId}");
        }

        var result = await resolve.Execute(
            new ResolveSignedPrescriptionInput(publicId, Request.Query["_secretCode"].FirstOrDefault()),
            cancellationToken);

        return result.Outcome switch
        {
            ResolveOutcome.Ok => Ok(ItiValidatorResponse.ForSingleFile(result.DownloadUrl!)),
            ResolveOutcome.Unauthorized => Unauthorized(),
            _ => NotFound()
        };
    }

    [HttpGet("{publicId:guid}/verification")]
    public async Task<IActionResult> Verify(Guid publicId, CancellationToken cancellationToken)
    {
        var (outcome, report) = await verify.Execute(
            publicId, Request.Query["_secretCode"].FirstOrDefault(), cancellationToken);

        return outcome switch
        {
            ResolveOutcome.Ok => Ok(report),
            ResolveOutcome.Unauthorized => Unauthorized(),

            ResolveOutcome.IntegrityMismatch => Conflict(new
            {
                mensagem = "O documento armazenado não corresponde ao resumo registrado " +
                           "quando a assinatura foi coletada. Nenhum laudo é emitido."
            }),

            _ => NotFound()
        };
    }
}
