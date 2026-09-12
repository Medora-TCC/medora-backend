namespace Medora.Application.Exceptions;

public class MfaRequiredException(string mfaToken, bool isAuth = false) : Exception
{
    public string MfaToken { get; } = mfaToken;
    public bool IsAuth { get; } = isAuth;
};