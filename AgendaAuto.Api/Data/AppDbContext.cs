using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Data;

/// <summary>
/// Contexto do Entity Framework: representa a sessão com o banco MySQL.
/// As tabelas (DbSet) e o mapeamento das entidades são adicionados na etapa 2.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
}
