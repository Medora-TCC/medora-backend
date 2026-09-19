using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Medora.Application.UseCases.Patients.Register;
using Medora.Application.UseCases.Patients.Register.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class PatientController
    (PatientRegisterUseCase patientRegister): ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DoctorRegistration), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterPatient(RegisterPatient patient)
    {
        var patientreturn = await patientRegister.RegisterPatient(patient);

        return Ok(new
        {
            Message = "Paciente cadastrado com sucesso!",
            Data = patientreturn
        });
    }
}
