using AgendaAuto.Api.Data;
using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgendaAuto.Api.Repositories;

public class AgendamentoRepository : IAgendamentoRepository
{
    private readonly AppDbContext _db;

    public AgendamentoRepository(AppDbContext db) => _db = db;

    public Task<List<Agendamento>> ListarAsync(int? usuarioId, int? veiculoId)
    {
        var consulta = _db.Agendamentos
            .Include(a => a.Veiculo)
            .Include(a => a.Servico)
            .AsNoTracking();

        if (usuarioId.HasValue)
            consulta = consulta.Where(a => a.Veiculo!.UsuarioId == usuarioId.Value);
        if (veiculoId.HasValue)
            consulta = consulta.Where(a => a.VeiculoId == veiculoId.Value);

        return consulta.OrderByDescending(a => a.DataHora).ToListAsync();
    }

    public Task<Agendamento?> ObterPorIdAsync(int id) =>
        _db.Agendamentos
            .Include(a => a.Veiculo)
            .Include(a => a.Servico)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<List<Agendamento>> ListarAtivosDoDiaComBloqueioAsync(DateTime dia)
    {
        var inicio = dia.Date;
        var fim = inicio.AddDays(1);

        // Bloqueio pessimista: trava as linhas (e o intervalo do índice) daquele dia
        // até o fim da transação. Valores passados como parâmetros (sem concatenação).
        await _db.Database
            .SqlQuery<int>($"SELECT Id AS Value FROM Agendamentos WHERE DataHora >= {inicio} AND DataHora < {fim} FOR UPDATE")
            .ToListAsync();

        return await _db.Agendamentos
            .Include(a => a.Servico)
            .Where(a => a.DataHora >= inicio && a.DataHora < fim && a.Status != StatusAgendamento.Cancelado)
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<bool> ExisteParaVeiculoAsync(int veiculoId) =>
        _db.Agendamentos.AnyAsync(a => a.VeiculoId == veiculoId);

    public Task<bool> ExisteParaServicoAsync(int servicoId) =>
        _db.Agendamentos.AnyAsync(a => a.ServicoId == servicoId);

    public Task<IDbContextTransaction> IniciarTransacaoAsync() =>
        _db.Database.BeginTransactionAsync();

    public async Task AdicionarAsync(Agendamento agendamento)
    {
        _db.Agendamentos.Add(agendamento);
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Agendamento agendamento)
    {
        // A entidade foi carregada por este mesmo contexto e já está sendo rastreada:
        // basta salvar que o EF gera o UPDATE só das colunas alteradas.
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Agendamento agendamento)
    {
        _db.Agendamentos.Remove(agendamento);
        await _db.SaveChangesAsync();
    }
}
