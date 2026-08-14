namespace Medora.Application.Interfaces.Services.Telemedicine;

public interface IMediaPulseService
{
    Task ReceivePulseAsync(long appoitmentId, Guid userId);
}