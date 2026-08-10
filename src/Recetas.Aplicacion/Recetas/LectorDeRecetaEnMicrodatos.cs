using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

/// <summary>
/// Saca una receta del marcado <c>schema.org/Recipe</c> escrito como
/// microdatos (<c>itemscope</c>/<c>itemtype</c>/<c>itemprop</c>).
/// </summary>
/// <remarks>
/// A diferencia de <see cref="LectorDeRecetaEnJsonLd"/>, aquí el dato vive
/// repartido en atributos de un árbol anidado —un <c>itemscope</c> de
/// información nutricional puede colgar dentro del <c>itemscope</c> de la
/// receta, con su propio <c>itemprop="name"</c>—, así que hace falta saber
/// qué elemento es hijo de cuál. Se usa un DOM real (AngleSharp) en vez de
/// expresiones regulares.
/// <para>
/// Defensivo y no exhaustivo, igual que el lector de JSON-LD: lo que no
/// encaja en los patrones más comunes se ignora en vez de romper la
/// importación entera. No cubre <c>HowToSection</c> con
/// <c>itemListElement</c> anidado (033).
/// </para>
/// </remarks>
public static partial class LectorDeRecetaEnMicrodatos
{
    [GeneratedRegex(@"\d+")]
    private static partial Regex PrimerNumero { get; }

    private static readonly string[] EtiquetasDeMedio = ["audio", "embed", "iframe", "img", "source", "track", "video"];

    /// <summary>
    /// Devuelve el borrador, o <c>null</c> si la página no publica ninguna receta
    /// reconocible en microdatos.
    /// </summary>
    public static RecetaImportada? Leer(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        IDocument documento;

        try
        {
            documento = new HtmlParser().ParseDocument(html);
        }
        catch
        {
            // Un HTML tan roto que ni AngleSharp lo tolera no debe tirar la
            // importación entera: se trata como "sin receta reconocible".
            return null;
        }

        using (documento)
        {
            var raiz = documento.QuerySelectorAll("[itemscope]").FirstOrDefault(EsItemDeReceta);
            return raiz is null ? null : Mapear(raiz);
        }
    }

    /// <summary>El tipo va en <c>itemtype</c>, y puede llevar varios separados por espacio.</summary>
    private static bool EsItemDeReceta(IElement elemento)
    {
        var itemtype = elemento.GetAttribute("itemtype");

        if (string.IsNullOrWhiteSpace(itemtype))
        {
            return false;
        }

        return itemtype
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(EsTipoRecipe);
    }

    private static bool EsTipoRecipe(string token) =>
        Uri.TryCreate(token, UriKind.Absolute, out var uri)
            ? string.Equals(uri.AbsolutePath.Trim('/'), "Recipe", StringComparison.OrdinalIgnoreCase)
            : string.Equals(token.Trim('/'), "Recipe", StringComparison.OrdinalIgnoreCase);

    private static RecetaImportada? Mapear(IElement raiz)
    {
        var propiedades = raiz.QuerySelectorAll("[itemprop]")
            .Where(elemento => DuenoDe(elemento) == raiz)
            .ToList();

        var elementoNombre = propiedades.FirstOrDefault(elemento => EsPropiedad(elemento, "name"));
        var nombre = elementoNombre is null ? null : ValorDe(elementoNombre);

        // Sin nombre no hay receta que importar: el único campo imprescindible.
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return null;
        }

        var ingredientes = LeerIngredientes(propiedades);
        var pasos = propiedades
            .Where(elemento => EsPropiedad(elemento, "recipeInstructions"))
            .Select(LeerPaso)
            .Where(paso => !string.IsNullOrWhiteSpace(paso));

        var elementoRaciones = propiedades.FirstOrDefault(elemento => EsPropiedad(elemento, "recipeYield"));
        var elementoImagen = propiedades.FirstOrDefault(elemento => EsPropiedad(elemento, "image"));

