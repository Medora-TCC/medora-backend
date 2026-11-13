namespace Medora.Domain.Models;

/// <summary>
/// Médico que o paciente marcou como favorito. Só o próprio paciente vê a lista: o favorito pode revelar
/// a especialidade de que ele precisa (dado de saúde, LGPD art. 11), então desmarcar apaga a linha.
/// </summary>
public class FavoriteDoctor
{
    private FavoriteDoctor()
    {
    }

    public Guid PatientId { get; private set; }

    public Patient Patient { get; private set; } = null!;

    public Guid DoctorId { get; private set; }

    public Doctor Doctor { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public static FavoriteDoctor Create(Guid patientId, Guid doctorId)
    {
        if (patientId == Guid.Empty)
            throw new ArgumentException("O paciente é obrigatório.", nameof(patientId));

        if (doctorId == Guid.Empty)
            throw new ArgumentException("O médico é obrigatório.", nameof(doctorId));

        return new FavoriteDoctor
        {
            PatientId = patientId,
            DoctorId = doctorId,
            CreatedAt = DateTime.UtcNow
        };
    }
}
