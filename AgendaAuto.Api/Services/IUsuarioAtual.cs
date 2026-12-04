namespace AgendaAuto.Api.Services;

/// <summary>
/// Quem está fazendo a requisição. Os services usam esta interface para
/// aplicar as regras de perfil e de dono, sem depender de HTTP.
/// </summary>
public interface IUsuarioAtual
{
    int Id { get; }
    bool EhAdmin { get; }
}
