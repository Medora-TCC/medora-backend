namespace Medora.Application.UseCases.Payments;

/// <summary>
/// The doctor has 3 days after the payment to confirm a teleconsultation, and never beyond its start.
/// After that the reservation on the patient's card is released, well before the gateway itself drops it.
/// </summary>
public static class ConfirmationDeadline
{
    public static readonly TimeSpan Window = TimeSpan.FromDays(3);

    /// <summary>
    /// Gets the moment the confirmation is no longer accepted.
    /// </summary>
    /// <param name="authorizedAt">When the payment was reserved on the patient's card.</param>
    /// <param name="startDateTime">When the teleconsultation starts.</param>
    public static DateTimeOffset For(DateTimeOffset authorizedAt, DateTimeOffset startDateTime)
    {
        var deadline = authorizedAt + Window;

        return deadline < startDateTime ? deadline : startDateTime;
    }

    /// <summary>
    /// Gets whether the confirmation is no longer accepted.
    /// </summary>
    /// <param name="authorizedAt">When the payment was reserved on the patient's card.</param>
    /// <param name="startDateTime">When the teleconsultation starts.</param>
    /// <param name="now">The current moment.</param>
    public static bool HasPassed(DateTimeOffset authorizedAt, DateTimeOffset startDateTime, DateTimeOffset now) =>
        now >= For(authorizedAt, startDateTime);
}
