using AgendaAuto.Api.Data;
using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Repositories;

public class VeiculoRepository : IVeiculoRepository
{
    private readonly AppDbContext _db;

    public VeiculoRepository(AppDbContext db) => _db = db;

    public Task<List<Veiculo>> ListarAsync(int? usuarioId)
    {
        var consulta = _db.Veiculos.Include(v => v.Usuario).AsNoTracking();
        if (usuarioId.HasValue)
            consulta = consulta.Where(v => v.UsuarioId == usuarioId.Value);
        return consulta.OrderBy(v => v.Placa).ToListAsync();
    }

    public Task<Veiculo?> ObterPorIdAsync(int id) =>
        _db.Veiculos.Include(v => v.Usuario).FirstOrDefaultAsync(v => v.Id == id);

    public Task<bool> PlacaExisteAsync(string placa, int? ignorarId = null) =>
        _db.Veiculos.AnyAsync(v => v.Placa == placa && v.Id != ignorarId);

    public async Task AdicionarAsync(Veiculo veiculo)
    {
        _db.Veiculos.Add(veiculo);
        await _db.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Veiculo veiculo)
    {
        // A entidade foi carregada por este mesmo contexto e já está sendo rastreada:
        // basta salvar que o EF gera o UPDATE só das colunas alteradas.
        await _db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Veiculo veiculo)
    {
        _db.Veiculos.Remove(veiculo);
        await _db.SaveChangesAsync();
    }
}
