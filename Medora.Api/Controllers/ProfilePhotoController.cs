using System.Security.Claims;
using Medora.Application.UseCases.ProfilePhotos;
using Medora.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/v1/profile-photo")]
[Authorize(Policy = "StandardAccess")]
public class ProfilePhotoController(ProfilePhotoUseCase profilePhoto) : ControllerBase
{
    // a imagem muda pouco; depois de trocar a foto o app pede de novo com outro endereço
    private const int CacheSeconds = 300;

    private Guid CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : throw new UnauthorizedAccessException();

    /// <summary>Envia ou troca a foto do usuário logado (JPG ou PNG, até 15 MB). Os metadados (EXIF/GPS) são removidos.</summary>
    [HttpPut]
    [RequestSizeLimit(ProfilePhoto.MaxSizeBytes + 64 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        await profilePhoto.Upload(CurrentUserId, stream, file.Length);

        return NoContent();
    }

    /// <summary>Apaga a foto do usuário logado do banco e do armazenamento.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete()
    {
        await profilePhoto.Delete(CurrentUserId);
        return NoContent();
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOwn() =>
        Image(await profilePhoto.GetOwn(CurrentUserId), PhotoCache.None);

    /// <summary>Foto do médico, para a busca e o perfil no app.</summary>
    [HttpGet("/api/v1/Doctor/{doctorId:guid}/photo")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDoctorPhoto(Guid doctorId) =>
        Image(await profilePhoto.GetDoctorPhoto(doctorId), PhotoCache.Public);

    /// <summary>Foto do paciente: só ele e os médicos que o atendem.</summary>
    [HttpGet("/api/v1/patients/{patientId:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientPhoto(Guid patientId) =>
        Image(await profilePhoto.GetPatientPhoto(CurrentUserId, patientId), PhotoCache.Private);

    private enum PhotoCache { None, Private, Public }

    private FileContentResult Image(ProfilePhotoFile photo, PhotoCache cache)
    {
        // A foto do próprio usuário sai sempre pela mesma URL (/profile-photo) para qualquer conta: em cache, o
        // celular mostraria a foto da conta anterior depois de trocar de login. A do paciente não fica em cache
        // compartilhado (proxy, CDN).
        Response.Headers.CacheControl = cache switch
        {
            PhotoCache.None => "private, no-store",
            PhotoCache.Private => $"private, max-age={CacheSeconds}",
            _ => $"public, max-age={CacheSeconds}"
        };

        Response.Headers.LastModified = photo.UpdatedAt.ToUniversalTime().ToString("R");

        return File(photo.Content, photo.ContentType);
    }
}
