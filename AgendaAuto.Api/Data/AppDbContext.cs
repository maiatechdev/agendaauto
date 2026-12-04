using AgendaAuto.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Data;

/// <summary>
/// Contexto do Entity Framework: representa a sessão com o banco MySQL
/// e define como cada entidade vira tabela (tamanhos, índices, relacionamentos).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Veiculo> Veiculos => Set<Veiculo>();
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.Property(u => u.Nome).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(150).IsRequired();
            e.Property(u => u.SenhaHash).HasMaxLength(255).IsRequired();
            e.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Veiculo>(e =>
        {
            e.Property(v => v.Placa).HasMaxLength(7).IsRequired();
            e.Property(v => v.Modelo).HasMaxLength(80).IsRequired();
            e.HasIndex(v => v.Placa).IsUnique();

            // Restrict: o banco também impede apagar um usuário que tem veículos.
            e.HasOne(v => v.Usuario)
             .WithMany(u => u.Veiculos)
             .HasForeignKey(v => v.UsuarioId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Servico>(e =>
        {
            e.Property(s => s.Nome).HasMaxLength(100).IsRequired();
            e.Property(s => s.Descricao).HasMaxLength(500);
            e.Property(s => s.Preco).HasPrecision(10, 2);

            // Serviços iniciais (entram na migration e no script SQL).
            e.HasData(
                new Servico { Id = 1, Nome = "Revisão de 10.000 km", Descricao = "Troca de óleo e filtro, inspeção de freios, suspensão e fluidos.", Preco = 450.00m, DuracaoMinutos = 120, Ativo = true },
                new Servico { Id = 2, Nome = "Troca de óleo", Descricao = "Troca de óleo do motor e filtro de óleo.", Preco = 180.00m, DuracaoMinutos = 60, Ativo = true },
                new Servico { Id = 3, Nome = "Alinhamento e balanceamento", Descricao = "Alinhamento da direção e balanceamento das quatro rodas.", Preco = 160.00m, DuracaoMinutos = 60, Ativo = true },
                new Servico { Id = 4, Nome = "Revisão de freios", Descricao = "Inspeção e troca de pastilhas e fluido de freio, se necessário.", Preco = 320.00m, DuracaoMinutos = 120, Ativo = true });
        });

        modelBuilder.Entity<Agendamento>(e =>
        {
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.Observacao).HasMaxLength(500);
            e.Ignore(a => a.DataHoraFim);

            // Índice comum para as buscas por dia (e para o bloqueio de linhas no MySQL).
            e.HasIndex(a => a.DataHora);

            // Garantia no banco contra dois agendamentos ativos no mesmo horário.
            // O MySQL não tem índice único filtrado, então usamos uma coluna gerada:
            // ela vale DataHora quando o agendamento está ativo e NULL quando cancelado.
            // Índice único aceita vários NULL, então cancelados não bloqueiam o horário.
            // É uma coluna gerada VIRTUAL: não ocupa espaço na tabela, e o índice guarda os valores.
            e.Property<DateTime?>("HorarioAtivo")
             .HasComputedColumnSql("CASE WHEN `Status` <> 'Cancelado' THEN `DataHora` ELSE NULL END");
            e.HasIndex("HorarioAtivo").IsUnique();

            e.HasOne(a => a.Veiculo)
             .WithMany(v => v.Agendamentos)
             .HasForeignKey(a => a.VeiculoId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.Servico)
             .WithMany(s => s.Agendamentos)
             .HasForeignKey(a => a.ServicoId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
