using Medora.Api.Filters;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose;
using Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked;
using Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked.dtos;
using Medora.Application.UseCases.Doctors.Dashboard;
using Medora.Application.UseCases.Doctors.GetDoctorDetail;
using Medora.Application.UseCases.Doctors.ListDoctors;
using Medora.Application.UseCases.Doctors.Profile.Formation;
using Medora.Application.UseCases.Doctors.Profile.Formation.AddEducationUseCase;
using Medora.Application.UseCases.Doctors.Profile.Formation.RemoveEducationUseCase;
using Medora.Application.UseCases.Doctors.Profile.Formation.UpdateEducationUseCase;
using Medora.Application.UseCases.Doctors.Profile.GetCrm;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Doctors.Profile.OfficeAddress;
using Medora.Application.UseCases.Doctors.Profile.PersonalData;
using Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile.Response;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.PatchProfile;
using Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ComplementaryUpdate;
using Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ContactUpdate;
using Medora.Application.UseCases.Doctors.Profile.UpdateProfile.Foreigner;
using Medora.Application.UseCases.Doctors.Register;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Application.UseCases.Doctors.SearchNearby;
using Medora.Application.UseCases.Doctors.WeekFlow;
using Medora.Application.UseCases.Doctors.WeekFlow.dtos;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Medora.Application.UseCases.Doctors.CorrectRegistration;
using Medora.Application.UseCases.Doctors.RegistrationVerification;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class DoctorController(
    RegisterDoctorUseCase registerDoctor,
    ListDoctorsUseCase listDoctors,
    GetDoctorDetailUseCase getDoctorDetail,
    IDoctorQueries doctorQueries,
    GetRqesUseCase getRqesUseCase,
    UpdateRqesRankedUseCase updateRqesRanked,
    GetDoctorDashboardUseCase getDoctorDashboardUseCase,
    GetWeekFlowUseCase getWeekFlowUseCase,
    GetProfessionalDataUseCase getProfessionalDataUseCase,
    GetPersonalDataUseCase getPersonalDataUseCase,
    UpdateContactUseCase updateContactUseCase,
    UpdateComplementaryUseCase updateComplementaryUseCase,
    UpdatePassportUseCase updatePassportUseCase,
    GetPublicProfileUseCase getPublicProfileUseCases,
    UpdateAboutUseCase updateAboutUseCase,
    AddEducationUseCase addEducationUseCase,
    UpdateEducationUseCase updateEducationUseCase,
    RemoveEducationUseCase removeEducationUseCase,
    GetDoctorPublicPageUseCase getDoctorPublicPageUseCase,
    GetVerificationStatusUseCase getVerificationStatusUseCase,
    CorrectDoctorRegistrationUseCase correctRegistration,
    GetDoctorAddressUseCase getDoctorAddressUseCase,
    UpdateDoctorAddressUseCase updateDoctorAddressUseCase,
    TimeProvider timeProvider) : ControllerBase
{

    [ProducesResponseType(typeof(GetDoctorDetailOutput), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetDoctorDetailOutput>> GetDetail(Guid id)
    {
        var output = await getDoctorDetail.GetDoctorDetail(new GetDoctorDetailInput(id));

        return Ok(output);
    }

    /// <summary>Página pública do médico para o app do paciente: registro, especialidades com RQE, avaliação e currículo.</summary>
    [ProducesResponseType(typeof(DoctorPublicPageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [AllowAnonymous]
    [HttpGet("{id:guid}/public-page")]
    public async Task<ActionResult<DoctorPublicPageResponse>> GetPublicPage(Guid id) =>
        Ok(await getDoctorPublicPageUseCase.Execute(id));

    [ProducesResponseType(typeof(List<DoctorListItemOutput>), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<DoctorListItemOutput>>> List(
        [FromQuery] double? latitude,
        [FromQuery] double? longitude)
    {
        var output = await listDoctors.ListDoctors(new ListDoctorsInput(latitude, longitude));

        return Ok(output);
    }

    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> RegisterDoctor([FromBody] DoctorRegistration dto)
    {
        var doctorResponse = await registerDoctor.Register(dto);
        return Accepted(new { Message = "Cadastro recebido! Estamos validando seu CRM.", Data = doctorResponse });
    }

    [HttpGet("me/verification-status")]
    [Authorize(Roles = "DOCTOR")]
    public async Task<IActionResult> GetVerificationStatus(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new UnauthorizedAccessException();
 
        var status = await getVerificationStatusUseCase.Execute(Guid.Parse(userId), ct);
 
        return status is null ? NotFound() : Ok(status);
    }
 
    /// <summary>
    /// Corrige o CRM (e, se necessário, o nome) de um cadastro rejeitado e reenfileira a verificação.
    /// 202: o resultado sai por e-mail e aparece em GET me/verification-status.
    /// </summary>
    [HttpPost("me/verification/correction")]
    [Authorize(Roles = "DOCTOR")]
    public async Task<IActionResult> CorrectRegistration(
        [FromBody] CorrectRegistrationInput request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? throw new UnauthorizedAccessException();
 
        var response = await correctRegistration.Execute(Guid.Parse(userId), request, ct);
 
        return Accepted(response);
    }

    [ProducesResponseType(typeof(IReadOnlyList<DoctorNearbyOutput>), StatusCodes.Status200OK)]
    [AllowAnonymous]
    [HttpGet("nearby")]
    public async Task<ActionResult<IReadOnlyList<DoctorNearbyOutput>>> GetNearby(
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        [FromQuery] double? radiusMeters)
    {
        const double maxRadiusMeters = 50_000;

        if (latitude is null || longitude is null || radiusMeters is null)
            throw new ArgumentException("Latitude, longitude e raio são obrigatórios.");

        if (!double.IsFinite(latitude.Value) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), "A latitude deve estar entre -90 e 90.");

        if (!double.IsFinite(longitude.Value) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), "A longitude deve estar entre -180 e 180.");

        if (!double.IsFinite(radiusMeters.Value) || radiusMeters is <= 0 or > maxRadiusMeters)
            throw new ArgumentOutOfRangeException(nameof(radiusMeters), "O raio deve ser maior que zero e no máximo 50000 metros.");

        var doctors = await doctorQueries.GetDoctorsNearby(latitude.Value, longitude.Value, radiusMeters.Value);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return Ok(doctors.Select(doctor => DoctorNearbyOutput.From(doctor, now)).ToList());
    }

    [ProducesResponseType(typeof(IReadOnlyList<DoctorProximityQuery>), StatusCodes.Status200OK)]
    [Authorize(Policy = "Doctor")]
    [HttpGet("me/rqes")]
    public async Task<IActionResult> GetDoctorRqesToChoose()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Ok(await getRqesUseCase.Execute(userId));
    }

    [HttpPatch("me/rqes/priorities")]
    [Authorize(Policy = "Doctor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateRankedRqes([FromBody] UpdateRqePrioritiesRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateRqesRanked.Execute(Guid.Parse(userId), request.SpecialtyIds);

        return NoContent();
    }

    [HttpGet("me/dashboard")]
    [Authorize(Policy = "Doctor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetInfoDashboard()
    {
        var doctorId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        var dashboard = await getDoctorDashboardUseCase.Execute(Guid.Parse(doctorId));
        return Ok(dashboard);
    }

    [HttpGet("me/dashboard/weekly-flow")]
    [Authorize(Policy = "Doctor")]
    [ProducesResponseType(typeof(WeekFlowResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWeekFlow([FromQuery] WeekFlowPeriod period = WeekFlowPeriod.Last7Days)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getWeekFlowUseCase.Execute(Guid.Parse(userId), period));
    }

    [HttpGet("me/professional-data")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(ProfessionalDataResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfessionalData()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getProfessionalDataUseCase.Execute(Guid.Parse(userId)));
    }

    [HttpGet("me/personal-data")]
    [Audit(AuditProcesses.ViewPersonalData)]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(PersonalDataResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPersonalData()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getPersonalDataUseCase.Execute(Guid.Parse(userId)));
    }

    [HttpPatch("me/personal-data/contact")]
    [Audit(AuditProcesses.UpdatePersonalData)]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateContact([FromBody] UpdateContactRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateContactUseCase.Execute(Guid.Parse(userId), request);
        return NoContent();
    }

    [HttpPatch("me/personal-data/complementary")]
    [Audit(AuditProcesses.UpdatePersonalData)]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateComplementary([FromBody] UpdateComplementaryRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateComplementaryUseCase.Execute(Guid.Parse(userId), request);
        return NoContent();
    }

    [HttpPatch("me/personal-data/passport")]
    [Audit(AuditProcesses.UpdatePersonalData)]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdatePassport([FromBody] UpdatePassportRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updatePassportUseCase.Execute(Guid.Parse(userId), request);
        return NoContent();
    }

    [HttpGet("me/address")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(DoctorAddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetAddress()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        var address = await getDoctorAddressUseCase.Execute(Guid.Parse(userId));
        return address is null ? NoContent() : Ok(address);
    }

    [HttpPut("me/address")]
    [Audit(AuditProcesses.UpdatePersonalData)]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(DoctorAddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateAddress([FromBody] DoctorAddressRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await updateDoctorAddressUseCase.Execute(Guid.Parse(userId), request));
    }

    [HttpGet("me/public-profile")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(PublicProfileResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPublicProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getPublicProfileUseCases.Execute(Guid.Parse(userId)));
    }

    [HttpPatch("me/public-profile/about")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateAbout([FromBody] UpdateAboutRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateAboutUseCase.Execute(Guid.Parse(userId), request);
        return NoContent();
    }

    [HttpPost("me/educations")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddEducation([FromBody] EducationRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        var id = await addEducationUseCase.Execute(Guid.Parse(userId), request);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPut("me/educations/{id:long}")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateEducation(long id, [FromBody] EducationRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateEducationUseCase.Execute(Guid.Parse(userId), id, request);
        return NoContent();
    }

    [HttpDelete("me/educations/{id:long}")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveEducation(long id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await removeEducationUseCase.Execute(Guid.Parse(userId), id);
        return NoContent();
    }

    [HttpGet("me/public-page")]
    [Authorize(Roles = "DOCTOR")]
    [ProducesResponseType(typeof(DoctorPublicPageResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyPublicPage()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getDoctorPublicPageUseCase.ExecuteForOwner(Guid.Parse(userId)));
    }
}
