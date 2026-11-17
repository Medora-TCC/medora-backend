using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Admin.Users;

public class ManageUserAccessUseCase(
    IUserRepository userRepository,
    IRefreshTokenService refreshTokenService,
    ISessionRevocationStore sessionRevocation,
    IUnitOfWork unitOfWork)
{
    public async Task SetActive(Guid adminUserId, Guid targetUserId, bool isActive)
    {
        if (!isActive && adminUserId == targetUserId)
            throw new ArgumentException("Você não pode desativar a sua própria conta.");

        var user = await userRepository.GetById(targetUserId)
            ?? throw new NotFoundException("Usuário não encontrado.");

        if (isActive)
        {
            user.Reactivate();
            await unitOfWork.CommitAsync();
            return;
        }

        user.Deactivate();
        await unitOfWork.CommitAsync();

        await RevokeEverything(targetUserId);
    }

    public async Task RevokeSessions(Guid targetUserId)
    {
        _ = await userRepository.GetById(targetUserId)
            ?? throw new NotFoundException("Usuário não encontrado.");

        await RevokeEverything(targetUserId);
    }

    private async Task RevokeEverything(Guid userId)
    {
        await refreshTokenService.RevokeAllAsync(userId.ToString());
        await sessionRevocation.RevokeAllAsync(userId);
    }
}