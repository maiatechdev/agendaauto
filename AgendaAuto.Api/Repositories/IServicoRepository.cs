using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Repositories;

public interface IServicoRepository
{
    Task<List<Servico>> ListarAsync(bool somenteAtivos);
    Task<Servico?> ObterPorIdAsync(int id);
    Task AdicionarAsync(Servico servico);
    Task AtualizarAsync(Servico servico);
    Task RemoverAsync(Servico servico);
}
