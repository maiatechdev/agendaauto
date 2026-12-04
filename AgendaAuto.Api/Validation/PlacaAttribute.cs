using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AgendaAuto.Api.Validation;

/// <summary>
/// Atributo de validação customizado para placas brasileiras.
/// Aceita o formato antigo (ABC1234 ou ABC-1234) e o Mercosul (ABC1D23),
/// em maiúsculas ou minúsculas.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public partial class PlacaAttribute : ValidationAttribute
{
    public PlacaAttribute()
        : base("Placa inválida. Use o formato antigo (ABC1234 ou ABC-1234) ou Mercosul (ABC1D23).")
    {
    }

    public override bool IsValid(object? value)
    {
        // Campo vazio é responsabilidade do [Required].
        if (value is null) return true;
        if (value is not string texto) return false;

        var placa = Normalizar(texto);
        return FormatoAntigo().IsMatch(placa) || FormatoMercosul().IsMatch(placa);
    }

    /// <summary>Remove espaços e hífen e converte para maiúsculas.</summary>
    public static string Normalizar(string placa) =>
        placa.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();

    [GeneratedRegex("^[A-Z]{3}[0-9]{4}$")]
    private static partial Regex FormatoAntigo();

    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z][0-9]{2}$")]
    private static partial Regex FormatoMercosul();
}
