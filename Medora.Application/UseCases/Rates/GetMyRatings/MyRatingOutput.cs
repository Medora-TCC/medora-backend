namespace Medora.Application.UseCases.Rates.GetMyRatings;

// a nota que o paciente deu a cada médico (uma por médico)
public class MyRatingOutput
{
    public Guid DoctorId { get; init; }
    public short RatePoint { get; init; }
}
