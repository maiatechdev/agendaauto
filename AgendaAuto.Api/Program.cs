using AgendaAuto.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Connection string vem de user-secrets (desenvolvimento) ou variável de ambiente.
// Nunca fica gravada no appsettings.json do repositório.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. " +
        "Use: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"");

builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(connectionString));

builder.Services.AddControllers();

var app = builder.Build();

await DbInitializer.InicializarAsync(app.Services);

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
