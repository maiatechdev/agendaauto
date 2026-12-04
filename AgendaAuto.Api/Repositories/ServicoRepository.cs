using AgendaAuto.Api.Data;
using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Repositories;

public class ServicoRepository : IServicoRepository
{
    private readonly AppDbContext _db;

    public ServicoRepository(AppDbContext db) => _db = db;

    public Task<List<Servico>> ListarAsync(bool somenteAtivos)
    {
        var consulta = _db.Servicos.AsNoTracking();
        if (somenteAtivos)
            consulta = consulta.Where(s => s.Ativo);
        return consulta.OrderBy(s => s.Nome).ToListAsync();
    }

    public Task<Servico?> ObterPorIdAsync(int id) =>
        _db.Servicos.FirstOrDefaultAsync(s => s.Id == id);

    public async Task AdicionarAsync(Servico servico)
    {
        _db.Servicos.Add(servico);
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Servico servico)
    {
        // A entidade foi carregada por este mesmo contexto e já está sendo rastreada:
        // basta salvar que o EF gera o UPDATE só das colunas alteradas.
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Servico servico)
    {
        _db.Servicos.Remove(servico);
        await _db.SaveChangesAsync();
    }
}
