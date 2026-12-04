using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaAuto.Api.Controllers;

/// <summary>Veículos. Admin vê e altera todos; Cliente, apenas os próprios.</summary>
[ApiController]
[Authorize]
[Route("api/veiculos")]
[Produces("application/json")]
// Vale para todas as ações: erro inesperado devolve 500 em ProblemDetails.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class VeiculosController : ControllerBase
{
    private readonly IVeiculoService _service;

    public VeiculosController(IVeiculoService service) => _service = service;

    /// <summary>Lista os veículos (Admin: todos; Cliente: os seus).</summary>
    /// <response code="200">Lista de veículos.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<VeiculoRespostaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<VeiculoRespostaDto>>> Listar() =>
        Ok(await _service.ListarAsync());

    /// <summary>Busca um veículo pelo id.</summary>
    /// <response code="200">Veículo encontrado.</response>
    /// <response code="403">O veículo pertence a outro usuário.</response>
    /// <response code="404">Veículo não existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeiculoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeiculoRespostaDto>> Obter(int id) =>
        Ok(await _service.ObterAsync(id));

    /// <summary>Cadastra um veículo.</summary>
    /// <remarks>Cliente cadastra sempre para si. Admin pode informar o dono em UsuarioId.</remarks>
    /// <response code="201">Veículo criado; o cabeçalho Location aponta para ele.</response>
    /// <response code="400">Dados inválidos (ex.: placa fora do padrão).</response>
    /// <response code="409">Placa já cadastrada.</response>
    [HttpPost]
    [ProducesResponseType(typeof(VeiculoRespostaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VeiculoRespostaDto>> Criar(VeiculoCriarDto dto)
    {
        var criado = await _service.CriarAsync(dto);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Altera um veículo.</summary>
    /// <response code="200">Veículo alterado.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="403">O veículo pertence a outro usuário.</response>
    /// <response code="404">Veículo não existe.</response>
    /// <response code="409">Placa já usada por outro veículo.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(VeiculoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VeiculoRespostaDto>> Atualizar(int id, VeiculoAtualizarDto dto) =>
        Ok(await _service.AtualizarAsync(id, dto));

    /// <summary>Exclui um veículo sem agendamentos.</summary>
    /// <response code="204">Veículo excluído.</response>
    /// <response code="403">O veículo pertence a outro usuário.</response>
    /// <response code="404">Veículo não existe.</response>
    /// <response code="409">O veículo possui agendamentos.</response>
    [HttpDelete("{id:int}")]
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