        return new RecetaImportada(
            Recortar(nombre.Trim(), Receta.LongitudMaximaDelNombre),
            Recortar(string.Join("\n", pasos), Receta.LongitudMaximaDeLaElaboracion),
            LeerRaciones(elementoRaciones),
            ingredientes,
            elementoImagen is null ? null : ValorDe(elementoImagen)?.Trim());
    }

    private static List<LineaDeIngredienteImportada> LeerIngredientes(IReadOnlyList<IElement> propiedades)
    {
        var lineas = new List<LineaDeIngredienteImportada>();

        foreach (var elemento in propiedades.Where(elemento => EsPropiedad(elemento, "recipeIngredient")))
        {
            var texto = ValorDe(elemento)?.Trim();

            if (string.IsNullOrWhiteSpace(texto))
            {
                continue;
            }

            var linea = AnalizadorDeIngrediente.Analizar(texto);

            if (linea is not null)
            {
                lineas.Add(linea);
            }
        }

        return lineas;
    }

    /// <summary>
    /// Un paso puede ser texto suelto o un ítem <c>HowToStep</c> anidado, con su
    /// propio <c>itemprop="text"</c> dentro.
    /// </summary>
    private static string? LeerPaso(IElement elemento)
    {
        if (!elemento.HasAttribute("itemscope"))
        {
            return ValorDe(elemento)?.Trim();
        }

        var texto = elemento.QuerySelectorAll("[itemprop]")
            .Where(hijo => DuenoDe(hijo) == elemento)
            .FirstOrDefault(hijo => EsPropiedad(hijo, "text"));

        return (texto is null ? ValorDe(elemento) : ValorDe(texto))?.Trim();
    }

    /// <summary>
    /// El elemento que posee un <c>itemprop</c> es el <c>itemscope</c> ancestro
    /// más cercano —empezando por el padre, no por sí mismo: un elemento puede
    /// llevar <c>itemprop</c> e <c>itemscope</c> a la vez cuando es, él mismo,
    /// un ítem anidado (por ejemplo un <c>HowToStep</c> dentro de
    /// <c>recipeInstructions</c>)—.
    /// </summary>
    private static IElement? DuenoDe(IElement candidato)
    {
        var actual = candidato.ParentElement;

        while (actual is not null)
        {
            if (actual.HasAttribute("itemscope"))
            {
                return actual;
            }

            actual = actual.ParentElement;
        }

        return null;
    }

    private static bool EsPropiedad(IElement elemento, string nombre) =>
        (elemento.GetAttribute("itemprop") ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(token => string.Equals(token, nombre, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// El valor de un <c>itemprop</c> depende de la etiqueta: <c>content</c> en
    /// <c>meta</c>, <c>src</c> en elementos de medio, <c>href</c> en enlaces,
    /// <c>datetime</c> en <c>time</c>, y el texto en cualquier otro caso.
    /// </summary>
    private static string? ValorDe(IElement elemento)
    {
        var etiqueta = elemento.TagName.ToLowerInvariant();

        if (etiqueta == "meta")
        {
            return elemento.GetAttribute("content");
        }

        if (EtiquetasDeMedio.Contains(etiqueta))
        {
            return elemento.GetAttribute("src");
        }

        if (etiqueta is "a" or "area" or "link")
        {
            return elemento.GetAttribute("href");
        }

        if (etiqueta == "object")
        {
            return elemento.GetAttribute("data");
        }

        if (etiqueta is "data" or "meter")
        {
            return elemento.GetAttribute("value");
        }

        if (etiqueta == "time")
        {
            var datetime = elemento.GetAttribute("datetime");
            return string.IsNullOrWhiteSpace(datetime) ? TextoDe(elemento) : datetime;
        }

        return TextoDe(elemento);
    }

    private static string? TextoDe(IElement elemento)
    {
        var texto = elemento.TextContent;
        return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }

    /// <summary>
    /// Las raciones vienen como texto ("4 raciones" o un número suelto); se
    /// queda con el primer número, igual que el lector de JSON-LD.
    /// </summary>
    private static int? LeerRaciones(IElement? elemento)
    {
        if (elemento is null)
        {
            return null;
        }

        var texto = ValorDe(elemento);

        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var numero = PrimerNumero.Match(texto);

        if (!numero.Success
            || !int.TryParse(numero.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var raciones))
        {
            return null;
        }

        return raciones >= Receta.RacionesMinimas && raciones <= Receta.RacionesMaximas ? raciones : null;
    }

    private static string Recortar(string texto, int maximo) =>
        texto.Length <= maximo ? texto : texto[..maximo].TrimEnd();
}
