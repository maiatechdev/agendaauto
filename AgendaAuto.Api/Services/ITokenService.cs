using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Services;

public interface ITokenService
{
    /// <summary>Gera um JWT assinado para o usuário e devolve o token e sua expiração (UTC).</summary>
    (string Token, DateTime ExpiraEm) Gerar(Usuario usuario);
}
