using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.RemoveBlock;

public class RemoveBlockUseCase(
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IUnitOfWork unitOfWork)
{
    public async Task RemoveBlock(RemoveBlockInput input)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var block = await doctorScheduleRepository.GetByIdAsync(input.BlockId, doctorId)
                    ?? throw new NotFoundException("Bloqueio não encontrado.");

        if (block.RuleType is not RuleType.Blocked)
            throw new NotFoundException("Bloqueio não encontrado.");

        doctorScheduleRepository.Remove(block);

        await unitOfWork.CommitAsync();
    }
}
