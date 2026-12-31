using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

public enum ResultadoDeFoto
{
    Correcto,

    /// <summary>La receta o la foto no existen, o no son de quien pregunta.</summary>
    NoEncontrada,

    /// <summary>El archivo no es una imagen de un formato admitido, o está vacío.</summary>
    NoEsUnaImagen,

    DemasiadoGrande
}

/// <param name="Contenido">Bytes de la imagen ya en memoria.</param>
/// <param name="Tipo">Formato deducido del contenido.</param>
public sealed record FotoDescargada(Stream Contenido, TipoDeImagen Tipo);

/// <summary>
/// Subida, consulta y borrado de fotos de receta.
/// </summary>
/// <remarks>
/// Una foto no tiene permisos propios: los hereda de su receta. Por eso todas las
/// operaciones empiezan localizando la receta y comprobando la autoría, igual que
/// en la feature 003.
/// </remarks>
public sealed class GestionDeFotos(
    IRepositorioDeRecetas recetas,
    IAlmacenDeFotos almacen,
    ILimpiadorDeImagenes limpiador,
    IEscaladorDeImagenes escalador,
    IReloj reloj)
{
    public async Task<(ResultadoDeFoto Resultado, Foto? Foto)> SubirAsync(
        Guid usuarioId,
        Guid recetaId,
        Stream contenido,
        long tamanoMaximoEnBytes,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        if (receta is null || !receta.EsDe(usuarioId))
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        // Se copia a memoria para poder mirar la cabecera y, después, escribir
        // desde el principio. El límite de tamaño lo hace acotado.
        using var enMemoria = new MemoryStream();
        await contenido.CopyToAsync(enMemoria, cancelacion);

        if (enMemoria.Length == 0)
        {
            return (ResultadoDeFoto.NoEsUnaImagen, null);
        }

        if (enMemoria.Length > tamanoMaximoEnBytes)
        {
            return (ResultadoDeFoto.DemasiadoGrande, null);
        }

        var cabecera = enMemoria.GetBuffer()
            .AsSpan(0, (int)Math.Min(DetectorDeImagen.BytesNecesarios, enMemoria.Length));

        if (!DetectorDeImagen.TryDetectar(cabecera, out var tipo))
        {
            return (ResultadoDeFoto.NoEsUnaImagen, null);
        }

        // Se limpian los metadatos ANTES de que los bytes lleguen al disco. Los
        // móviles incrustan la ubicación GPS en el EXIF, y publicar una receta con
        // la foto intacta expondría la dirección de quien la cocinó.
        enMemoria.Position = 0;
        using var limpia = await limpiador.LimpiarAsync(enMemoria, tipo, cancelacion);

        if (limpia is null)
        {
            // Cabecera de imagen válida pero contenido que no se puede decodificar.
            return (ResultadoDeFoto.NoEsUnaImagen, null);
        }

        // El tamaño que se registra es el del archivo que realmente se guarda, no
        // el que subió el cliente: al recodificar cambia.
        var foto = receta.AnadirFoto(tipo, limpia.Length, reloj.Ahora);

        // La fila primero y el archivo después.
        //
        // Al revés, un fallo al guardar la fila dejaría bytes en disco que ninguna
        // fila menciona: invisibles y ocupando espacio para siempre. En este orden,
        // el caso malo es una fila sin archivo, que da un error visible al leerla.
        await recetas.GuardarCambiosAsync(cancelacion);

        try
        {
            limpia.Position = 0;
            await almacen.GuardarAsync(foto.Id, tipo, limpia, cancelacion);

            // Las versiones reducidas salen de la imagen ya limpia, nunca del
            // archivo que subió el cliente: son las copias que más se van a ver,
            // y no deben heredar ni metadatos ni una orientación sin aplicar.
            limpia.Position = 0;
            await GuardarReducidaAsync(Miniatura, foto.Id, tipo, limpia, cancelacion);

            // La mediana también aquí y no solo al pedirla: quien sube una foto
            // vuelve a la ficha acto seguido, y esa primera vista no debe pagar
            // el escalado (050).
            limpia.Position = 0;
            await GuardarReducidaAsync(Mediana, foto.Id, tipo, limpia, cancelacion);
        }
        catch (Exception)
        {
            // Si el archivo no ha podido escribirse, se deshace la fila para no
            // dejar una foto que no se puede descargar.
            receta.QuitarFoto(foto.Id, reloj.Ahora);
            await recetas.GuardarCambiosAsync(CancellationToken.None);
            throw;
        }

        return (ResultadoDeFoto.Correcto, foto);
    }

    public async Task<(ResultadoDeFoto Resultado, FotoDescargada? Foto)> ObtenerAsync(
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        // PuedeVerla: las fotos heredan la visibilidad de su receta, así que las
        // de una receta publicada las puede descargar cualquier usuario registrado.
        // Subir y borrar, más abajo, siguen exigiendo autoría.
        if (receta is null || !receta.PuedeVerla(usuarioId))
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        var foto = receta.Fotos.FirstOrDefault(f => f.Id == fotoId);

        if (foto is null)
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        var contenido = await almacen.AbrirAsync(foto.Id, foto.Tipo, cancelacion);

        // Fila sin archivo: se responde como si no existiera. Es el caso que el
        // orden de escritura deja posible, y no hay nada que servir.
        return contenido is null
            ? (ResultadoDeFoto.NoEncontrada, null)
            : (ResultadoDeFoto.Correcto, new FotoDescargada(contenido, foto.Tipo));
    }

    /// <summary>
    /// Versión reducida de una foto, para los listados.
    /// </summary>
    /// <remarks>
    /// Si la miniatura no está en disco, se genera aquí y se guarda. Es lo que
    /// hace que las fotos subidas antes de la feature 009 acaben teniéndola sin
    /// necesidad de un script de relleno: la primera petición la crea y las
    /// siguientes ya la encuentran.
    /// </remarks>
    public Task<(ResultadoDeFoto Resultado, FotoDescargada? Foto)> ObtenerMiniaturaAsync(
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion = default) =>
        ObtenerReducidaAsync(Miniatura, usuarioId, recetaId, fotoId, cancelacion);

    /// <summary>
    /// Versión mediana de una foto, para la portada de la ficha (050).
    /// </summary>
    /// <remarks>
    /// Mismo recorrido y mismas reglas que la miniatura; cambian el ancho y el
    /// archivo. Las fotos anteriores a la 050 la ganan en la primera petición.
    /// </remarks>
    public Task<(ResultadoDeFoto Resultado, FotoDescargada? Foto)> ObtenerMedianaAsync(
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion = default) =>
        ObtenerReducidaAsync(Mediana, usuarioId, recetaId, fotoId, cancelacion);

    /// <summary>
    /// Una versión reducida de la foto: a qué ancho se escala y cómo la guarda y
    /// la recupera el almacén.
    /// </summary>
    /// <remarks>
    /// Existe para que miniatura y mediana compartan <b>una sola</b> secuencia
    /// «comprobar permisos, abrir, generar si falta». Con dos copias, el día que
    /// se toque una, la comprobación de <c>PuedeVerla</c> podría quedarse atrás
    /// en la otra, y la generación perezosa sería una puerta a las fotos privadas.
    /// </remarks>
    private sealed record VersionReducida(
        int Ancho,
        Func<Guid, TipoDeImagen, CancellationToken, Task<Stream?>> Abrir,
        Func<Guid, TipoDeImagen, Stream, CancellationToken, Task> Guardar);

    private VersionReducida Miniatura => new(
        IEscaladorDeImagenes.AnchoDeMiniatura,
        almacen.AbrirMiniaturaAsync,
        almacen.GuardarMiniaturaAsync);

    private VersionReducida Mediana => new(
        IEscaladorDeImagenes.AnchoDeFotoMediana,
        almacen.AbrirMedianaAsync,
        almacen.GuardarMedianaAsync);

    private async Task<(ResultadoDeFoto Resultado, FotoDescargada? Foto)> ObtenerReducidaAsync(
        VersionReducida version,
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        // Mismas reglas que la foto completa: una versión reducida de una receta
        // privada es tan privada como la foto de la que sale. Y va ANTES de tocar
        // el almacén: si no, pedirla generaría el archivo de una foto ajena.
        if (receta is null || !receta.PuedeVerla(usuarioId))
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        var foto = receta.Fotos.FirstOrDefault(f => f.Id == fotoId);

        if (foto is null)
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        var guardada = await version.Abrir(foto.Id, foto.Tipo, cancelacion);

        if (guardada is not null)
        {
            return (ResultadoDeFoto.Correcto, new FotoDescargada(guardada, foto.Tipo));
        }

        var original = await almacen.AbrirAsync(foto.Id, foto.Tipo, cancelacion);

        // Sin original no hay nada que escalar. Se responde como la descarga
        // completa en el mismo caso: como si la foto no existiera.
        if (original is null)
        {
            return (ResultadoDeFoto.NoEncontrada, null);
        }

        await using (original)
        {
            var generada = await GuardarReducidaAsync(version, foto.Id, foto.Tipo, original, cancelacion);

            if (generada is null)
            {
                // El original está en disco pero no se puede decodificar. No es
                // recuperable desde aquí, y servir el archivo entero en su lugar
                // sería justo lo que las versiones reducidas evitan.
                return (ResultadoDeFoto.NoEncontrada, null);
            }

            generada.Position = 0;
            return (ResultadoDeFoto.Correcto, new FotoDescargada(generada, foto.Tipo));
        }
    }

    /// <summary>
    /// Escala y guarda una versión reducida. Devuelve lo escalado, o <c>null</c>
    /// si la imagen no se ha podido decodificar.
    /// </summary>
    private async Task<Stream?> GuardarReducidaAsync(
        VersionReducida version,
        Guid fotoId,
        TipoDeImagen tipo,
        Stream imagen,
        CancellationToken cancelacion)
    {
        var reducida = await escalador.EscalarAsync(imagen, tipo, version.Ancho, cancelacion);

        if (reducida is null)
        {
            return null;
        }

        reducida.Position = 0;
        await version.Guardar(fotoId, tipo, reducida, cancelacion);

        return reducida;
    }

    /// <summary>
    /// Designa una foto propia como portada.
    /// </summary>
    /// <remarks>
    /// Exige <c>EsDe</c>, como subir y borrar: elegir portada cambia cómo se
    /// presenta la receta, no es una lectura.
    /// </remarks>
    public async Task<ResultadoDeFoto> ElegirPortadaAsync(
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        if (receta is null || !receta.EsDe(usuarioId))
        {
            return ResultadoDeFoto.NoEncontrada;
        }

        try
        {
            receta.ElegirFotoDePortada(fotoId, reloj.Ahora);
        }
        catch (ArgumentException)
        {
            // La foto no es de esta receta. Distinguirlo de "no existe" no
            // aporta nada: en los dos casos, quien pregunta no tiene nada que
            // hacer con ese identificador.
            return ResultadoDeFoto.NoEncontrada;
        }

        await recetas.GuardarCambiosAsync(cancelacion);

        return ResultadoDeFoto.Correcto;
    }

    public async Task<ResultadoDeFoto> BorrarAsync(
        Guid usuarioId,
        Guid recetaId,
        Guid fotoId,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        if (receta is null || !receta.EsDe(usuarioId))
        {
            return ResultadoDeFoto.NoEncontrada;
        }

        var foto = receta.QuitarFoto(fotoId, reloj.Ahora);

        if (foto is null)
        {
            return ResultadoDeFoto.NoEncontrada;
        }

        await recetas.GuardarCambiosAsync(cancelacion);
        await almacen.BorrarAsync(foto.Id, foto.Tipo, cancelacion);

        return ResultadoDeFoto.Correcto;
    }
}
