using Medora.Application.UseCases.Doctors.Dashboard.Dtos;
using Medora.Application.UseCases.Doctors.Verification;
using Medora.Application.UseCases.Doctors.GetDoctorDetail;
using Medora.Application.UseCases.Doctors.ListDoctors;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;
using Medora.Application.UseCases.Doctors.SearchNearby;
using Medora.Domain.Enums;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IDoctorQueries
{
    public Task<Guid?> GetDoctorIdByUserId(Guid userId);

    Task<ContextDoctor?> GetContextDoctorByUserId(Guid userId);
    public Task<IReadOnlyList<DoctorProximityQuery>> GetDoctorsNearby(
        double latitude,
        double longitude,
        double radiusMeters);
    public Task<List<DoctorListItemQuery>> ListDoctors(double? latitude, double? longitude, int maxResults);
    public Task<DoctorDetailQuery?> GetDoctorDetail(Guid doctorId);

    Task<List<ProfessionalRegistrationItem>> GetProfessionalRegistrations(Guid doctorId);

    Task<PublicProfileResponse> GetPublicProfile(Guid doctorId);

    Task<PublicDoctorHeader?> GetPublicDoctorHeader(Guid doctorId);

    Task<List<AvailabilityType>> GetAvailableModalities(Guid doctorId);

    Task<PublicAddressItem?> GetDoctorAddress(Guid doctorId);

    Task<DoctorVerificationState?> GetVerificationState(Guid doctorId);
}
