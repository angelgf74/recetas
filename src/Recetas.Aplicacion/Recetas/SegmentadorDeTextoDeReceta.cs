using System.Text.RegularExpressions;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

/// <summary>
/// Reparte el texto plano que devuelve un OCR —sin ninguna estructura, solo
/// líneas— entre nombre, ingredientes y elaboración.
/// </summary>
/// <remarks>
/// Es una heurística, no un analizador completo, con la misma filosofía que
/// <see cref="AnalizadorDeIngrediente"/>: lo que no se sabe interpretar entra
/// igual como texto, en lugar de perderse. Solo devuelve <c>null</c> cuando no
/// hay ninguna línea de texto aprovechable en absoluto.
/// </remarks>
public static partial class SegmentadorDeTextoDeReceta
{
    private static readonly string[] EncabezadosDeIngredientes = ["ingredientes"];

    private static readonly string[] EncabezadosDeElaboracion =
    [
        "elaboracion",
        "preparacion",
        "modo de preparacion",
        "instrucciones",
        "pasos"
    ];

    [GeneratedRegex(@"^\s*(?:[-•*]|\d+[.)])\s*")]
    private static partial Regex PrefijoDeLista { get; }

    [GeneratedRegex(@"^\s*\d")]
    private static partial Regex EmpiezaPorDigito { get; }

    /// <param name="texto">El texto tal como lo ha devuelto el motor de OCR.</param>
    /// <returns>
    /// El borrador, o <c>null</c> si no queda ninguna línea aprovechable.
    /// <c>ConEncabezados</c> dice si se han reconocido encabezados explícitos
    /// ("Ingredientes", "Elaboración"...) o si el resultado viene de la
    /// heurística de reserva — lo necesita quien llame para decidir cuánto
    /// confiar en lo que ha salido.
    /// </returns>
    public static (RecetaImportada? Receta, bool ConEncabezados) Segmentar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return (null, false);
        }

        var lineas = texto
            .Split('\n')
            .Select(linea => linea.Trim().TrimEnd('\r'))
            .Where(linea => linea.Length > 0)
            .ToList();

        if (lineas.Count == 0)
        {
            return (null, false);
        }

        var indiceDeIngredientes = lineas.FindIndex(EsEncabezadoDeIngredientes);
        var indiceDeElaboracion = lineas.FindIndex(EsEncabezadoDeElaboracion);

        if (indiceDeIngredientes >= 0 || indiceDeElaboracion >= 0)
        {
            return (SegmentarConEncabezados(lineas, indiceDeIngredientes, indiceDeElaboracion), true);
        }

        return (SegmentarSinEncabezados(lineas), false);
    }

    private static RecetaImportada? SegmentarConEncabezados(
        List<string> lineas, int indiceDeIngredientes, int indiceDeElaboracion)
    {
        var primerEncabezado = new[] { indiceDeIngredientes, indiceDeElaboracion }
            .Where(indice => indice >= 0)
            .Min();

        var nombre = lineas.Take(primerEncabezado).FirstOrDefault();

        // Sin nombre no hay receta que importar, mismo criterio que el resto de
        // lectores de importación (011).
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        var ingredientes = indiceDeIngredientes >= 0
            ? LineasDelBloque(lineas, indiceDeIngredientes)
                .Select(linea => AnalizadorDeIngrediente.Analizar(QuitarPrefijoDeLista(linea)))
                .OfType<LineaDeIngredienteImportada>()
                .ToList()
            : [];

        var elaboracion = indiceDeElaboracion >= 0
            ? string.Join("\n", LineasDelBloque(lineas, indiceDeElaboracion).Select(QuitarPrefijoDeLista))
            : string.Empty;

        return new RecetaImportada(
            Recortar(nombre, Receta.LongitudMaximaDelNombre),
            Recortar(elaboracion, Receta.LongitudMaximaDeLaElaboracion),
            null,
            ingredientes);
    }

    /// <summary>Las líneas entre un encabezado (excluido) y el siguiente encabezado conocido (excluido).</summary>
    private static IEnumerable<string> LineasDelBloque(List<string> lineas, int indiceDelEncabezado)
    {
        for (var indice = indiceDelEncabezado + 1; indice < lineas.Count; indice++)
        {
            if (EsEncabezadoDeIngredientes(lineas[indice]) || EsEncabezadoDeElaboracion(lineas[indice]))
            {
                yield break;
            }

            yield return lineas[indice];
        }
    }

    /// <summary>
    /// Sin ningún encabezado reconocible: la primera línea es el nombre —es lo
    /// más parecido a un título que hay en una nota manuscrita—, y del resto,
    /// las que tienen forma de ingrediente (viñeta, número de lista, o empiezan
    /// por una cantidad) van a ingredientes; el resto, a elaboración.
    /// </summary>
    private static RecetaImportada? SegmentarSinEncabezados(List<string> lineas)
    {
        var nombre = lineas[0];
        var ingredientes = new List<LineaDeIngredienteImportada>();
        var pasos = new List<string>();

        foreach (var linea in lineas.Skip(1))
        {
            if (PrefijoDeLista.IsMatch(linea) || EmpiezaPorDigito.IsMatch(linea))
            {
                var ingrediente = AnalizadorDeIngrediente.Analizar(QuitarPrefijoDeLista(linea));

                if (ingrediente is not null)
                {
                    ingredientes.Add(ingrediente);
                }

                continue;
            }

            pasos.Add(linea);
        }

        return new RecetaImportada(
            Recortar(nombre, Receta.LongitudMaximaDelNombre),
            Recortar(string.Join("\n", pasos), Receta.LongitudMaximaDeLaElaboracion),
            null,
            ingredientes);
    }

    private static bool EsEncabezadoDeIngredientes(string linea) =>
        EncabezadosDeIngredientes.Contains(NormalizarEncabezado(linea));

    private static bool EsEncabezadoDeElaboracion(string linea) =>
        EncabezadosDeElaboracion.Contains(NormalizarEncabezado(linea));

    /// <summary>
    /// Compara la línea entera, no un trozo: "Ingredientes para la masa" no debe
    /// confundirse con el encabezado "Ingredientes" solo. Pasa por
    /// <see cref="TextoParaBusqueda.Normalizar"/> para que dé igual que el OCR
    /// lea "Elaboración" o "Elaboracion": es el mismo problema de comparar sin
    /// distinguir acentos que ya resuelve la búsqueda (003), no uno nuevo.
    /// </summary>
    private static string NormalizarEncabezado(string linea) =>
        TextoParaBusqueda.Normalizar(linea.TrimEnd(':'));

    private static string QuitarPrefijoDeLista(string linea) =>
        PrefijoDeLista.Replace(linea, string.Empty).Trim();

    private static string Recortar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..maximo].TrimEnd();
}
