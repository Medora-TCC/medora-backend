using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.RemoveBlock;

public class RemoveBlockUseCase(
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    public async Task RemoveBlock(RemoveBlockInput input)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var block = await doctorScheduleRepository.GetByIdAsync(input.BlockId, doctorId)
                    ?? throw new NotFoundException("Bloqueio não encontrado.");

        if (block.RuleType is not RuleType.Blocked)
            throw new NotFoundException("Bloqueio não encontrado.");

        var blockedDate = block.SpecificDate;

        doctorScheduleRepository.Remove(block);

        await unitOfWork.CommitAsync();

        if (blockedDate is not null)
            await availabilityCache.InvalidateDay(doctorId, blockedDate.Value);
    }
}
