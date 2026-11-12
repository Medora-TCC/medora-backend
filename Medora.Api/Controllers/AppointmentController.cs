using Medora.Api.Contracts;
using Medora.Api.Filters;
using Medora.Application.Appointments.TeleConsentment;
using Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;
using Medora.Application.UseCases.Appointments.GetDoctorAppointments;
using Medora.Application.UseCases.Appointments.GetMeetingDetails;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.Appointments.ScheduleAppointment;
using Medora.Application.UseCases.Appointments.TeleConsentment;
using Medora.Application.UseCases.Appointments.TeleConsentment.Get;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Medora.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/appointments")]
public class AppointmentController(
    ScheduleAppointmentUseCase scheduleAppointmentUseCase,
    ChangeAppointmentStatusUseCase changeAppointmentStatusUseCase,
    GetPatientAppointmentsUseCase getPatientAppointmentsUseCase,
    GetDoctorAppointmentsUseCase getDoctorAppointmentsUseCase,
    AcceptTelemedicineConsentUseCase acceptTelemedicineConsentUseCase,
    GetTelemedicineConsentUseCase getTelemedicineConsentUseCase,
    GetMeetingDetailsUseCase getMeetingDetailsUseCase
) : ControllerBase
{
    // TODO: mesma coisa do DoctorScheduleController
    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    [HttpPost]
    [Audit(AuditProcesses.ScheduleAppointment)]
    public async Task<ActionResult<ScheduleAppointmentOutput>> Schedule([FromBody] ScheduleAppointmentRequest request)
    {
        var output = await scheduleAppointmentUseCase.ScheduleAppointment(new ScheduleAppointmentInput(
            CurrentUserId,
            request.DoctorId,
            request.Date,
            request.SlotTime,
            request.Type));

        return CreatedAtAction(nameof(Schedule), new { id = output.AppointmentId }, output);
    }

    [HttpGet("me")]
    public async Task<ActionResult<GetPatientAppointmentsOutput>> GetMine(
        [FromQuery] AppointmentListFilter filter = AppointmentListFilter.Upcoming, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var output =
            await getPatientAppointmentsUseCase.GetPatientAppointments(
                new GetPatientAppointmentsInput(CurrentUserId, filter, page, pageSize));

        return Ok(output);
    }

    [HttpGet("doctor/me")]
    [Authorize(Policy = "Doctor")]
    public async Task<ActionResult<GetDoctorAppointmentsOutput>> GetDoctorAppointments(
        [FromQuery] DoctorAppointmentsFilter filter = DoctorAppointmentsFilter.Recent,
        [FromQuery] AppointmentStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20
    )
    {
        var output = await getDoctorAppointmentsUseCase.GetDoctorAppointments(
            new GetDoctorAppointmentsInput(CurrentUserId, filter, status, page, pageSize));

        return Ok(output);
    }

    [HttpGet("{meetingCode}/details")]
    [Audit(AuditProcesses.EnterTeleconsultation, ResourceType = "Teleconsultation", ResourceIdRouteKey = "meetingCode")]
    [Authorize(Policy = "Doctor")]
    public async Task<ActionResult<AppointmentRoomQuery>> GetMeetingDetails(string meetingCode)
    {
        var output = await getMeetingDetailsUseCase.GetMeetingDetails(CurrentUserId, meetingCode);
        
        return Ok(output);
    }

    [HttpPatch("{id:long}/status")]
    [Audit(AuditProcesses.ChangeAppointmentStatus, ResourceType = "Appointment", ResourceIdRouteKey = "id")]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] ChangeAppointmentStatusRequest request)
    {
        await changeAppointmentStatusUseCase.ChangeAppointmentStatus(
            new ChangeAppointmentStatusInput(CurrentUserId, id, request.Status));

        return NoContent();
    }

    [HttpPost("{id:long}/telemedicine-consent")]
    [Audit(AuditProcesses.AcceptTelemedicineConsent, ResourceType = "Appointment", ResourceIdRouteKey = "id", Critical = true)]
    [Authorize(Roles = "PATIENT")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AcceptTelemedicineConsent(long id)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        var userAgent = Request.Headers.UserAgent.ToString();

        await acceptTelemedicineConsentUseCase.Execute(CurrentUserId, id, ipAddress, userAgent);

        return NoContent();
    }

    [HttpGet("{id:long}/telemedicine-consent")]
    [ProducesResponseType(typeof(TelemedicineConsentStatusOutput), StatusCodes.Status200OK)]
    public async Task<ActionResult<TelemedicineConsentStatusOutput>> GetTelemedicineConsent(long id)
    {
        return Ok(await getTelemedicineConsentUseCase.Execute(CurrentUserId, id));
    }
}