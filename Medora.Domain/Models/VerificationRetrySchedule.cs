namespace Medora.Domain.Models;

/// <summary>
/// Cronograma de novas tentativas após um desfecho inconclusivo na verificação do CRM/RQE
/// (timeout, erro 5xx, 429, falha de rede ou circuito aberto).
/// A espera começa em 1 hora e dobra a cada tentativa até o teto de 12 horas, então as tentativas
/// caem em 1, 3, 7, 15, 27, 39, 51 e 63 horas após o primeiro inconclusivo (8 dentro das 72 horas de
/// tolerância) e, dali em diante, a cada 12 horas até haver resposta conclusiva.
/// </summary>
public static class VerificationRetrySchedule
{
    public static readonly TimeSpan BaseDelay = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaxDelay = TimeSpan.FromHours(12);

    public static DateTime NextAttemptAt(DateTime firstInconclusiveAt, DateTime now)
    {
        var elapsed = now - firstInconclusiveAt;
        var offset = TimeSpan.Zero;
        var delay = BaseDelay;

        while (true)
        {
            offset += delay;

            if (offset > elapsed)
                return firstInconclusiveAt + offset;

            if (delay < MaxDelay)
                delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, MaxDelay.Ticks));
        }
    }
}
