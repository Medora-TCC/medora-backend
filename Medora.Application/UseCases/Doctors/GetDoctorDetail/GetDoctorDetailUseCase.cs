using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Shared;

namespace Medora.Application.UseCases.Doctors.GetDoctorDetail;

public class GetDoctorDetailUseCase(
    IDoctorQueries doctorQueries,
    TeleconsultationPriceHelper priceHelper,
    TimeProvider timeProvider)
{
    public async Task<GetDoctorDetailOutput> GetDoctorDetail(GetDoctorDetailInput input)
    {
        var row = await doctorQueries.GetDoctorDetail(input.DoctorId)
            ?? throw new NotFoundException("Médico não encontrado.");

        return new GetDoctorDetailOutput(
            row.DoctorId,
            row.DoctorName,
            string.IsNullOrWhiteSpace(row.Specialties)
                ? []
                : row.Specialties.Split(", ", StringSplitOptions.RemoveEmptyEntries),
            ToAddress(row),
            row.InPerson,
            row.Online,
            row.TotalConsultations,
            row.Online ? priceHelper.WithDefault(row.TeleconsultationPrice) : null,
            row.RatingAverage,
            row.RatingCount,
            row.HasPhoto,
            row.PhotoVersion,
            row.VerificationDate,
            CredentialVerification.BadgeAt(row.VerificationDate, timeProvider.GetUtcNow().UtcDateTime));
    }

    private static DoctorAddressOutput? ToAddress(DoctorDetailQuery row) =>
        row.Street is null
            ? null
            : new DoctorAddressOutput(
                row.Street,
                row.Number!,
                row.Neighborhood!,
                row.City!,
                row.State!,
                row.PostalCode!,
                string.IsNullOrWhiteSpace(row.Complement) ? null : row.Complement);
}
