using System.Text.Json.Serialization;
using AgendaAuto.Api.Data;
using AgendaAuto.Api.Middlewares;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Banco de dados ----------
// Connection string vem de user-secrets (desenvolvimento) ou variável de ambiente.
// Nunca fica gravada no appsettings.json do repositório.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. " +
        "Use: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"");

builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(connectionString));

// ---------- Injeção de dependência (interface -> implementação) ----------
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IVeiculoRepository, VeiculoRepository>();
builder.Services.AddScoped<IServicoRepository, ServicoRepository>();
builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();

builder.Services.AddScoped<IVeiculoService, VeiculoService>();
builder.Services.AddScoped<IServicoService, ServicoService>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

// TEMPORÁRIO (etapa 2): age sempre como Admin. Na etapa 3 passa a ler o usuário do token JWT.
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtualTemporario>();

// ---------- MVC ----------
builder.Services.AddControllers(o =>
    {
        // Evita o erro extra "The dto field is required" quando o JSON vem malformado.
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        // Resposta 400 de validação (Data Annotations) no formato ProblemDetails, em português.
        o.InvalidModelStateResponseFactory = context =>
        {
            var erros = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => e.Key.TrimStart('$', '.'),
                    // Erros de conversão do JSON trazem nomes de tipos .NET: trocamos por uma mensagem simples.
                    e => e.Value!.Errors
                        .Select(x => e.Key.StartsWith('$') || string.IsNullOrEmpty(x.ErrorMessage)
                            ? "Valor em formato inválido."
                            : x.ErrorMessage)
                        .ToArray());

            var problema = new ValidationProblemDetails(erros)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Um ou mais campos são inválidos.",
                Type = "https://httpstatuses.io/400",
                Instance = context.HttpContext.Request.Path
            };
            problema.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
        };
    });
builder.Services.AddProblemDetails();

var app = builder.Build();

await DbInitializer.InicializarAsync(app.Services);

// O middleware de erros vem primeiro para capturar exceções de toda a pipeline.
app.UseMiddleware<ErroGlobalMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
