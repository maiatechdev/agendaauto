using AgendaAuto.Api.DTOs;

namespace AgendaAuto.Api.Services;

public interface IServicoService
{
    Task<List<ServicoRespostaDto>> ListarAsync();
    Task<ServicoRespostaDto> ObterAsync(int id);
    Task<ServicoRespostaDto> CriarAsync(ServicoSalvarDto dto);
    Task<ServicoRespostaDto> AtualizarAsync(int id, ServicoSalvarDto dto);
    Task ExcluirAsync(int id);
}
