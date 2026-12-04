using Microsoft.EntityFrameworkCore;

namespace AgendaAuto.Api.Data;

/// <summary>
/// Executado na inicialização da API: aplica as migrations pendentes
/// (criando o banco se ele ainda não existir) e confirma a conexão.
/// </summary>
public static class DbInitializer
{
    public static async Task InicializarAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await db.Database.MigrateAsync();

        if (!await db.Database.CanConnectAsync())
            throw new InvalidOperationException("Não foi possível conectar ao MySQL.");

        logger.LogInformation("Conexão com o MySQL OK (banco: {Banco}).", db.Database.GetDbConnection().Database);
    }
}
