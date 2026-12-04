using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Exceptions;
using AgendaAuto.Api.Models;
using AgendaAuto.Api.Repositories;

namespace AgendaAuto.Api.Services;

/// <summary>
/// Regras de agendamento:
/// - não agendar no passado;
/// - segunda a sábado, das 8h às 18h, começando em hora cheia;
/// - o serviço precisa terminar até as 18h;
/// - não pode se sobrepor a outro agendamento ativo (considerando a duração);
/// - Cliente só agenda para veículo próprio;
/// - concluído não pode ser editado, cancelado nem excluído;
/// - só o Admin marca como concluído.
/// </summary>
public class AgendamentoService : IAgendamentoService
{
    public static readonly TimeSpan Abertura = new(8, 0, 0);
    public static readonly TimeSpan Fechamento = new(18, 0, 0);

    private readonly IAgendamentoRepository _agendamentos;
    private readonly IVeiculoRepository _veiculos;
    private readonly IServicoRepository _servicos;
    private readonly IUsuarioAtual _usuarioAtual;

    public AgendamentoService(IAgendamentoRepository agendamentos, IVeiculoRepository veiculos,
        IServicoRepository servicos, IUsuarioAtual usuarioAtual)
    {
        _agendamentos = agendamentos;
        _veiculos = veiculos;
        _servicos = servicos;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<List<AgendamentoRespostaDto>> ListarAsync(int? veiculoId)
    {
        int? filtroDono = _usuarioAtual.EhAdmin ? null : _usuarioAtual.Id;
        var lista = await _agendamentos.ListarAsync(filtroDono, veiculoId);
        return lista.Select(a => a.ParaDto()).ToList();
    }

    public async Task<AgendamentoRespostaDto> ObterAsync(int id) =>
        (await ObterComPermissaoAsync(id)).ParaDto();

    public async Task<AgendamentoRespostaDto> CriarAsync(AgendamentoCriarDto dto)
    {
        var dataHora = dto.DataHora!.Value;
        var veiculo = await ObterVeiculoPermitidoAsync(dto.VeiculoId);
        var servico = await _servicos.ObterPorIdAsync(dto.ServicoId)
            ?? throw new RegraNegocioException($"Serviço {dto.ServicoId} não existe.");
        if (!servico.Ativo)
            throw new RegraNegocioException("Este serviço não está disponível para agendamento.");

        ValidarHorarioDeAtendimento(dataHora, servico.DuracaoMinutos);

        // Transação + bloqueio: duas requisições simultâneas para o mesmo dia
        // não conseguem passar pela verificação de sobreposição ao mesmo tempo.
        await using var transacao = await _agendamentos.IniciarTransacaoAsync();
        await GarantirSemSobreposicaoAsync(dataHora, servico.DuracaoMinutos, ignorarId: null);

        var agendamento = new Agendamento
        {
            VeiculoId = veiculo.Id,
            Veiculo = veiculo,
            ServicoId = servico.Id,
            Servico = servico,
            DataHora = dataHora,
            Status = StatusAgendamento.Agendado,
            Observacao = dto.Observacao?.Trim(),
            // Horário local da oficina, sem fuso, no mesmo formato em que volta do banco.
            CriadoEm = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
        };
        await _agendamentos.AdicionarAsync(agendamento);
        await transacao.CommitAsync();

        return agendamento.ParaDto();
    }

    public async Task<AgendamentoRespostaDto> AtualizarAsync(int id, AgendamentoAtualizarDto dto)
    {
        var agendamento = await ObterComPermissaoAsync(id);
        var novoStatus = dto.Status!.Value;
        var novaDataHora = dto.DataHora!.Value;

        if (agendamento.Status == StatusAgendamento.Concluido)
            throw new ConflitoException("Agendamento concluído não pode ser alterado nem cancelado.");
        if (novoStatus == StatusAgendamento.Concluido && !_usuarioAtual.EhAdmin)
            throw new AcessoNegadoException("Somente o Admin pode marcar um agendamento como concluído.");

        var veiculo = agendamento.VeiculoId == dto.VeiculoId
            ? agendamento.Veiculo!
            : await ObterVeiculoPermitidoAsync(dto.VeiculoId);

        var servico = agendamento.Servico!;
        if (dto.ServicoId != agendamento.ServicoId)
        {
            servico = await _servicos.ObterPorIdAsync(dto.ServicoId)
                ?? throw new RegraNegocioException($"Serviço {dto.ServicoId} não existe.");
            if (!servico.Ativo)
                throw new RegraNegocioException("Este serviço não está disponível para agendamento.");
        }

        // As regras de horário valem quando o horário/serviço muda
        // ou quando um agendamento cancelado volta a ficar ativo.
        var mudouHorario = novaDataHora != agendamento.DataHora || servico.Id != agendamento.ServicoId;
        var reativou = agendamento.Status == StatusAgendamento.Cancelado && novoStatus != StatusAgendamento.Cancelado;
        var precisaValidarHorario = novoStatus != StatusAgendamento.Cancelado && (mudouHorario || reativou);

        await using var transacao = await _agendamentos.IniciarTransacaoAsync();
        if (precisaValidarHorario)
        {
            ValidarHorarioDeAtendimento(novaDataHora, servico.DuracaoMinutos);
            await GarantirSemSobreposicaoAsync(novaDataHora, servico.DuracaoMinutos, ignorarId: id);
        }

        agendamento.VeiculoId = veiculo.Id;
        agendamento.Veiculo = veiculo;
        agendamento.ServicoId = servico.Id;
        agendamento.Servico = servico;
        agendamento.DataHora = novaDataHora;
        agendamento.Status = novoStatus;
        agendamento.Observacao = dto.Observacao?.Trim();

        await _agendamentos.AtualizarAsync(agendamento);
        await transacao.CommitAsync();

        return agendamento.ParaDto();
    }

    public async Task ExcluirAsync(int id)
    {
        var agendamento = await ObterComPermissaoAsync(id);
        if (agendamento.Status == StatusAgendamento.Concluido)
            throw new ConflitoException("Agendamento concluído faz parte do histórico do veículo e não pode ser excluído.");
        await _agendamentos.RemoverAsync(agendamento);
    }

    /// <summary>Data futura, segunda a sábado, hora cheia, início a partir das 8h e fim até as 18h.</summary>
    private static void ValidarHorarioDeAtendimento(DateTime dataHora, int duracaoMinutos)
    {
        if (dataHora <= DateTime.Now)
            throw new RegraNegocioException("Não é possível agendar em data ou horário que já passou.");

        if (dataHora.DayOfWeek == DayOfWeek.Sunday)
            throw new RegraNegocioException("A oficina atende de segunda a sábado.");

        if (dataHora.Minute != 0 || dataHora.Second != 0 || dataHora.Millisecond != 0)
            throw new RegraNegocioException("Os agendamentos começam sempre em hora cheia (ex.: 09:00).");

        if (dataHora.TimeOfDay < Abertura || dataHora.TimeOfDay >= Fechamento)
            throw new RegraNegocioException("O atendimento é das 8h às 18h.");

        var fim = dataHora.AddMinutes(duracaoMinutos);
        if (fim > dataHora.Date.Add(Fechamento))
            throw new RegraNegocioException(
                $"O atendimento vai até as 18h. Este serviço dura {duracaoMinutos} min e terminaria às {fim:HH:mm}.");
    }

    /// <summary>
    /// Verifica, com as linhas do dia bloqueadas, se o intervalo [início, fim)
    /// se sobrepõe a algum agendamento ativo. Dois intervalos se sobrepõem
    /// quando cada um começa antes de o outro terminar.
    /// </summary>
    private async Task GarantirSemSobreposicaoAsync(DateTime inicio, int duracaoMinutos, int? ignorarId)
    {
        var fim = inicio.AddMinutes(duracaoMinutos);
        var doDia = await _agendamentos.ListarAtivosDoDiaComBloqueioAsync(inicio);

        var conflito = doDia.FirstOrDefault(a => a.Id != ignorarId && a.DataHora < fim && inicio < a.DataHoraFim);
        if (conflito is not null)
            throw new ConflitoException(
                $"Horário indisponível: já existe agendamento das {conflito.DataHora:HH:mm} às {conflito.DataHoraFim:HH:mm}.");
    }

    private async Task<Veiculo> ObterVeiculoPermitidoAsync(int veiculoId)
    {
        var veiculo = await _veiculos.ObterPorIdAsync(veiculoId)
            ?? throw new RegraNegocioException($"Veículo {veiculoId} não existe.");
        if (!_usuarioAtual.EhAdmin && veiculo.UsuarioId != _usuarioAtual.Id)
            throw new AcessoNegadoException("Você só pode agendar para os seus próprios veículos.");
        return veiculo;
    }

    private async Task<Agendamento> ObterComPermissaoAsync(int id)
    {
        var agendamento = await _agendamentos.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Agendamento {id} não encontrado.");
        if (!_usuarioAtual.EhAdmin && agendamento.Veiculo!.UsuarioId != _usuarioAtual.Id)
            throw new AcessoNegadoException("Você só pode acessar os seus próprios agendamentos.");
        return agendamento;
    }
}
