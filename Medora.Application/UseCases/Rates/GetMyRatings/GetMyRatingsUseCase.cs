using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Rates.GetMyRatings;

// O app mostra "Editar avaliação" com as estrelas já marcadas, mesmo depois de reaberto
public class GetMyRatingsUseCase(IRateQueries rateQueries)
{
    public Task<IReadOnlyList<MyRatingOutput>> Execute(Guid userId) => rateQueries.GetPatientRatesAsync(userId);
}
