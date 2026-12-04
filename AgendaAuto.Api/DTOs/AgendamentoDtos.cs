using System.ComponentModel.DataAnnotations;
using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.DTOs;

/// <summary>Dados para criar um agendamento.</summary>
public class AgendamentoCriarDto
{
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Informe o veículo.")]
    public int VeiculoId { get; set; }

    /// <example>2</example>
    [Range(1, int.MaxValue, ErrorMessage = "Informe o serviço.")]
    public int ServicoId { get; set; }

    /// <summary>Início do atendimento, em hora cheia, de segunda a sábado, entre 8h e 18h.</summary>
    /// <example>2027-03-15T09:00:00</example>
    [Required(ErrorMessage = "A data e hora são obrigatórias.")]
    public DateTime? DataHora { get; set; }

    /// <example>Barulho ao frear.</example>
    [StringLength(500, ErrorMessage = "A observação deve ter no máximo 500 caracteres.")]
    public string? Observacao { get; set; }
}

/// <summary>Dados para alterar um agendamento (inclusive cancelar ou concluir).</summary>
public class AgendamentoAtualizarDto : AgendamentoCriarDto
{
    /// <summary>Agendado, Concluido (somente Admin) ou Cancelado.</summary>
    /// <example>Agendado</example>
    [Required(ErrorMessage = "O status é obrigatório.")]
    public StatusAgendamento? Status { get; set; }
}

/// <summary>Agendamento retornado pela API.</summary>
public record AgendamentoRespostaDto(
    int Id,
    int VeiculoId,
    string Placa,
    string Modelo,
    int ServicoId,
    string Servico,
    int DuracaoMinutos,
    DateTime DataHora,
    DateTime DataHoraFim,
    StatusAgendamento Status,
    string? Observacao,
    DateTime CriadoEm);
