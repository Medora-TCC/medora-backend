using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Shared;

namespace Medora.Application.UseCases.Doctors.ListDoctors;

public class ListDoctorsUseCase(
    IValidator<ListDoctorsInput> validator,
    IDoctorQueries doctorQueries,
    TeleconsultationPriceHelper priceHelper,
    TimeProvider timeProvider)
{
    public const int MaxResults = 100;

    public async Task<List<DoctorListItemOutput>> ListDoctors(ListDoctorsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var rows = await doctorQueries.ListDoctors(input.Latitude, input.Longitude, MaxResults);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return rows.Select(row => ToOutput(row, now)).ToList();
    }

    private DoctorListItemOutput ToOutput(DoctorListItemQuery row, DateTime now) =>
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
            row.HasPhoto,
            row.PhotoVersion,
            row.VerificationDate,
            CredentialVerification.BadgeAt(row.VerificationDate, now));
}
