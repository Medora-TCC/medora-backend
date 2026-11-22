using System.Globalization;
using System.Text;
using Medora.Application.Dtos.Verification;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Medora.Application.UseCases.Doctors;

namespace Medora.Application.UseCases.Doctors.BackgroundVerifyDoctor;

public class BackgroundVerifyDoctorUseCase(
    IDoctorVerificationRepository repository,
    ICouncilValidationService validationService,
    TimeProvider clock
)
{
    public async Task Verify(Guid doctorId, CancellationToken cancellationToken)
    {
        var data = await repository.GetVerificationDataAsync(doctorId, cancellationToken);
        
        if (data is null || data.VerificationStatus != VerificationStatus.Pending)
            return;

        var crmRegistrations = data.ProfessionalRegistration
            .Where(r => r.CouncilType == CouncilType.CRM)
            .DistinctBy(r => (r.CouncilNumber, r.CouncilState))
            .ToList();

        if (crmRegistrations.Count == 0)
        {
            await SaveAsync(doctorId, DoctorStatus.Rejected, cancellationToken);
            return;
        }
        
        var rqesToVerify = data.Rqes
            .Where(r => !string.IsNullOrWhiteSpace(r.RqeCode))
            .Select(r => (Specialty: NormalizeName(r.SpecialtyName), Code: NormalizeRqe(r.RqeCode!)))
            .ToList();

        var confirmedRqes = new HashSet<(string Specialty, string Code)>();
        var hasValidCrm = false;
        
        foreach (var registration in crmRegistrations)
        {
            var apiInfo = await validationService.ValidateCrmAndRqeAsync(
                registration.CouncilNumber,
                data.FullName,
                registration.CouncilState,
                cancellationToken);
            
            if (apiInfo is not { Situation: true })
                continue;

            hasValidCrm = true;

            foreach (var entry in apiInfo.Rqes)
            {
                if (TryParseRqe(entry, out var rqe))
                    confirmedRqes.Add(rqe);
            }
            
            if (rqesToVerify.All(confirmedRqes.Contains))
                break;
        }

        var status = hasValidCrm && rqesToVerify.All(confirmedRqes.Contains)
            ? DoctorStatus.Approved
            : DoctorStatus.Rejected; 
        
        await SaveAsync(doctorId, status, cancellationToken);
    }

    /// <summary>
    /// Chamado quando a consulta ao conselho não teve resposta conclusiva (timeout, 5xx, 429, falha de rede
    /// ou circuito aberto). Mantém o status do médico e a data da última verificação e agenda nova tentativa.
    /// </summary>
    public Task<InconclusiveVerificationResult?> RegisterInconclusive(Guid doctorId, CancellationToken cancellationToken) =>
        repository.SaveInconclusiveResultAsync(doctorId, clock.GetUtcNow().UtcDateTime, cancellationToken);

    private Task SaveAsync(Guid doctorId, DoctorStatus status, CancellationToken ct) =>
        repository.SaveConclusiveResultAsync(doctorId, status, clock.GetUtcNow().UtcDateTime, ct);
    
    private static bool TryParseRqe(string entry, out (string Specialty, string Code) rqe)
    {
        var index = entry.LastIndexOf(';');

        if (index < 0)
        {
            rqe = default;
            return false;
        }

        // Traduz o nome do CFM para o da tabela, senão "CIRURGIA GERAL" nunca confere com "CIRURGIÃO GERAL".
        var specialty = NormalizeName(CfmSpecialtyNames.ToTableName(entry[..index]));
        var code = NormalizeRqe(entry[(index + 1)..]);

        rqe = (specialty, code);
        return specialty.Length > 0 && code.Length > 0;
    }

    private static string NormalizeRqe(string value) =>
        value.Trim().TrimStart('0').ToUpperInvariant();
    
    private static string NormalizeName(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return string.Join(' ',
            builder.ToString()
                .ToUpperInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}