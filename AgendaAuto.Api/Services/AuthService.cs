using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Exceptions;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace AgendaAuto.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IPasswordHasher<Usuario> _hasher;
    private readonly ITokenService _tokens;
    private readonly IUsuarioAtual _usuarioAtual;

    public AuthService(IUsuarioRepository usuarios, IPasswordHasher<Usuario> hasher,
        ITokenService tokens, IUsuarioAtual usuarioAtual)
    {
        _usuarios = usuarios;
        _hasher = hasher;
        _tokens = tokens;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<TokenRespostaDto> RegistrarAsync(RegistrarDto dto)
    {
        var email = NormalizarEmail(dto.Email);
        if (await _usuarios.EmailExisteAsync(email))
            throw new ConflitoException("Já existe um usuário com este e-mail.");

        // Cadastro público SEMPRE cria Cliente: o perfil não vem do corpo da requisição.
        var usuario = new Usuario { Nome = dto.Nome.Trim(), Email = email, Perfil = Perfil.Cliente };
        usuario.SenhaHash = _hasher.HashPassword(usuario, dto.Senha);
        await _usuarios.AdicionarAsync(usuario);

        return CriarResposta(usuario);
    }

    public async Task<TokenRespostaDto> LoginAsync(LoginDto dto)
    {
        var usuario = await _usuarios.ObterPorEmailAsync(NormalizarEmail(dto.Email));

        // Mesma mensagem para e-mail inexistente e senha errada:
        // assim a API não revela quais e-mails estão cadastrados.
        if (usuario is null ||
            _hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, dto.Senha) == PasswordVerificationResult.Failed)
            throw new NaoAutenticadoException("E-mail ou senha inválidos.");

        return CriarResposta(usuario);
    }

    public async Task<UsuarioRespostaDto> ObterUsuarioAtualAsync()
    {
        var usuario = await _usuarios.ObterPorIdAsync(_usuarioAtual.Id)
            ?? throw new NaoAutenticadoException("Usuário do token não existe mais.");
        return ParaDto(usuario);
    }

    private TokenRespostaDto CriarResposta(Usuario usuario)
    {
        var (token, expiraEm) = _tokens.Gerar(usuario);
        return new TokenRespostaDto(token, expiraEm, ParaDto(usuario));
    }

    private static UsuarioRespostaDto ParaDto(Usuario u) => new(u.Id, u.Nome, u.Email, u.Perfil);

    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
}
