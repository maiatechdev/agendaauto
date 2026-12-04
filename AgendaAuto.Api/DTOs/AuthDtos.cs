using System.ComponentModel.DataAnnotations;
using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.DTOs;

/// <summary>Dados para o cadastro público (sempre cria perfil Cliente).</summary>
public class RegistrarDto
{
    /// <example>Maria Souza</example>
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    /// <example>maria@email.com</example>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(150, ErrorMessage = "O e-mail deve ter no máximo 150 caracteres.")]
    public string Email { get; set; } = string.Empty;

    /// <example>Senha@123</example>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 100 caracteres.")]
    public string Senha { get; set; } = string.Empty;
}

/// <summary>Credenciais de login.</summary>
public class LoginDto
{
    /// <example>maria@email.com</example>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;

    /// <example>Senha@123</example>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; set; } = string.Empty;
}

/// <summary>Dados públicos do usuário (nunca inclui a senha).</summary>
public record UsuarioRespostaDto(int Id, string Nome, string Email, Perfil Perfil);

/// <summary>Resposta do login/cadastro: o token JWT e quem é o usuário.</summary>
/// <param name="Token">Token JWT para enviar no cabeçalho Authorization: Bearer {token}.</param>
/// <param name="ExpiraEm">Data e hora (UTC) em que o token expira.</param>
/// <param name="Usuario">Usuário autenticado.</param>
public record TokenRespostaDto(string Token, DateTime ExpiraEm, UsuarioRespostaDto Usuario);
