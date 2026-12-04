using System.IdentityModel.Tokens.Jwt;
using AgendaAuto.Api.Exceptions;
using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Services;

/// <summary>
/// Lê o usuário logado a partir das claims do token JWT, que o middleware
/// de autenticação já validou e colocou em HttpContext.User.
/// </summary>
public class UsuarioAtual : IUsuarioAtual
{
    private readonly IHttpContextAccessor _accessor;

    public UsuarioAtual(IHttpContextAccessor accessor) => _accessor = accessor;

    public int Id
    {
        get
        {
            var sub = _accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return int.TryParse(sub, out var id)
                ? id
                : throw new NaoAutenticadoException("Token sem identificação de usuário.");
        }
    }

    public bool EhAdmin => _accessor.HttpContext?.User.IsInRole(nameof(Perfil.Admin)) ?? false;
}
