using AgendaAuto.Api.DTOs;

namespace AgendaAuto.Api.Services;

public interface IVeiculoService
{
    Task<List<VeiculoRespostaDto>> ListarAsync();
    Task<VeiculoRespostaDto> ObterAsync(int id);
    Task<VeiculoRespostaDto> CriarAsync(VeiculoCriarDto dto);
    Task<VeiculoRespostaDto> AtualizarAsync(int id, VeiculoAtualizarDto dto);
    Task ExcluirAsync(int id);
}
