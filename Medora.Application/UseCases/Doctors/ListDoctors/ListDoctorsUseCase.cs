using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Doctors.ListDoctors;

public class ListDoctorsUseCase(
    IValidator<ListDoctorsInput> validator,
    IDoctorQueries doctorQueries,
    TeleconsultationPriceHelper priceHelper)
{
    public const int MaxResults = 100;

    public async Task<List<DoctorListItemOutput>> ListDoctors(ListDoctorsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var rows = await doctorQueries.ListDoctors(input.Latitude, input.Longitude, MaxResults);

        return rows.Select(ToOutput).ToList();
    }

    private DoctorListItemOutput ToOutput(DoctorListItemQuery row) =>
        new(
            row.DoctorId,
            row.DoctorName,
            string.IsNullOrWhiteSpace(row.Specialties)
                ? []
                : row.Specialties.Split(", ", StringSplitOptions.RemoveEmptyEntries),
            row.City,
            row.State,
            row.InPerson,
            row.Online,
            row.DistanceMeters is null ? null : Math.Round(row.DistanceMeters.Value),
            row.Online ? priceHelper.WithDefault(row.TeleconsultationPrice) : null,
            row.RatingAverage,
            row.RatingCount,
            row.HasPhoto);
}
