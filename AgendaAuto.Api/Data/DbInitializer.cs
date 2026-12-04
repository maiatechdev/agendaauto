using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Data;

/// <summary>
/// Executado na inicialização da API:
/// 1. aplica as migrations pendentes (cria o banco se ainda não existir);
/// 2. cria o Admin inicial, com a senha lida de user-secrets (Admin:Senha).
/// </summary>
public static class DbInitializer
{
    public static async Task InicializarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();
        var config = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await db.Database.MigrateAsync();
        logger.LogInformation("Conexão com o MySQL OK e migrations aplicadas (banco: {Banco}).",
            db.Database.GetDbConnection().Database);

        await CriarAdminInicialAsync(provider, config, logger);
    }

    private static async Task CriarAdminInicialAsync(IServiceProvider provider, IConfiguration config, ILogger logger)
    {
        var usuarios = provider.GetRequiredService<IUsuarioRepository>();
        if (await usuarios.ExisteAdminAsync())
            return;

        var email = config["Admin:Email"] ?? "admin@agendaauto.local";
        var senha = config["Admin:Senha"];
        if (string.IsNullOrWhiteSpace(senha) || senha.Length < 8)
            throw new InvalidOperationException(
                "Senha do Admin inicial não configurada (mínimo 8 caracteres). " +
                "Use: dotnet user-secrets set \"Admin:Senha\" \"...\"");

        var hasher = provider.GetRequiredService<IPasswordHasher<Usuario>>();
        var admin = new Usuario { Nome = "Administrador", Email = email, Perfil = Perfil.Admin };
        admin.SenhaHash = hasher.HashPassword(admin, senha);

        await usuarios.AdicionarAsync(admin);
        logger.LogInformation("Admin inicial criado: {Email}", email);
    }
}
