namespace Medora.Application.Interfaces.Services.Telemedicine;

public interface IMediaConnectionService
{
    Task ConfirmAsync(long appoitmentId, Guid userId);
}