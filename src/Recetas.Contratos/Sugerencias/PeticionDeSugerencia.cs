using System.ComponentModel.DataAnnotations;

namespace Recetas.Contratos.Sugerencias;

/// <summary>Enviar una sugerencia al gestor externo (032).</summary>
public sealed class PeticionDeSugerencia
{
    [Required(ErrorMessage = "Escribe la sugerencia antes de enviarla.")]
    [MaxLength(LongitudMaxima, ErrorMessage = "La sugerencia no puede pasar de {1} caracteres.")]
    public string Texto { get; set; } = string.Empty;

    /// <summary>Debe coincidir con el tope del gestor de sugerencias externo.</summary>
    public const int LongitudMaxima = 2000;

    /// <summary>
    /// Uno de los valores de <c>TipoDeSugerencia</c>, como texto y no como número
    /// —igual que el tipo de plato o el motivo de denuncia— para que el contrato
    /// no dependa del orden del enumerado. Opcional: sin él, el gestor aplica su
    /// propio valor por defecto.
    /// </summary>
    public string? Tipo { get; set; }
}
