using AgendaAuto.Api.DTOs;

namespace AgendaAuto.Api.Services;

public interface IAuthService
{
    Task<TokenRespostaDto> RegistrarAsync(RegistrarDto dto);
    Task<TokenRespostaDto> LoginAsync(LoginDto dto);
    Task<UsuarioRespostaDto> ObterUsuarioAtualAsync();
}
