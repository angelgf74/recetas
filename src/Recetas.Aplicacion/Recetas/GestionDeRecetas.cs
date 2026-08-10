using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Recetas;

/// <param name="Nombre">Nombre de la receta.</param>
/// <param name="TipoDePlato">Tipo de plato, de la lista cerrada.</param>
/// <param name="Elaboracion">Pasos de elaboración.</param>
/// <param name="Ingredientes">Líneas de ingrediente, al menos una.</param>
/// <param name="Raciones">Para cuántas raciones son las cantidades, o <c>null</c> si no se sabe.</param>
/// <param name="Etiquetas">
/// Palabras libres, tal como las escribió el usuario. Puede estar vacía: son un
/// complemento de <paramref name="TipoDePlato"/>, no una obligación.
/// </param>
/// <param name="TiempoDePreparacion">Minutos que lleva prepararla, o <c>null</c> si no se sabe (039).</param>
public sealed record DatosDeReceta(
    string Nombre,
    TipoDePlato TipoDePlato,
    string Elaboracion,
    IReadOnlyCollection<LineaDeIngrediente> Ingredientes,
    int? Raciones = null,
    IReadOnlyCollection<string> Etiquetas = null!,
    int? TiempoDePreparacion = null);

/// <summary>
/// Resultado de las operaciones que pueden fallar por permisos o por datos.
/// </summary>
/// <remarks>
/// <see cref="NoEncontrada"/> cubre a la vez "no existe" y "no es tuya". No es
/// pereza: distinguirlos permitiría averiguar qué identificadores corresponden a
/// recetas reales de otros usuarios, y la constitución exige responder 404 y no
/// 403 justo por eso.
/// </remarks>
public enum ResultadoDeReceta
{
    Correcto,
    NoEncontrada,
    DatosNoValidos
}

