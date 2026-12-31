namespace Recetas.Web;

/// <summary>
/// En qué tamaño se pide una foto a la API.
/// </summary>
/// <remarks>
/// Cada uno es un endpoint distinto y un archivo distinto en el servidor. Elegir
/// el más pequeño que sirva importa más de lo que parece: las fotos viajan en
/// base64, un 33 % más pesadas.
/// </remarks>
public enum TamanoDeFoto
{
    /// <summary>El archivo entero. Solo el visor, que es donde se mira la foto.</summary>
    Completa,

    /// <summary>960 px de ancho (050). La portada de la ficha.</summary>
    Mediana,

    /// <summary>320 px de ancho (009). Listados y tira de la ficha.</summary>
    Miniatura
}
