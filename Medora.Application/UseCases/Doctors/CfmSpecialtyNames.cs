using System.Globalization;
using System.Text;

namespace Medora.Application.UseCases.Doctors;

/// <summary>
/// O CFM devolve o nome oficial da especialidade (Resolução CFM nº 2.472/2026: "Cirurgia geral"),
/// mas a tabela Specialties usa o nome do profissional ("CIRURGIÃO GERAL"). Sem essa tradução o RQE
/// não acha a especialidade e é perdido. Nome fora do mapa segue como veio do CFM.
/// </summary>
public static class CfmSpecialtyNames
{
    // Chave: nome do CFM normalizado (sem acento, maiúsculo). Valor: nome exato da tabela Specialties.
    private static readonly Dictionary<string, string> CfmToTable = new()
    {
        ["ALERGIA E IMUNOLOGIA"] = "ALERGISTA E IMUNOLOGISTA",
        ["CIRURGIA GERAL"] = "CIRURGIÃO GERAL",
        ["CIRURGIA PEDIATRICA"] = "CIRURGIÃO PEDIÁTRICO",
        ["CIRURGIA PLASTICA"] = "CIRURGIÃO PLÁSTICO",
        ["CIRURGIA VASCULAR"] = "CIRURGIÃO VASCULAR",
        ["DERMATOLOGIA"] = "DERMATOLOGISTA",
        ["ENDOCRINOLOGIA E METABOLOGIA"] = "ENDOCRINOLOGISTA",
        ["GASTROENTEROLOGIA"] = "GASTROENTEROLOGISTA",
        ["GERIATRIA"] = "GERIATRA",
        ["GINECOLOGIA E OBSTETRICIA"] = "GINECOLOGISTA E OBSTETRA",
        ["INFECTOLOGIA"] = "INFECTOLOGISTA",
        ["MEDICINA DE FAMILIA E COMUNIDADE"] = "MEDICO DE FAMÍLIA",
        ["MEDICINA DO TRABALHO"] = "MEDICO DO TRABALHO",
        ["NEFROLOGIA"] = "NEFROLOGISTA",
        ["NEUROLOGIA"] = "NEUROLOGISTA",
        ["NUTROLOGIA"] = "NUTRÓLOGO",
        ["OFTALMOLOGIA"] = "OFTALMOLOGISTA",
        ["ONCOLOGIA CLINICA"] = "ONCOLOGISTA CLÍNICO",
        ["ORTOPEDIA E TRAUMATOLOGIA"] = "ORTOPEDISTA E TRAUMATOLOGISTA",
        ["OTORRINOLARINGOLOGIA"] = "OTORRINOLARINGOLOGISTA",
        ["PEDIATRIA"] = "PEDIATRA",
        ["PNEUMOLOGIA"] = "PNEUMOLOGISTA",
        ["PSIQUIATRIA"] = "PSIQUIATRA",
        ["RADIOLOGIA E DIAGNOSTICO POR IMAGEM"] = "RADIOLOGISTA",
        ["REUMATOLOGIA"] = "REUMATOLOGISTA",
        ["UROLOGIA"] = "UROLOGISTA",
    };

    /// <summary>Nome da tabela Specialties para o nome que veio do CFM (ou o próprio nome, em maiúsculas).</summary>
    public static string ToTableName(string cfmName) =>
        CfmToTable.TryGetValue(Normalize(cfmName), out var tableName)
            ? tableName
            : string.Join(' ', cfmName.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Sem acento, maiúsculo e com um espaço só entre as palavras, para comparar nomes.</summary>
    public static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return string.Join(' ', builder.ToString().ToUpperInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
