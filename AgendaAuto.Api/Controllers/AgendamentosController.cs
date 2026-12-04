using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaAuto.Api.Controllers;

/// <summary>Agendamentos de revisão. Admin vê e altera todos; Cliente, apenas os dos seus veículos.</summary>
[ApiController]
[Authorize]
[Route("api/agendamentos")]
[Produces("application/json")]
// Vale para todas as ações: erro inesperado devolve 500 em ProblemDetails.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class AgendamentosController : ControllerBase
{
    private readonly IAgendamentoService _service;

    public AgendamentosController(IAgendamentoService service) => _service = service;

    /// <summary>Lista os agendamentos, do mais recente para o mais antigo.</summary>
    /// <param name="veiculoId">Opcional: filtra o histórico de um veículo.</param>
    /// <response code="200">Lista de agendamentos.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<AgendamentoRespostaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AgendamentoRespostaDto>>> Listar([FromQuery] int? veiculoId) =>
        Ok(await _service.ListarAsync(veiculoId));

    /// <summary>Busca um agendamento pelo id.</summary>
    /// <response code="200">Agendamento encontrado.</response>
    /// <response code="403">O agendamento é de veículo de outro usuário.</response>
    /// <response code="404">Agendamento não existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AgendamentoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgendamentoRespostaDto>> Obter(int id) =>
        Ok(await _service.ObterAsync(id));

    /// <summary>Cria um agendamento.</summary>
    /// <remarks>
    /// Regras: data futura; segunda a sábado; hora cheia; das 8h às 18h (o serviço precisa
    /// terminar até as 18h); sem sobreposição com outro agendamento ativo; Cliente só agenda
    /// para veículo próprio.
    /// </remarks>
    /// <response code="201">Agendamento criado; o cabeçalho Location aponta para ele.</response>
    /// <response code="400">Dados inválidos ou regra de horário violada.</response>
    /// <response code="403">Veículo de outro usuário.</response>
    /// <response code="409">Horário já ocupado.</response>
    [HttpPost]
    [ProducesResponseType(typeof(AgendamentoRespostaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AgendamentoRespostaDto>> Criar(AgendamentoCriarDto dto)
    {
        var criado = await _service.CriarAsync(dto);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Altera um agendamento: remarcar, trocar serviço, cancelar ou concluir.</summary>
    /// <remarks>
    /// Para cancelar, envie Status = "Cancelado". Somente o Admin envia Status = "Concluido".
    /// Agendamento concluído não pode mais ser alterado.
    /// </remarks>
    /// <response code="200">Agendamento alterado.</response>
    /// <response code="400">Dados inválidos ou regra de horário violada.</response>
    /// <response code="403">Agendamento de outro usuário, ou Cliente tentando concluir.</response>
    /// <response code="404">Agendamento não existe.</response>
    /// <response code="409">Horário ocupado ou agendamento já concluído.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AgendamentoRespostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AgendamentoRespostaDto>> Atualizar(int id, AgendamentoAtualizarDto dto) =>
        Ok(await _service.AtualizarAsync(id, dto));

    /// <summary>Exclui um agendamento que não esteja concluído.</summary>
    /// <response code="204">Agendamento excluído.</response>
    /// <response code="403">Agendamento de outro usuário.</response>
    /// <response code="404">Agendamento não existe.</response>
    /// <response code="409">Agendamento concluído (faz parte do histórico).</response>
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
