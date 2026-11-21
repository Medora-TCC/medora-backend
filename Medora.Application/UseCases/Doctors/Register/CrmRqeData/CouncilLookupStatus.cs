namespace Medora.Application.UseCases.Doctors.Register.CrmRqeData;

public enum CouncilLookupStatus
{
    /// <summary>Encontrou a inscrição e o nome confere.</summary>
    Found,

    /// <summary>O conselho não tem essa inscrição (para a UF informada).</summary>
    NotFound,

    /// <summary>A inscrição existe, mas pertence a alguém com outro nome.</summary>
    NameMismatch
}

public record CouncilLookupResult(
    CouncilLookupStatus Status,
    CrmRqeResponse? Data = null,
    string? Situation = null);