using AgendaAuto.Api.DTOs;

namespace AgendaAuto.Api.Services;

public interface IAgendamentoService
{
    Task<List<AgendamentoRespostaDto>> ListarAsync(int? veiculoId);
    Task<AgendamentoRespostaDto> ObterAsync(int id);
    Task<AgendamentoRespostaDto> CriarAsync(AgendamentoCriarDto dto);
    Task<AgendamentoRespostaDto> AtualizarAsync(int id, AgendamentoAtualizarDto dto);
    Task ExcluirAsync(int id);
}
