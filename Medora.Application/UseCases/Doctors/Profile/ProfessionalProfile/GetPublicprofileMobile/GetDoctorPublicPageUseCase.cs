using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile.Response;
using Medora.Domain.Enums;
using Medora.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;

public class GetDoctorPublicPageUseCase(
    IDoctorQueries doctorQueries, 
    IRateQueries rateQueries,
    ISpecialtyQueries specialtyQueries,
    TimeProvider timeProvider)
{
    private const string NonSpecialistDisclaimer = "NÃO ESPECIALISTA";

    public async Task<DoctorPublicPageResponse> Execute(Guid doctorId, bool requireApproved = true)
    {
        var header = await doctorQueries.GetPublicDoctorHeader(doctorId);
        if (header is null || (requireApproved && !CredentialVerification.IsPubliclyVisible(header.Status, header.VerificationDate)))
            throw new NotFoundException("Médico não encontrado.");

        var registrationsTask = doctorQueries.GetProfessionalRegistrations(doctorId);
        var specialtiesTask = specialtyQueries.GetMainSpecialties(doctorId);
        var profileTask = doctorQueries.GetPublicProfile(doctorId);
        var ratingTask = rateQueries.GetRatesAverageAndTotalAsync(header.UserId);
        var modalitiesTask = doctorQueries.GetAvailableModalities(doctorId);
        var addressTask = doctorQueries.GetDoctorAddress(doctorId);

        await Task.WhenAll(registrationsTask, specialtiesTask, profileTask, ratingTask, modalitiesTask, addressTask);

        var profile = profileTask.Result;
        var modalities = modalitiesTask.Result;

        return new DoctorPublicPageResponse(
            Id: header.DoctorId,
            Name: header.FullName,
            Registrations: registrationsTask.Result,
            Specialties: specialtiesTask.Result,
            Bio: profile.Bio,
            Languages: profile.Languages,
            Rating: ratingTask.Result,
            Modalities: new PublicModalities(
                InPerson: modalities.Contains(AvailabilityType.InPerson),
                Telemedicine: modalities.Contains(AvailabilityType.Online)),
            TeleconsultationPrice: header.TeleconsultationPrice,
            Address: addressTask.Result,
            Educations: profile.Educations.Select(ToPublic).ToList(),
            Experiences: profile.Experiences.Select(ToPublic).ToList(),
            VerificationDate: header.VerificationDate,
            VerificationBadge: CredentialVerification.BadgeAt(header.VerificationDate, timeProvider.GetUtcNow().UtcDateTime));
    }

    public async Task<DoctorPublicPageResponse> ExecuteForOwner(Guid userId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        return await Execute(doctor.DoctorId, requireApproved: false);
    }

    private static PublicEducationItem ToPublic(EducationItem e) => new(
        e.Id, e.Type, e.Course, e.Institution,
        ToMonth(e.StartDate), ToMonthOrNull(e.EndDate),
        e.Type == EducationType.LatoSensu ? NonSpecialistDisclaimer : null);

    private static PublicExperienceItem ToPublic(ExperienceItem x) => new(
        x.Id, x.Position, x.Organization, x.Location,
        ToMonth(x.StartDate), ToMonthOrNull(x.EndDate), x.Description);

    private static string ToMonth(DateOnly date) => date.ToString("yyyy-MM");

    private static string? ToMonthOrNull(DateOnly? date) => date is { } d ? ToMonth(d) : null;
}