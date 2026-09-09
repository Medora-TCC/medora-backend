using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Patients.Register.Dtos;

public record LegalGuardian
{
    public required string Fullname { get; init; }

    public required RelationShipType RelationShipType { get; init; }

    public string? cpf { get; init; }

}
