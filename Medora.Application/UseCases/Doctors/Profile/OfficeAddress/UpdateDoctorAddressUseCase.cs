using FluentValidation;
using FluentValidation.Results;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

// Cria ou troca o endereço do consultório e busca as coordenadas dele (as mesmas usadas na busca por distância)
public class UpdateDoctorAddressUseCase(
    IDoctorRepository doctorRepository,
    IAddressRepository addressRepository,
    IGeocodingService geocodingService,
    IValidator<DoctorAddressRequest> validator,
    IUnitOfWork unitOfWork)
{
    public async Task<DoctorAddressResponse> Execute(Guid userId, DoctorAddressRequest request)
    {
        await validator.ValidateAndThrowAsync(request);

        var doctor = await doctorRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var location = await Geocode(request);

        var address = await addressRepository.GetForUpdateByDoctorIdAsync(doctor.Id);
        if (address is null)
        {
            address = new Address { DoctorId = doctor.Id };
            await addressRepository.AddAsync(address);
        }

        address.SetAddress(
            request.Street,
            request.Number,
            request.Neighborhood,
            request.City,
            request.State.ToUpperInvariant(),
            request.PostalCode,
            request.Complement ?? string.Empty);

        // sem coordenadas novas, as antigas apontariam para o endereço anterior
        if (location is null)
            address.ClearLocation();
        else
            address.SetLocation(location.Latitude, location.Longitude);

        await unitOfWork.CommitAsync();

        return DoctorAddressResponse.From(address);
    }

    // Endereço não encontrado é erro do usuário (400). Serviço fora do ar ou sem token não impede
    // de salvar: o endereço fica sem coordenadas, como no cadastro.
    private async Task<GeocodingResult?> Geocode(DoctorAddressRequest request)
    {
        GeocodingResult? result;
        try
        {
            result = await geocodingService.GeocodeAsync(new GeocodingAddress(
                request.Street,
                request.Number,
                request.Neighborhood,
                request.City,
                request.State,
                request.PostalCode,
                request.Complement));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or GeocodingUnavailableException)
        {
            return null;
        }

        return result ?? throw new ValidationException(
        [
            new ValidationFailure("Address", "Não foi possível encontrar o endereço informado.")
        ]);
    }
}
