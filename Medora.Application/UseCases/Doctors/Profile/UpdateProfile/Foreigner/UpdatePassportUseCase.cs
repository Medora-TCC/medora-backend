using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.UpdateProfile.Foreigner;

public class UpdatePassportUseCase(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task Execute(Guid userId, UpdatePassportRequest request)
    {
        var person = await personRepository.GetByUserIdWithForeigner(userId)
            ?? throw new NotFoundException("Dados pessoais não encontrados.");

        if (person.Foreigner is null)
            throw new ArgumentException("Sua conta não possui dados de passaporte.");

        var issueDate = ParseDate(request.PassportIssueDate, "emissão");
        var expirationDate = ParseDate(request.PassportExpirationDate, "validade");
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        if (issueDate > today)
            throw new ArgumentException("A data de emissão não pode ser no futuro.");

        if (expirationDate < today)
            throw new ArgumentException("O passaporte informado está vencido.");

        person.Foreigner.SetPassportDetails(
            request.PassportNumber,
            request.PassportIssuerCountry,
            issueDate,
            expirationDate);

        await unitOfWork.CommitAsync();
    }

    private static DateOnly ParseDate(string value, string fieldName) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date)
            ? date
            : throw new ArgumentException($"Data de {fieldName} inválida.");
}