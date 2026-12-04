using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaAuto.Api.Controllers;

/// <summary>Serviços da oficina. Qualquer usuário autenticado lista os ativos; só o Admin gerencia.</summary>
[ApiController]
[Authorize]
[Route("api/servicos")]
[Produces("application/json")]
// Vale para todas as ações: erro inesperado devolve 500 em ProblemDetails.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class ServicosController : ControllerBase
{
    private readonly IServicoService _service;

    public ServicosController(IServicoService service) => _service = service;

    /// <summary>Lista os serviços (Cliente: só ativos; Admin: todos).</summary>
    /// <response code="200">Lista de serviços.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<ServicoRespostaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ServicoRespostaDto>>> Listar() =>
        Ok(await _service.ListarAsync());

    /// <summary>Busca um serviço pelo id.</summary>
    /// <response code="200">Serviço encontrado.</response>
    /// <response code="404">Serviço não existe (ou está inativo, para Cliente).</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ServicoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServicoRespostaDto>> Obter(int id) =>
        Ok(await _service.ObterAsync(id));

    /// <summary>Cadastra um serviço (somente Admin).</summary>
    /// <response code="201">Serviço criado; o cabeçalho Location aponta para ele.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="403">Usuário não é Admin.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ServicoRespostaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ServicoRespostaDto>> Criar(ServicoSalvarDto dto)
    {
        var criado = await _service.CriarAsync(dto);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Altera um serviço (somente Admin). Use Ativo = false para desativar.</summary>
    /// <response code="200">Serviço alterado.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="403">Usuário não é Admin.</response>
    /// <response code="404">Serviço não existe.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ServicoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServicoRespostaDto>> Atualizar(int id, ServicoSalvarDto dto) =>
        Ok(await _service.AtualizarAsync(id, dto));

    /// <summary>Exclui um serviço sem agendamentos (somente Admin).</summary>
    /// <response code="204">Serviço excluído.</response>
    /// <response code="403">Usuário não é Admin.</response>
    /// <response code="404">Serviço não existe.</response>
    /// <response code="409">O serviço possui agendamentos.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(int id)
    {
        await _service.ExcluirAsync(id);
        return NoContent();
    }
}
