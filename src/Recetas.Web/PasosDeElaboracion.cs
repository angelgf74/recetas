using System.Text.RegularExpressions;

namespace Recetas.Web;

/// <summary>
/// La elaboración de una receta, partida en pasos para pintarla.
/// </summary>
/// <remarks>
/// La API guarda la elaboración como un solo texto. Partirla en párrafos y
/// numerarlos es decisión de presentación, igual que antes lo era partirla: por
/// eso vive en la web y no en el dominio. Android tendrá que repetir la regla
/// cuando numere los suyos.
/// </remarks>
/// <param name="Pasos">Un elemento por párrafo no vacío, sin espacios sobrantes.</param>
/// <param name="SeNumeran">Si la interfaz debe ponerles número.</param>
public sealed partial record PasosDeElaboracion(IReadOnlyList<string> Pasos, bool SeNumeran)
{
    public static PasosDeElaboracion De(string elaboracion)
    {
        var pasos = elaboracion
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        // Un único párrafo no se numera: no hay otro paso del que distinguirlo.
        // Y si el autor ya numeró alguno a mano, no se numera ninguno: poner el
        // número encima daría «1. 1. Batir», y numerar solo los demás dejaría
        // una lista con saltos.
        var seNumeran = pasos.Count > 1 && !pasos.Any(paso => NumeracionPropia().IsMatch(paso));

        return new PasosDeElaboracion(pasos, seNumeran);
    }

    /// <summary>
    /// «1.», «2)», «3 -», «4:», «5º» o «Paso 6:» al principio del párrafo.
    /// </summary>
    /// <remarks>
    /// Una cifra sola no basta: «200 g de harina» o «2 huevos» empiezan por un
    /// número y no están numerados. Hace falta el separador, y que detrás no
    /// venga otra cifra, para no tomar «1.5 litros» o «1-2 minutos» por un «1.».
    /// </remarks>
    [GeneratedRegex(@"^(?:paso\s+)?\d{1,2}\s*[.)\-:ºª](?!\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumeracionPropia();
}
