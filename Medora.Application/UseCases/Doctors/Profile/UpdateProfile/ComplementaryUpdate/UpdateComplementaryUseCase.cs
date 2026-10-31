using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.ComplementaryUpdate;

public class UpdateComplementaryUseCase(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task Execute(Guid userId, UpdateComplementaryRequest request)
    {
        var person = await personRepository.GetByUserId(userId)
            ?? throw new NotFoundException("Dados pessoais não encontrados.");

        DateOnly? rgIssueDate = null;
        if (!string.IsNullOrWhiteSpace(request.RgIssueDate))
        {
            if (!DateOnly.TryParseExact(request.RgIssueDate, "yyyy-MM-dd", out var parsed))
                throw new ArgumentException("Data de emissão do RG inválida.");
            rgIssueDate = parsed;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        person.UpdateComplementary(
            request.IsMotherUnknown, request.MothersName,
            request.BirthCity, request.BirthState,
            request.Rg, request.RgIssuer, request.RgIssuerState, rgIssueDate,
            today);

        await unitOfWork.CommitAsync();
    }
}
