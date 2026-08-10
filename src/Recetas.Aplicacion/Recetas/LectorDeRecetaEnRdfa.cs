using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

/// <summary>
/// Saca una receta del marcado <c>schema.org/Recipe</c> escrito como RDFa
/// (<c>typeof</c>/<c>property</c>).
/// </summary>
/// <remarks>
/// Mismo enfoque que <see cref="LectorDeRecetaEnMicrodatos"/> —un DOM real,
/// no expresiones regulares, porque el dato vive repartido en atributos de
/// un árbol anidado—, cambiando qué atributo marca cada cosa: <c>typeof</c>
/// en vez de <c>itemscope</c>/<c>itemtype</c>, <c>property</c> en vez de
/// <c>itemprop</c>. Se admite tanto sin prefijo (con <c>vocab</c> a
/// <c>schema.org</c>, lo habitual) como con prefijo (<c>schema:Recipe</c>).
/// <para>
/// Defensivo y no exhaustivo, igual que los otros dos lectores: lo que no
/// encaja en los patrones más comunes se ignora. No cubre <c>HowToSection</c>
/// con <c>itemListElement</c> anidado (033).
/// </para>
/// </remarks>
public static partial class LectorDeRecetaEnRdfa
{
    [GeneratedRegex(@"\d+")]
    private static partial Regex PrimerNumero { get; }

    private static readonly string[] EtiquetasDeMedio = ["audio", "embed", "iframe", "img", "source", "track", "video"];

    /// <summary>
    /// Devuelve el borrador, o <c>null</c> si la página no publica ninguna receta
    /// reconocible en RDFa.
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
            return null;
        }

        using (documento)
        {
            var raiz = documento.QuerySelectorAll("[typeof]").FirstOrDefault(EsItemDeReceta);
            return raiz is null ? null : Mapear(raiz);
        }
    }

    /// <summary>El tipo va en <c>typeof</c>, y puede llevar varios separados por espacio.</summary>
    private static bool EsItemDeReceta(IElement elemento)
    {
        var typeOf = elemento.GetAttribute("typeof");

        if (string.IsNullOrWhiteSpace(typeOf))
        {
            return false;
        }

        return typeOf
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(EsTipoRecipe);
    }

    private static bool EsTipoRecipe(string token) =>
        string.Equals(token, "Recipe", StringComparison.OrdinalIgnoreCase)
        || token.EndsWith(":Recipe", StringComparison.OrdinalIgnoreCase);

    private static RecetaImportada? Mapear(IElement raiz)
    {
        var propiedades = raiz.QuerySelectorAll("[property]")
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
    /// Un paso puede ser texto suelto o un ítem <c>HowToStep</c> anidado
    /// (<c>typeof="HowToStep"</c>), con su propio <c>property="text"</c> dentro.
    /// </summary>
    private static string? LeerPaso(IElement elemento)
    {
        if (!elemento.HasAttribute("typeof"))
        {
            return ValorDe(elemento)?.Trim();
        }

        var texto = elemento.QuerySelectorAll("[property]")
            .Where(hijo => DuenoDe(hijo) == elemento)
            .FirstOrDefault(hijo => EsPropiedad(hijo, "text"));

        return (texto is null ? ValorDe(elemento) : ValorDe(texto))?.Trim();
    }

    /// <summary>
    /// El elemento que posee una <c>property</c> es el <c>typeof</c> ancestro
    /// más cercano —empezando por el padre, no por sí mismo: un elemento puede
    /// llevar <c>property</c> y <c>typeof</c> a la vez cuando es, él mismo, un
    /// ítem anidado—.
    /// </summary>
    private static IElement? DuenoDe(IElement candidato)
    {
        var actual = candidato.ParentElement;

        while (actual is not null)
        {
            if (actual.HasAttribute("typeof"))
            {
                return actual;
            }

            actual = actual.ParentElement;
        }

        return null;
    }

    private static bool EsPropiedad(IElement elemento, string nombre) =>
        (elemento.GetAttribute("property") ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(token => string.Equals(token, nombre, StringComparison.OrdinalIgnoreCase)
                || token.EndsWith(":" + nombre, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// RDFa admite <c>content</c> en cualquier elemento, no solo en
    /// <c>meta</c>: se mira primero. Si no está, la misma lista de casos por
    /// etiqueta que microdatos.
    /// </summary>
    private static string? ValorDe(IElement elemento)
    {
        if (elemento.HasAttribute("content"))
        {
            return elemento.GetAttribute("content");
        }

        var etiqueta = elemento.TagName.ToLowerInvariant();

        if (EtiquetasDeMedio.Contains(etiqueta))
        {
            return elemento.GetAttribute("src");
        }

        if (etiqueta is "a" or "area" or "link")
        {
            return elemento.GetAttribute("href") ?? elemento.GetAttribute("resource");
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
