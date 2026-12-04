using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Exceptions;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;

namespace AgendaAuto.Api.Services;

public class ServicoService : IServicoService
{
    private readonly IServicoRepository _servicos;
    private readonly IAgendamentoRepository _agendamentos;
    private readonly IUsuarioAtual _usuarioAtual;

    public ServicoService(IServicoRepository servicos, IAgendamentoRepository agendamentos, IUsuarioAtual usuarioAtual)
    {
        _servicos = servicos;
        _agendamentos = agendamentos;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<List<ServicoRespostaDto>> ListarAsync()
    {
        // Admin vê também os inativos; Cliente vê só os ativos.
        var servicos = await _servicos.ListarAsync(somenteAtivos: !_usuarioAtual.EhAdmin);
        return servicos.Select(s => s.ParaDto()).ToList();
    }

    public async Task<ServicoRespostaDto> ObterAsync(int id)
    {
        var servico = await _servicos.ObterPorIdAsync(id);
        // Para o Cliente, um serviço inativo é tratado como inexistente.
        if (servico is null || (!servico.Ativo && !_usuarioAtual.EhAdmin))
            throw new NaoEncontradoException($"Serviço {id} não encontrado.");
        return servico.ParaDto();
    }

    public async Task<ServicoRespostaDto> CriarAsync(ServicoSalvarDto dto)
    {
        GarantirAdmin();
        var servico = new Servico();
        Preencher(servico, dto);
        await _servicos.AdicionarAsync(servico);
        return servico.ParaDto();
    }

    public async Task<ServicoRespostaDto> AtualizarAsync(int id, ServicoSalvarDto dto)
    {
        GarantirAdmin();
        var servico = await _servicos.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Serviço {id} não encontrado.");
        Preencher(servico, dto);
        await _servicos.AtualizarAsync(servico);
        return servico.ParaDto();
    }

    public async Task ExcluirAsync(int id)
    {
        GarantirAdmin();
        var servico = await _servicos.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Serviço {id} não encontrado.");
        if (await _agendamentos.ExisteParaServicoAsync(id))
            throw new ConflitoException("O serviço possui agendamentos e não pode ser excluído. Em vez disso, desative-o para que não receba novos agendamentos.");
        await _servicos.RemoverAsync(servico);
    }

    /// <summary>Reforço da regra no service, além do [Authorize(Roles = "Admin")] no controller.</summary>
    private void GarantirAdmin()
    {
        if (!_usuarioAtual.EhAdmin)
            throw new AcessoNegadoException("Somente o Admin pode gerenciar serviços.");
    }

    private static void Preencher(Servico servico, ServicoSalvarDto dto)
    {
        servico.Nome = dto.Nome.Trim();
        servico.Descricao = dto.Descricao?.Trim() ?? string.Empty;
        servico.Preco = dto.Preco;
        servico.DuracaoMinutos = dto.DuracaoMinutos;
        servico.Ativo = dto.Ativo;
    }
}
