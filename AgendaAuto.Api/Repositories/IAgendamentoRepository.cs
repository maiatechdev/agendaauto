using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgendaAuto.Api.Repositories;

public interface IAgendamentoRepository
{
    /// <summary>Lista agendamentos, opcionalmente filtrando por dono e por veículo.</summary>
    Task<List<Agendamento>> ListarAsync(int? usuarioId, int? veiculoId);
    Task<Agendamento?> ObterPorIdAsync(int id);

    /// <summary>
    /// Bloqueia (SELECT ... FOR UPDATE) os agendamentos do dia e devolve os ativos.
    /// Deve ser chamado dentro de uma transação: outra requisição que tente
    /// agendar no mesmo dia espera até esta terminar.
    /// </summary>
    Task<List<Agendamento>> ListarAtivosDoDiaComBloqueioAsync(DateTime dia);

    Task<bool> ExisteParaVeiculoAsync(int veiculoId);
    Task<bool> ExisteParaServicoAsync(int servicoId);

    Task<IDbContextTransaction> IniciarTransacaoAsync();
    Task AdicionarAsync(Agendamento agendamento);
    Task AtualizarAsync(Agendamento agendamento);
    Task RemoverAsync(Agendamento agendamento);
}
