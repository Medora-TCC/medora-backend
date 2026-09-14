using System.Security.Cryptography;
using Medora.Application.Interfaces.ApplicationServices.Security;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.UserBackupCodes.Create;

public class CreateBackupCodesUseCase(
    IMfaStepUpService mfaStepUpService,
    IUserBackupCodeRepository userBackupCodeRepository,
    IHashService hashService
)
{
    public async Task<CreateBackupCodesOutput> Create(CreateMfaBackupsCodesInput input)
    {
        if (input.UserId == null)
            throw new UnauthorizedAccessException();

        await mfaStepUpService.VerifyMfaStepUpTokenAsync(input.UserId, input.Token, MfaAction.CreateBackupCodes);

        var plainCodes = Enumerable.Range(0, 10)
            .Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLower())
            .ToList();

        var now = DateTime.UtcNow;

        var backupCodesToPersist = plainCodes.Select(code => new Domain.Models.UserBackupCodes
        {
            UserId = Guid.Parse(input.UserId),
            Code = hashService.HashString(code),
            IsUsed = false,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        await userBackupCodeRepository.AddRangeAsync(backupCodesToPersist);

        return new CreateBackupCodesOutput(plainCodes);
    }
}