namespace AgendaAuto.Api.Models;

public class Agendamento
{
    public int Id { get; set; }

    public int VeiculoId { get; set; }
    public Veiculo? Veiculo { get; set; }

    public int ServicoId { get; set; }
    public Servico? Servico { get; set; }

    /// <summary>Data e hora de início (horário local da oficina, sempre em hora cheia).</summary>
    public DateTime DataHora { get; set; }
    public StatusAgendamento Status { get; set; } = StatusAgendamento.Agendado;
    public string? Observacao { get; set; }
    public DateTime CriadoEm { get; set; }

    /// <summary>Horário em que o serviço termina, calculado pela duração.</summary>
    public DateTime DataHoraFim => DataHora.AddMinutes(Servico?.DuracaoMinutos ?? 0);
}
