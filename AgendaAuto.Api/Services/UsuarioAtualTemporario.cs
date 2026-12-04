namespace AgendaAuto.Api.Services;

/// <summary>
/// TEMPORÁRIO (etapa 2): enquanto não há JWT, toda requisição age como o Admin do seed (Id 1).
/// Na etapa 3 esta classe é substituída por uma implementação que lê o token.
/// </summary>
public class UsuarioAtualTemporario : IUsuarioAtual
{
    public int Id => 1;
    public bool EhAdmin => true;
}
