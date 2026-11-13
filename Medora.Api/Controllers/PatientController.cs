using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Application.UseCases.Favorites;
using Medora.Application.UseCases.Patients.GetPayments;
using Medora.Application.UseCases.Patients.GetProfile;
using Medora.Application.UseCases.Patients.Register;
using Medora.Application.UseCases.Patients.Register.Dtos;
using Medora.Application.UseCases.Patients.UpdateProfile;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class PatientController(
    PatientRegisterUseCase patientRegister,
    GetPatientProfileUseCase getPatientProfileUseCase,
    UpdatePatientProfileUseCase updatePatientProfileUseCase,
    GetPatientPaymentsUseCase getPatientPaymentsUseCase,
    FavoriteDoctorsUseCase favoriteDoctors) : ControllerBase
{
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpPost]
    [Audit(AuditProcesses.RegisterPatient)]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DoctorRegistration), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterPatient(RegisterPatient patient)
    {
        var patientReturn = await patientRegister.RegisterPatient(patient);

        return Ok(new
        {
            Message = "Paciente cadastrado com sucesso!",
            Data = patientReturn
        });
    }

    [HttpGet("me")]
    [Audit(AuditProcesses.ViewPersonalData)]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(typeof(PatientProfileOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<PatientProfileOutput>> GetMyProfile()
    {
        return Ok(await getPatientProfileUseCase.Execute(CurrentUserId));
    }

    [HttpPut("me")]
    [Audit(AuditProcesses.UpdatePersonalData)]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdatePatientProfileRequest request)
    {
        await updatePatientProfileUseCase.Execute(new UpdatePatientProfileInput(
            CurrentUserId,
            request.FullName,
            request.SocialName,
            request.Phone,
            request.Phone2));

        return NoContent();
    }

    [HttpGet("me/payments")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(typeof(GetPatientPaymentsOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<GetPatientPaymentsOutput>> GetMyPayments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return Ok(await getPatientPaymentsUseCase.Execute(new GetPatientPaymentsInput(CurrentUserId, page, pageSize)));
    }

    /// <summary>Ids dos médicos favoritos do paciente logado, do último marcado para o primeiro.</summary>
    [HttpGet("me/favorites")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(typeof(FavoriteDoctorsOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<FavoriteDoctorsOutput>> GetMyFavorites() =>
        Ok(await favoriteDoctors.List(CurrentUserId));

    [HttpPut("me/favorites/{doctorId:guid}")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddFavorite(Guid doctorId)
    {
        await favoriteDoctors.Add(CurrentUserId, doctorId);
        return NoContent();
    }

    [HttpDelete("me/favorites/{doctorId:guid}")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveFavorite(Guid doctorId)
    {
        await favoriteDoctors.Remove(CurrentUserId, doctorId);
        return NoContent();
    }
}
