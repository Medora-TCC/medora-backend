using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.Doctors.Profile.OfficeAddress;

public class GetDoctorAddressUseCase(IDoctorRepository doctorRepository, IAddressRepository addressRepository)
{
    // nulo quando o médico ainda não cadastrou endereço
    public async Task<DoctorAddressResponse?> Execute(Guid userId)
    {
        var doctor = await doctorRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var address = await addressRepository.GetByDoctorIdAsync(doctor.Id);

        return address is null ? null : DoctorAddressResponse.From(address);
    }
}
