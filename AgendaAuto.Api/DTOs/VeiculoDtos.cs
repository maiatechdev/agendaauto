using System.ComponentModel.DataAnnotations;
using AgendaAuto.Api.Validation;

namespace AgendaAuto.Api.DTOs;

/// <summary>Dados para cadastrar um veículo.</summary>
public class VeiculoCriarDto
{
    /// <summary>Placa no formato antigo ou Mercosul.</summary>
    /// <example>BRA2E19</example>
    [Required(ErrorMessage = "A placa é obrigatória.")]
    [Placa]
    public string Placa { get; set; } = string.Empty;

    /// <example>Hatch 1.0 Flex</example>
    [Required(ErrorMessage = "O modelo é obrigatório.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "O modelo deve ter entre 2 e 80 caracteres.")]
    public string Modelo { get; set; } = string.Empty;

    /// <example>2021</example>
    [Range(1950, 2100, ErrorMessage = "Ano inválido.")]
    public int Ano { get; set; }

    /// <example>35000</example>
    [Range(0, 2000000, ErrorMessage = "A quilometragem deve estar entre 0 e 2.000.000.")]
    public int Quilometragem { get; set; }

    /// <summary>Dono do veículo. Usado apenas pelo Admin; para Cliente, o dono é sempre ele mesmo.</summary>
    /// <example>null</example>
    public int? UsuarioId { get; set; }
}

/// <summary>Dados para alterar um veículo (o dono não muda).</summary>
public class VeiculoAtualizarDto
{
    /// <example>BRA2E19</example>
    [Required(ErrorMessage = "A placa é obrigatória.")]
    [Placa]
    public string Placa { get; set; } = string.Empty;

    /// <example>Hatch 1.0 Flex</example>
    [Required(ErrorMessage = "O modelo é obrigatório.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "O modelo deve ter entre 2 e 80 caracteres.")]
    public string Modelo { get; set; } = string.Empty;

    /// <example>2021</example>
    [Range(1950, 2100, ErrorMessage = "Ano inválido.")]
    public int Ano { get; set; }

    /// <example>41200</example>
    [Range(0, 2000000, ErrorMessage = "A quilometragem deve estar entre 0 e 2.000.000.")]
    public int Quilometragem { get; set; }
}

/// <summary>Veículo retornado pela API.</summary>
public record VeiculoRespostaDto(
    int Id,
    string Placa,
    string Modelo,
    int Ano,
    int Quilometragem,
    int UsuarioId,
    string NomeProprietario);
