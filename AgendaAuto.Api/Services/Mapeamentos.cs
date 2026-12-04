using AgendaAuto.Api.DTOs;
using AgendaAuto.Api.Models;

namespace AgendaAuto.Api.Services;

/// <summary>Conversão manual de entidades para DTOs de resposta (sem AutoMapper).</summary>
public static class Mapeamentos
{
    public static VeiculoRespostaDto ParaDto(this Veiculo v) =>
        new(v.Id, v.Placa, v.Modelo, v.Ano, v.Quilometragem, v.UsuarioId, v.Usuario?.Nome ?? string.Empty);

    public static ServicoRespostaDto ParaDto(this Servico s) =>
        new(s.Id, s.Nome, s.Descricao, s.Preco, s.DuracaoMinutos, s.Ativo);

    public static AgendamentoRespostaDto ParaDto(this Agendamento a) =>
        new(a.Id,
            a.VeiculoId,
            a.Veiculo?.Placa ?? string.Empty,
            a.Veiculo?.Modelo ?? string.Empty,
            a.ServicoId,
            a.Servico?.Nome ?? string.Empty,
            a.Servico?.DuracaoMinutos ?? 0,
            a.DataHora,
            a.DataHoraFim,
            a.Status,
            a.Observacao,
            a.CriadoEm);
}
