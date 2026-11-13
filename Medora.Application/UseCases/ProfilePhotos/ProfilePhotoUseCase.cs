using Medora.Application.Dtos.Storage;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Medora.Application.UseCases.ProfilePhotos;

/// <summary>
/// Foto de perfil de paciente e médico. Quem vê: o próprio usuário; a do médico aprovado aparece para todos
/// no app (ele escolhe enviar sabendo disso); a do paciente só para os médicos que o atendem.
/// </summary>
public class ProfilePhotoUseCase(
    IProfilePhotoRepository photoRepository,
    IFileStorageService fileStorage,
    IUnitOfWork unitOfWork,
    IConfiguration configuration)
{
    private string BucketName => configuration["Storage:PhotoBucket"] ?? "medora-photos";

    public async Task Upload(Guid userId, Stream content, long sizeBytes)
    {
        if (sizeBytes <= 0 || sizeBytes > ProfilePhoto.MaxSizeBytes)
            throw new ArgumentException("A foto precisa ter até 5 MB.");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);

        var original = buffer.ToArray();

        // o tipo vem dos bytes, não do que o cliente declarou
        var contentType = ImageMetadata.DetectContentType(original)
            ?? throw new ArgumentException("A foto precisa ser JPG ou PNG.");

        var clean = ImageMetadata.Strip(original, contentType);

        ProfilePhoto.EnsureValid(contentType, clean.Length);

        var extension = contentType == ImageMetadata.Png ? ".png" : ".jpg";
        var newKey = await fileStorage.UploadFileAsync(new UploadFileInput(
            new MemoryStream(clean), BucketName, $"foto{extension}", contentType));

        var photo = await photoRepository.GetByUserId(userId);
        (string BucketName, string Key)? previous = photo is null ? null : (photo.BucketName, photo.Key);

        try
        {
            if (photo is null)
                await photoRepository.Add(ProfilePhoto.Create(userId, newKey, BucketName, contentType, clean.Length));
            else
                photo.Replace(newKey, BucketName, contentType, clean.Length);

            await unitOfWork.CommitAsync();
        }
        catch
        {
            await fileStorage.DeleteFileAsync(BucketName, newKey);
            throw;
        }

        // a foto antiga sai do MinIO depois que a nova já está gravada
        if (previous is { } old)
            await fileStorage.DeleteFileAsync(old.BucketName, old.Key);
    }

    /// <summary>Apaga a foto do banco e do MinIO. Sem foto, não faz nada.</summary>
    public async Task Delete(Guid userId)
    {
        var photo = await photoRepository.GetByUserId(userId);

        if (photo is null)
            return;

        photoRepository.Remove(photo);
        await unitOfWork.CommitAsync();

        await fileStorage.DeleteFileAsync(photo.BucketName, photo.Key);
    }

    public Task<ProfilePhotoFile> GetOwn(Guid userId) => Download(userId);

    public async Task<ProfilePhotoFile> GetDoctorPhoto(Guid doctorId)
    {
        var doctorUserId = await photoRepository.GetListedDoctorUserId(doctorId)
            ?? throw new NotFoundException("Foto não encontrada.");

        return await Download(doctorUserId);
    }

    public async Task<ProfilePhotoFile> GetPatientPhoto(Guid viewerUserId, Guid patientId)
    {
        var patientUserId = await photoRepository.GetPatientUserId(patientId)
            ?? throw new NotFoundException("Foto não encontrada.");

        var allowed = patientUserId == viewerUserId || await photoRepository.DoctorAttendsPatient(viewerUserId, patientId);

        // sem permissão responde igual a "sem foto", para não revelar quem é paciente de quem
        if (!allowed)
            throw new NotFoundException("Foto não encontrada.");

        return await Download(patientUserId);
    }

    private async Task<ProfilePhotoFile> Download(Guid userId)
    {
        var photo = await photoRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Foto não encontrada.");

        var bytes = await fileStorage.DownloadFileAsync(photo.BucketName, photo.Key);

        return new ProfilePhotoFile(bytes, photo.ContentType, photo.UpdatedAt);
    }
}

public record ProfilePhotoFile(byte[] Content, string ContentType, DateTime UpdatedAt);
