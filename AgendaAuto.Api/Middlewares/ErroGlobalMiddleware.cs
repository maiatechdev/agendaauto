using AgendaAuto.Api.Exceptions;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace AgendaAuto.Api.Middlewares;

/// <summary>
/// Captura qualquer exceção não tratada e devolve um ProblemDetails (RFC 9457).
/// - Exceções de domínio viram 400/403/404/409 com a mensagem da regra.
/// - Violação de índice único ou deadlock no MySQL vira 409 (requisições simultâneas).
/// - Qualquer outro erro vira 500 com mensagem genérica: o stack trace só vai para o log.
/// </summary>
public class ErroGlobalMiddleware
{
    private const int MySqlChaveDuplicada = 1062;
    private const int MySqlDeadlock = 1213;
    private const int MySqlTempoDeBloqueioEsgotado = 1205;

    private readonly RequestDelegate _next;
    private readonly ILogger<ErroGlobalMiddleware> _logger;

    public ErroGlobalMiddleware(RequestDelegate next, ILogger<ErroGlobalMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DominioException ex)
        {
            await EscreverAsync(context, ex.StatusCode, ex.Titulo, ex.Message);
        }
        catch (Exception ex) when (CodigoMySql(ex) is MySqlChaveDuplicada)
        {
            _logger.LogWarning(ex, "Violação de índice único.");
            await EscreverAsync(context, StatusCodes.Status409Conflict, "Conflito",
                "O registro conflita com outro já existente (placa, e-mail ou horário duplicado).");
        }
        catch (Exception ex) when (CodigoMySql(ex) is MySqlDeadlock or MySqlTempoDeBloqueioEsgotado)
        {
            _logger.LogWarning(ex, "Concorrência ao gravar agendamento.");
            await EscreverAsync(context, StatusCodes.Status409Conflict, "Conflito",
                "Outra requisição alterou a agenda ao mesmo tempo. Tente novamente.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro não tratado em {Metodo} {Caminho}", context.Request.Method, context.Request.Path);
            await EscreverAsync(context, StatusCodes.Status500InternalServerError, "Erro interno",
                "Ocorreu um erro inesperado. Tente novamente mais tarde.");
        }
    }

    /// <summary>Procura um MySqlException na cadeia de InnerException e devolve o código do erro.</summary>
    private static int? CodigoMySql(Exception ex)
    {
        for (var atual = ex; atual is not null; atual = atual.InnerException)
            if (atual is MySqlException mysql)
                return mysql.Number;
        return null;
    }

    private static async Task EscreverAsync(HttpContext context, int status, string titulo, string detalhe)
    {
        if (context.Response.HasStarted) return;

        var problema = new ProblemDetails
        {
            Status = status,
            Title = titulo,
            Detail = detalhe,
            Type = $"https://httpstatuses.io/{status}",
            Instance = context.Request.Path
        };
        problema.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
    }
}
