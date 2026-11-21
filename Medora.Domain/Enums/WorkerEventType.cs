namespace Medora.Domain.Enums;

public enum WorkerEventType
{
    VerificationSucceeded,
    VerificationRetryScheduled,
    VerificationDeadLettered,
    VerificationFailed,
    VerificationCancelled,
    InvalidPayload,
    JobFailed,
    JobTriggered,
    JobCompleted
}