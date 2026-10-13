using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.Rates.RateUpdateOrRegister;

public class UpdateOrRegisterRateUseCase(
    IPatientQueries patientQueries,
    IAppointmentQueries appointmentQueries,
    IRateRepository rateRepository,
    IUnitOfWork unitOfWork)
{
    public async Task Execute(Guid userId, Guid doctorId, short ratePoint)
    {
        var patientId = await patientQueries.GetPatientIdByUserId(userId)
            ?? throw new NotFoundException("Paciente não encontrado.");

        if (!await appointmentQueries.HasCompletedAppointment(doctorId, patientId))
            throw new ArgumentException("Você só pode avaliar médicos com quem já teve uma consulta concluída.");

        await rateRepository.Upsert(doctorId, patientId, ratePoint);

        await unitOfWork.CommitAsync();
    }
}
