namespace Recetas.Dominio.Recetas;

/// <summary>
/// Criterios de búsqueda, todos opcionales y combinables.
/// </summary>
/// <param name="Nombre">Texto que debe contener el nombre. Ya normalizado.</param>
/// <param name="Ingredientes">
/// Ingredientes que debe llevar la receta, ya normalizados. Se combinan con
/// <b>Y</b>: la receta tiene que llevarlos todos. Con O, cuantos más ingredientes
/// se indicaran más resultados saldrían, que es lo contrario de lo que espera
/// quien está afinando una búsqueda.
/// </param>
/// <param name="TipoDePlato">Tipo de plato exacto, si se indica.</param>
/// <param name="Etiquetas">
/// Etiquetas que debe llevar la receta, ya normalizadas. Se combinan con
/// <b>Y</b>, igual que <paramref name="Ingredientes"/> y por el mismo motivo.
/// </param>
/// <param name="Tengo">
/// Ingredientes que se tienen a mano, ya normalizados (038). A diferencia de
/// <paramref name="Ingredientes"/>, <b>no filtra</b>: ordena los resultados por
/// cuántos ingredientes de la receta no están en esta lista, de menos a más.
/// Una receta a la que le falta todo sigue apareciendo, la última.
/// </param>
/// <param name="TiempoMaximo">
/// Minutos como mucho (039). Descarta las recetas más lentas, y también las
/// que no dicen cuánto tardan: lo que no se puede confirmar, no cuenta como
/// que sí. <c>null</c> no filtra nada, igual que el resto de criterios.
/// </param>
public sealed record CriteriosDeBusqueda(
    string? Nombre,
    IReadOnlyCollection<string> Ingredientes,
    TipoDePlato? TipoDePlato,
    IReadOnlyCollection<string> Etiquetas,
    IReadOnlyCollection<string> Tengo,
    int? TiempoMaximo)
{
    /// <summary>Construye los criterios normalizando el texto tal como llega del usuario.</summary>
    public static CriteriosDeBusqueda Crear(
        string? nombre,
        IEnumerable<string>? ingredientes,
        TipoDePlato? tipoDePlato,
        IEnumerable<string>? etiquetas = null,
        IEnumerable<string>? tengo = null,
        int? tiempoMaximo = null)
    {
        // La consulta pasa por la MISMA normalización que el texto guardado. Si
        // cada lado usara reglas distintas no casarían nunca, y el fallo sería
        // silencioso: búsquedas vacías sin ningún error.
        var nombreNormalizado = TextoParaBusqueda.Normalizar(nombre);

        var ingredientesNormalizados = (ingredientes ?? [])
            .Select(TextoParaBusqueda.Normalizar)
            .Where(valor => valor.Length > 0)
            .Distinct()
            .ToList();

        var etiquetasNormalizadas = (etiquetas ?? [])
            .Select(TextoParaBusqueda.Normalizar)
            .Where(valor => valor.Length > 0)
            .Distinct()
            .ToList();

        var tengoNormalizado = (tengo ?? [])
            .Select(TextoParaBusqueda.Normalizar)
            .Where(valor => valor.Length > 0)
            .Distinct()
            .ToList();

        return new CriteriosDeBusqueda(
            nombreNormalizado.Length > 0 ? nombreNormalizado : null,
            ingredientesNormalizados,
            tipoDePlato,
            etiquetasNormalizadas,
            tengoNormalizado,
            tiempoMaximo);
    }
}
