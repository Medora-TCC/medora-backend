namespace Medora.Application.Exceptions;

public class UniqueConstraintViolationException(string constraintName, Exception innerException) : Exception($"Violação do índice único '{constraintName}'.", innerException)
{
    public string ConstraintName { get; } = constraintName;
}
