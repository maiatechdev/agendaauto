using AgendaAuto.Api.Data;
using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _db;

    public UsuarioRepository(AppDbContext db) => _db = db;

    public Task<Usuario?> ObterPorIdAsync(int id) =>
        _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);

    public Task<Usuario?> ObterPorEmailAsync(string email) =>
        _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

    public Task<bool> EmailExisteAsync(string email) =>
        _db.Usuarios.AnyAsync(u => u.Email == email);

    public Task<bool> ExisteAdminAsync() =>
        _db.Usuarios.AnyAsync(u => u.Perfil == Perfil.Admin);

    public async Task AdicionarAsync(Usuario usuario)
    {
        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();
    }
}
