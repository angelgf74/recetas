using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

public enum ResultadoDeImportacionDeFoto
{
    Correcto,

    /// <summary>El archivo no es una imagen JPEG, PNG o WebP, o está vacío.</summary>
    FormatoNoValido,

    DemasiadoGrande,

    /// <summary>El motor de OCR no ha podido leer nada. Un único valor, mismo criterio que la 011.</summary>
    NoSePudoLeer,

    /// <summary>Se ha reconocido texto, pero no queda ninguna línea aprovechable.</summary>
    SinReceta
}

/// <summary>
/// Lee una receta de una foto —de un libro o de una nota manuscrita— y
/// devuelve un <b>borrador</b>, igual que <see cref="ImportarReceta"/> con una
/// URL.
/// </summary>
/// <remarks>
/// Caso de uso hermano de <see cref="ImportarReceta"/>, no una ampliación
/// suya: el disparador es un archivo, no una dirección, así que aquí no hay
/// SSRF que contener y sí un motor de OCR del que depender. No toca el
/// repositorio ni guarda la foto: el usuario revisa el borrador y es su envío
/// el que crea la receta.
/// </remarks>
public sealed class ImportarRecetaDesdeFoto(IReconocedorDeTextoEnImagen ocr)
{
    public async Task<(ResultadoDeImportacionDeFoto Resultado, RecetaImportada? Receta)> EjecutarAsync(
        Stream contenido,
        long tamanoMaximoEnBytes,
        CancellationToken cancelacion = default)
    {
        using var enMemoria = new MemoryStream();
        await contenido.CopyToAsync(enMemoria, cancelacion);

        if (enMemoria.Length == 0)
        {
            return (ResultadoDeImportacionDeFoto.FormatoNoValido, null);
        }

        if (enMemoria.Length > tamanoMaximoEnBytes)
        {
            return (ResultadoDeImportacionDeFoto.DemasiadoGrande, null);
        }

        var bytes = enMemoria.ToArray();
        var cabecera = bytes.AsSpan(0, Math.Min(DetectorDeImagen.BytesNecesarios, bytes.Length));

        if (!DetectorDeImagen.TryDetectar(cabecera, out _))
        {
            return (ResultadoDeImportacionDeFoto.FormatoNoValido, null);
        }

        var texto = await ocr.ReconocerAsync(bytes, cancelacion);

        if (texto is null)
        {
            return (ResultadoDeImportacionDeFoto.NoSePudoLeer, null);
        }

        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        return receta is null
            ? (ResultadoDeImportacionDeFoto.SinReceta, null)
            : (ResultadoDeImportacionDeFoto.Correcto, receta);
    }
}
