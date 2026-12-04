using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> ObterPorIdAsync(int id);
    Task<Usuario?> ObterPorEmailAsync(string email);
    Task<bool> EmailExisteAsync(string email);
    Task<bool> ExisteAdminAsync();
    Task AdicionarAsync(Usuario usuario);
}
