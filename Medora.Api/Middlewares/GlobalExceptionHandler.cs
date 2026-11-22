using Medora.Api.Extensions;
using Medora.Api.Filters;
using Medora.Application.Exceptions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Middlewares;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    ICorsService corsService,
    ICorsPolicyProvider corsPolicyProvider) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        httpContext.Items[AuditItemKeys.Exception] = exception;
        var corsPolicy = await corsPolicyProvider.GetPolicyAsync(httpContext, "Politica");
        if (corsPolicy is not null)
        {
            var corsResult = corsService.EvaluatePolicy(httpContext, corsPolicy);
            corsService.ApplyResult(corsResult, httpContext.Response);
        }

        var problemDetails = new ProblemDetails()
        {
            Instance = httpContext.Request.Path,
        };

        if (exception is ArgumentException)
        {
            problemDetails.Title = "Erro de argumento";
            problemDetails.Status = StatusCodes.Status400BadRequest;
            problemDetails.Type = "argument_error";
            problemDetails.Detail = exception.Message;
        }
        else if (exception is FluentValidation.ValidationException validationException)
        {
            problemDetails.Title = "Erro de validação";
            problemDetails.Status = StatusCodes.Status400BadRequest;
            problemDetails.Detail = "Um ou mais erros de validação ocorreram";
            problemDetails.Type = "validation_error";
            problemDetails.Extensions["Erros"] = validationException.Errors.Select(e => e.ErrorMessage);
        }
        else if (exception is UnauthorizedAccessException)
        {
            problemDetails.Title = "Acesso negado";
            problemDetails.Status = StatusCodes.Status401Unauthorized;
            problemDetails.Type = "unauthorized";
            problemDetails.Detail = "Você não tem permissão para acessar este recurso";
        }
        else if (exception is AccountInactiveException)
        {
            problemDetails.Status = StatusCodes.Status403Forbidden;
            problemDetails.Title = "Conta desativada";
            problemDetails.Type = "account_inactive";
            problemDetails.Detail = "Esta conta foi desativada. Fale com o suporte do Medora.";
        }
        else if (exception is MfaValidationFailureException)
        {
            problemDetails.Status = StatusCodes.Status403Forbidden;
            problemDetails.Title = "Falha ao verificar MFA";
            problemDetails.Type = "mfa_verification_failure";
        }
        else if (exception is MfaRequiredException mfaRequiredException)
        {
            problemDetails.Status = StatusCodes.Status403Forbidden;
            problemDetails.Title = "MFA necessário";
            problemDetails.Type = "mfa_required";
            problemDetails.Detail = "Autenticação de dois fatores necessária.";

            problemDetails.Extensions.Add("mfa_token", mfaRequiredException.MfaToken);

            if (mfaRequiredException.IsAuth)
            {
                httpContext.Response.WriteMfaTokenCookie(mfaRequiredException.MfaToken);
            }
        }
        else if (exception is MfaIncorrectTokenException)
        {
            problemDetails.Status = StatusCodes.Status403Forbidden;
            problemDetails.Title = "Token MFA Inválido";
            problemDetails.Type = "mfa_incorrect_token";
        }
        else if (exception is ConflictException conflictException)
        {
            problemDetails.Title = "Conflito";
            problemDetails.Status = StatusCodes.Status409Conflict;
            problemDetails.Detail = conflictException.Message;
            problemDetails.Type = "conflict";
            problemDetails.Extensions["Conflitos"] = conflictException.Details;
        }
        else if (exception is PaymentFailedException paymentFailedException)
        {
            problemDetails.Title = "Falha no pagamento";
            problemDetails.Status = StatusCodes.Status422UnprocessableEntity;
            problemDetails.Type = "payment_failed";
            problemDetails.Detail = paymentFailedException.Message;

            if (paymentFailedException.GatewayReason is not null)
                problemDetails.Extensions["Motivo"] = paymentFailedException.GatewayReason;
        }
        else if (exception is NotFoundException notFoundException)
        {
            problemDetails.Title = "Não encontrado";
            problemDetails.Status = StatusCodes.Status404NotFound;
            problemDetails.Type = "not_found";
            problemDetails.Detail = notFoundException.Message;
        }

        else
        {
            logger.LogError(exception, "Erro interno do servidor");

            problemDetails.Title = "Erro interno do servidor";
            problemDetails.Status = StatusCodes.Status500InternalServerError;
            problemDetails.Type = "internal_server_error";
            problemDetails.Detail = "Ocorreu um erro inesperado. Tente novamente mais tarde.";
            logger.LogError(exception, "Erro interno do servidor");
        }

        httpContext.Items[AuditItemKeys.ErrorCode] = problemDetails.Type;

        httpContext.Response.StatusCode = problemDetails.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}