/// <summary>
/// Casos de uso del recetario propio: crear, consultar, editar y borrar.
/// </summary>
/// <remarks>
/// Todos reciben el identificador del autor como parámetro aparte, nunca dentro de
/// los datos de entrada: así el cliente no puede pedir que se cree o se lea algo
/// en nombre de otro usuario.
/// </remarks>
public sealed class GestionDeRecetas(
    IRepositorioDeRecetas recetas,
    ResolverIngredientes resolverIngredientes,
    ResolverEtiquetas resolverEtiquetas,
    IAlmacenDeFotos almacenDeFotos,
    IReloj reloj)
{
    public async Task<(ResultadoDeReceta Resultado, Receta? Receta)> CrearAsync(
        Guid autorId,
        DatosDeReceta datos,
        CancellationToken cancelacion = default)
    {
        var lineas = await resolverIngredientes.EjecutarAsync(datos.Ingredientes, cancelacion);

        if (lineas is null)
        {
            return (ResultadoDeReceta.DatosNoValidos, null);
        }

        var etiquetaIds = await resolverEtiquetas.EjecutarAsync(datos.Etiquetas ?? [], cancelacion);

        if (etiquetaIds is null)
        {
            return (ResultadoDeReceta.DatosNoValidos, null);
        }

        Receta receta;

        try
        {
            // La visibilidad no se pasa: Receta.Crear la fija en Privada y no hay
            // forma de pedir otra cosa. Publicar llega con la feature 005.
            receta = Receta.Crear(
                autorId, datos.Nombre, datos.TipoDePlato, datos.Elaboracion, reloj.Ahora, datos.Raciones,
                datos.TiempoDePreparacion);
            receta.ReemplazarIngredientes(lineas);
            receta.ReemplazarEtiquetas(etiquetaIds);
        }
        catch (ArgumentException)
        {
            return (ResultadoDeReceta.DatosNoValidos, null);
        }

        await recetas.AnadirAsync(receta, cancelacion);

        return (ResultadoDeReceta.Correcto, receta);
    }

    public async Task<(ResultadoDeReceta Resultado, Receta? Receta)> ObtenerAsync(
        Guid usuarioId,
        Guid recetaId,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        // PuedeVerla, no EsDe: leer vale también si la receta está publicada.
        // Editar, borrar y publicar siguen exigiendo autoría, más abajo.
        //
        // Que no exista y que no se pueda ver comparten salida a propósito.
        return receta is null || !receta.PuedeVerla(usuarioId)
            ? (ResultadoDeReceta.NoEncontrada, null)
            : (ResultadoDeReceta.Correcto, receta);
    }

    public Task<IReadOnlyCollection<Receta>> ListarMiasAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default) =>
        recetas.ListarPorAutorAsync(usuarioId, cancelacion);

    /// <summary>Tope de resultados de una página de búsqueda.</summary>
    /// <remarks>
    /// Devolver una lista sin límite es un riesgo real: una búsqueda sin criterios
    /// traería todo lo visible. Cada página se acota a este tope; <c>desde</c>
    /// (029) es lo que permite pedir la siguiente.
    /// </remarks>
    public const int MaximoDeResultados = 50;

    /// <param name="desde">
    /// Desplazamiento sobre el resultado, para pedir la página siguiente (029). No
    /// es un criterio de búsqueda: por eso va aparte de <paramref name="criterios"/>,
    /// igual que en <see cref="IRepositorioDeRecetas.BuscarAsync"/>.
    /// </param>
    public async Task<(IReadOnlyList<ResultadoDeBusqueda> Resultados, bool HayMas)> BuscarAsync(
        Guid usuarioId,
        CriteriosDeBusqueda criterios,
        int desde = 0,
        CancellationToken cancelacion = default)
    {
        // El repositorio devuelve uno más que el tope justo para poder decirlo.
        var encontradas = await recetas.BuscarAsync(usuarioId, criterios, MaximoDeResultados, desde, cancelacion);

        var hayMas = encontradas.Count > MaximoDeResultados;

        return (encontradas.Take(MaximoDeResultados).ToList(), hayMas);
    }

    public async Task<ResultadoDeReceta> ActualizarAsync(
        Guid usuarioId,
        Guid recetaId,
        DatosDeReceta datos,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        if (receta is null || !receta.EsDe(usuarioId))
        {
            return ResultadoDeReceta.NoEncontrada;
        }

        var lineas = await resolverIngredientes.EjecutarAsync(datos.Ingredientes, cancelacion);

        if (lineas is null)
        {
            return ResultadoDeReceta.DatosNoValidos;
        }

        var etiquetaIds = await resolverEtiquetas.EjecutarAsync(datos.Etiquetas ?? [], cancelacion);

        if (etiquetaIds is null)
        {
            return ResultadoDeReceta.DatosNoValidos;
        }

        try
        {
            receta.Actualizar(
                datos.Nombre, datos.TipoDePlato, datos.Elaboracion, reloj.Ahora, datos.Raciones,
                datos.TiempoDePreparacion);
            receta.ReemplazarIngredientes(lineas);
            receta.ReemplazarEtiquetas(etiquetaIds);
        }
        catch (ArgumentException)
        {
            return ResultadoDeReceta.DatosNoValidos;
        }

        await recetas.GuardarCambiosAsync(cancelacion);

        return ResultadoDeReceta.Correcto;
    }

    /// <summary>
    /// Cambia la visibilidad de una receta propia.
    /// </summary>
    /// <remarks>
    /// Exige autoría (<c>EsDe</c>), no solo poder verla: si aceptara
    /// <c>PuedeVerla</c>, cualquier usuario podría despublicar las recetas
    /// públicas de los demás.
    /// </remarks>
    public async Task<ResultadoDeReceta> CambiarVisibilidadAsync(
        Guid usuarioId,
        Guid recetaId,
        bool publicar,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        // Autoría, sin excepciones. La retirada por moderación vive en su propio
        // caso de uso (`RetirarPorModeracion`, feature 020) desde que dejó de ser
        // la misma operación: aquella avisa por correo al autor y esta no.
        if (receta is null || !receta.EsDe(usuarioId))
        {
            return ResultadoDeReceta.NoEncontrada;
        }

        if (publicar)
        {
            receta.Publicar(reloj.Ahora);
        }
        else
        {
            receta.Despublicar(reloj.Ahora);
        }

        await recetas.GuardarCambiosAsync(cancelacion);

        return ResultadoDeReceta.Correcto;
    }

    public async Task<ResultadoDeReceta> BorrarAsync(
        Guid usuarioId,
        Guid recetaId,
        CancellationToken cancelacion = default)
    {
        var receta = await recetas.BuscarPorIdAsync(recetaId, cancelacion);

        if (receta is null || !receta.EsDe(usuarioId))
        {
            return ResultadoDeReceta.NoEncontrada;
        }

        // Los archivos primero, las filas después.
        //
        // La cascada de la base de datos borra las filas de las fotos, pero no
        // toca el disco: hacerlo al revés dejaría archivos que ninguna fila
        // menciona, invisibles y ocupando espacio para siempre. En este orden, un
        // fallo deja la receta intacta y la operación se puede repetir.
        //
        // Que un archivo concreto ya no esté no aborta el borrado: el almacén
        // trata "ya no existe" como éxito, porque el objetivo es que deje de estar.
        foreach (var foto in receta.Fotos)
        {
            await almacenDeFotos.BorrarAsync(foto.Id, foto.Tipo, cancelacion);
        }

        await recetas.BorrarAsync(receta, cancelacion);

        return ResultadoDeReceta.Correcto;
    }
}
