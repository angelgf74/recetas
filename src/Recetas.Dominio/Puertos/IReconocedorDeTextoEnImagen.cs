namespace Recetas.Dominio.Puertos;

/// <summary>
/// Reconoce el texto escrito en una foto (OCR).
/// </summary>
/// <remarks>
/// El dominio no sabe qué motor hay detrás ni si corre en el propio proceso o en
/// una llamada de red: solo pide bytes y recibe texto o nada.
/// </remarks>
public interface IReconocedorDeTextoEnImagen
{
    /// <summary>
    /// Devuelve el texto reconocido, o <c>null</c> si el motor no ha podido leer
    /// nada. Un único valor para cualquier fallo, mismo criterio que
    /// <see cref="IDescargadorDePaginas"/>: aquí no hay nada que distinguir para
    /// quien llama.
    /// </summary>
    Task<string?> ReconocerAsync(byte[] imagen, CancellationToken cancelacion = default);
}
