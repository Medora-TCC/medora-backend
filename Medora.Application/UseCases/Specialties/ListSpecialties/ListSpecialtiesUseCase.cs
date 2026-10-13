using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Specialties.ListSpecialties;

public class ListSpecialtiesUseCase(ISpecialtyQueries specialtyQueries)
{
    public async Task<List<SpecialtyOutput>> ListSpecialties() =>
        await specialtyQueries.ListSpecialties();
}
