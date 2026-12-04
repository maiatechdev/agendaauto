namespace AgendaAuto.Api.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public Perfil Perfil { get; set; } = Perfil.Cliente;

    public List<Veiculo> Veiculos { get; set; } = new();
}
