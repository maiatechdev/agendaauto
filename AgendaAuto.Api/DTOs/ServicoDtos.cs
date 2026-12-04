using System.ComponentModel.DataAnnotations;

namespace AgendaAuto.Api.DTOs;

/// <summary>Dados para cadastrar ou alterar um serviço.</summary>
public class ServicoSalvarDto
{
    /// <example>Troca de pastilhas de freio</example>
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    /// <example>Substituição das pastilhas dianteiras e verificação dos discos.</example>
    [StringLength(500, ErrorMessage = "A descrição deve ter no máximo 500 caracteres.")]
    public string Descricao { get; set; } = string.Empty;

    /// <example>280.00</example>
    [Range(0.01, 100000, ErrorMessage = "O preço deve estar entre 0,01 e 100.000.")]
    public decimal Preco { get; set; }

    /// <summary>Duração em minutos (de 15 a 600).</summary>
    /// <example>60</example>
    [Range(15, 600, ErrorMessage = "A duração deve estar entre 15 e 600 minutos.")]
    public int DuracaoMinutos { get; set; }

    /// <example>true</example>
    public bool Ativo { get; set; } = true;
}

/// <summary>Serviço retornado pela API.</summary>
public record ServicoRespostaDto(
    int Id,
    string Nome,
    string Descricao,
    decimal Preco,
    int DuracaoMinutos,
    bool Ativo);
