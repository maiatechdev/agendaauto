namespace AgendaAuto.Api.Exceptions;

/// <summary>
/// Base das exceções de domínio. Cada filha define o código HTTP correspondente,
/// e o middleware global transforma a exceção em uma resposta ProblemDetails.
/// </summary>
public abstract class DominioException : Exception
{
    protected DominioException(string mensagem) : base(mensagem) { }

    public abstract int StatusCode { get; }
    public abstract string Titulo { get; }
}

/// <summary>Recurso não encontrado (404).</summary>
public class NaoEncontradoException : DominioException
{
    public NaoEncontradoException(string mensagem) : base(mensagem) { }
    public override int StatusCode => StatusCodes.Status404NotFound;
    public override string Titulo => "Recurso não encontrado";
}

/// <summary>Regra de negócio violada pelos dados enviados (400).</summary>
public class RegraNegocioException : DominioException
{
    public RegraNegocioException(string mensagem) : base(mensagem) { }
    public override int StatusCode => StatusCodes.Status400BadRequest;
    public override string Titulo => "Regra de negócio violada";
}

/// <summary>Conflito com o estado atual dos dados: duplicidade, horário ocupado etc. (409).</summary>
public class ConflitoException : DominioException
{
    public ConflitoException(string mensagem) : base(mensagem) { }
    public override int StatusCode => StatusCodes.Status409Conflict;
    public override string Titulo => "Conflito";
}

/// <summary>Usuário autenticado, mas sem permissão para o recurso (403).</summary>
public class AcessoNegadoException : DominioException
{
    public AcessoNegadoException(string mensagem) : base(mensagem) { }
    public override int StatusCode => StatusCodes.Status403Forbidden;
    public override string Titulo => "Acesso negado";
}

/// <summary>Credenciais inválidas ou usuário não identificado (401).</summary>
public class NaoAutenticadoException : DominioException
{
    public NaoAutenticadoException(string mensagem) : base(mensagem) { }
    public override int StatusCode => StatusCodes.Status401Unauthorized;
    public override string Titulo => "Não autenticado";
}
