using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using AgendaAuto.Api.Data;
using AgendaAuto.Api.Middlewares;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;
using AgendaAuto.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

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

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IVeiculoService, VeiculoService>();
builder.Services.AddScoped<IServicoService, ServicoService>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtual>();

// ---------- Autenticação JWT ----------
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Chave JWT não configurada (mínimo 32 caracteres). Use: dotnet user-secrets set \"Jwt:Key\" \"...\"");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Mantém os nomes curtos das claims (sub, name, role) como estão no token.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };

        // 401 e 403 gerados pelo próprio ASP.NET também saem como ProblemDetails.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await EscreverProblemaAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                    "Não autenticado", "Envie um token válido no cabeçalho Authorization: Bearer {token}.");
            },
            OnForbidden = context => EscreverProblemaAsync(context.HttpContext, StatusCodes.Status403Forbidden,
                "Acesso negado", "Seu perfil não tem permissão para esta operação.")
        };
    });
builder.Services.AddAuthorization();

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

// ---------- Swagger (Swashbuckle 10 / Microsoft.OpenApi 2.x) ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AgendaAuto API",
        Version = "v1",
        Description = "API de agendamento de revisões automotivas. " +
                      "Faça login em POST /api/auth/login, copie o token e clique em Authorize."
    });

    // Lê os comentários /// (summary, remarks, response, example) dos controllers e DTOs.
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    options.IncludeXmlComments(xml, includeControllerXmlComments: true);

    // Botão Authorize: o Swagger envia "Authorization: Bearer {token}" em cada requisição.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole apenas o token (sem a palavra Bearer)."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

await DbInitializer.InicializarAsync(app.Services);

// O middleware de erros vem primeiro para capturar exceções de toda a pipeline.
app.UseMiddleware<ErroGlobalMiddleware>();

// Swagger fica sempre ligado: é a ferramenta de documentação e testes do projeto.
app.UseSwagger();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/v1/swagger.json", "AgendaAuto API v1");
    o.DocumentTitle = "AgendaAuto API";
});

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Escreve um ProblemDetails na resposta (usado nos eventos 401/403 do JWT).
static Task EscreverProblemaAsync(HttpContext http, int status, string titulo, string detalhe)
{
    var problema = new ProblemDetails
    {
        Status = status,
        Title = titulo,
        Detail = detalhe,
        Type = $"https://httpstatuses.io/{status}",
        Instance = http.Request.Path
    };
    problema.Extensions["traceId"] = http.TraceIdentifier;
    http.Response.StatusCode = status;
    return http.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
}
