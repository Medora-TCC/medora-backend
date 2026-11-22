namespace Medora.Application.Exceptions;

/// <summary>
/// Login de uma conta desativada pelo admin. Separado do <see cref="UnauthorizedAccessException"/>
/// (senha errada) para o app explicar o motivo em vez de dizer que a senha está incorreta.
/// Só é lançado depois de a senha conferir, então não revela se o e-mail existe.
/// </summary>
public class AccountInactiveException : Exception;
