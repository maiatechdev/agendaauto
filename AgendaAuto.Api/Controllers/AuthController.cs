using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaAuto.Api.Controllers;

/// <summary>Cadastro e login. Devolvem o token JWT usado nas demais rotas.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
// Vale para todas as ações: erro inesperado devolve 500 em ProblemDetails.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class AuthController : ControllerBase
{
    private readonly IAuthService _service;

    public AuthController(IAuthService service) => _service = service;

    /// <summary>Cadastro público de usuário (sempre com perfil Cliente).</summary>
    /// <remarks>Já devolve o token, então o usuário fica logado logo após se cadastrar.</remarks>
    /// <response code="201">Usuário criado; Location aponta para /api/auth/eu.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="409">E-mail já cadastrado.</response>
    [HttpPost("registrar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenRespostaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TokenRespostaDto>> Registrar(RegistrarDto dto)
    {
        var resposta = await _service.RegistrarAsync(dto);
        return CreatedAtAction(nameof(Eu), null, resposta);
    }

    /// <summary>Login com e-mail e senha.</summary>
    /// <remarks>Copie o campo "token" da resposta e use no botão Authorize do Swagger.</remarks>
    /// <response code="200">Login realizado; devolve o token JWT.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">E-mail ou senha incorretos.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenRespostaDto>> Login(LoginDto dto) =>
        Ok(await _service.LoginAsync(dto));

    /// <summary>Dados do usuário dono do token.</summary>
    /// <response code="200">Usuário logado.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet("eu")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioRespostaDto>> Eu() =>
        Ok(await _service.ObterUsuarioAtualAsync());
}
