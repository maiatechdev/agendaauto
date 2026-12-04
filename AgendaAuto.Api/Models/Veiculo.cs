namespace AgendaAuto.Api.Models;

public class Veiculo
{
    public int Id { get; set; }

    /// <summary>Placa normalizada: maiúsculas, sem hífen (ex.: ABC1234 ou ABC1D23).</summary>
    public string Placa { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public int Ano { get; set; }
    public int Quilometragem { get; set; }

    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public List<Agendamento> Agendamentos { get; set; } = new();
}
