using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Repositories;

public interface IVeiculoRepository
{
    /// <summary>Lista veículos; com usuarioId, apenas os daquele dono.</summary>
    Task<List<Veiculo>> ListarAsync(int? usuarioId);
    Task<Veiculo?> ObterPorIdAsync(int id);
    Task<bool> PlacaExisteAsync(string placa, int? ignorarId = null);
    Task AdicionarAsync(Veiculo veiculo);
    Task AtualizarAsync(Veiculo veiculo);
    Task RemoverAsync(Veiculo veiculo);
}
