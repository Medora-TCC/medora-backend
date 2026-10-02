namespace Medora.Application.Exceptions;

public class ConcurrentUpdateException(string message, Exception innerException) : Exception(message, innerException);
