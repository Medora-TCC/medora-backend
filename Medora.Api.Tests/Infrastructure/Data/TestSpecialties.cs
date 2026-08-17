using Medora.Domain.Models;

namespace Medora.Api.Tests.Infrastructure.Data;

public class TestSpecialties
{
    private static readonly DateTime time = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly string[] SpecialtyNames =
    [
        "ALERGISTA E IMUNOLOGISTA",
        "MEDICINA INTENSIVA",
        "CARDIOLOGIA",
        "CIRURGIÃO GERAL",
        "CIRURGIÃO PEDIÁTRICO",
        "CIRURGIÃO PLÁSTICO",
        "CIRURGIÃO VASCULAR",
        "CLÍNICO GERAL",
        "DERMATOLOGISTA",
        "ENDOCRINOLOGISTA",
        "GASTROENTEROLOGISTA",
        "GERIATRA",
        "GINECOLOGISTA E OBSTETRA",
        "INFECTOLOGISTA",
        "CLÍNICA MÉDICA",
        "MEDICO DE FAMÍLIA",
        "MEDICO DO TRABALHO",
        "INTENSIVISTA",
        "NEFROLOGISTA",
        "NEUROLOGISTA",
        "NUTRÓLOGO",
        "OFTALMOLOGISTA",
        "ONCOLOGISTA CLÍNICO",
        "ORTOPEDISTA E TRAUMATOLOGISTA",
        "OTORRINOLARINGOLOGISTA",
        "PEDIATRA",
        "PNEUMOLOGISTA",
        "PSIQUIATRA",
        "RADIOLOGISTA",
        "REUMATOLOGISTA",
        "UROLOGISTA"
    ];

    public static readonly List<Specialty> All = SpecialtyNames
        .Select(name => CreateSpecialty(name, time))
        .ToList();
    
    private static Specialty CreateSpecialty(string name, DateTime time)
    {
        var specialty = new Specialty
        {
            CreatedAt = time,
            UpdatedAt = time
        };
        
        specialty.SetName(name);
        return specialty;
    }
}