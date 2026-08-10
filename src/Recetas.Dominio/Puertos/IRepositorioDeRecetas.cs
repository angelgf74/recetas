using Recetas.Dominio.Recetas;

namespace Recetas.Dominio.Puertos;

public interface IRepositorioDeRecetas
{
    /// <summary>
    /// Busca una receta por su identificador, con los ingredientes cargados.
    /// </summary>
    /// <remarks>
    /// Devuelve la receta sea de quien sea: comprobar la autoría es cosa del caso
    /// de uso, con <see cref="Receta.EsDe"/>. Filtrar aquí por autor escondería la
    /// regla en la capa equivocada y haría imposible que la 005 sirva las públicas
    /// de otros.
    /// </remarks>
    Task<Receta?> BuscarPorIdAsync(Guid id, CancellationToken cancelacion = default);

    /// <summary>Recetas de un autor, sin las líneas de ingrediente.</summary>
    Task<IReadOnlyCollection<Receta>> ListarPorAutorAsync(Guid autorId, CancellationToken cancelacion = default);

    /// <summary>
    /// Todas las recetas del autor <b>con sus ingredientes y sus fotos</b>.
    /// </summary>
    /// <remarks>
    /// Separado de <see cref="ListarPorAutorAsync"/> a propósito: aquel omite los
    /// ingredientes porque el listado no los pinta y traerlos multiplicaría las
    /// filas leídas. Aquí hacen falta todos, y quien exporta no puede enterarse
    /// por las malas de que faltaba la mitad de cada receta.
    /// </remarks>
    Task<IReadOnlyCollection<Receta>> ListarCompletasPorAutorAsync(
        Guid autorId,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Busca entre lo que ese usuario puede ver: sus recetas —privadas o
    /// públicas— y las publicadas por otros.
    /// </summary>
    /// <remarks>
    /// El filtro de visibilidad es responsabilidad de la implementación y debe ir
    /// <b>dentro de la consulta</b>, no descartando después en memoria. Buscar es
    /// la primera operación que mira muchas recetas de golpe, y filtrar al final
    /// dejaría abierto que una refactorización devolviera la lista antes de
    /// aplicar la condición.
    /// <para>
    /// Devuelve <see cref="ResultadoDeBusqueda"/> y no <see cref="Receta"/> a
    /// secas por <c>criterios.Tengo</c> (038): cuántos ingredientes faltan es un
    /// dato de esta búsqueda, no de la receta.
    /// </para>
    /// </remarks>
    /// <param name="maximo">Tope de resultados. Se pide uno más para saber si hay recorte.</param>
    /// <param name="desde">
    /// Desplazamiento para pedir la página siguiente (029). No es un criterio de
    /// búsqueda, así que va aparte de <paramref name="criterios"/>.
    /// </param>
    Task<IReadOnlyCollection<ResultadoDeBusqueda>> BuscarAsync(
        Guid usuarioId,
        CriteriosDeBusqueda criterios,
        int maximo,
        int desde = 0,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Recetas que ese usuario tiene marcadas como favoritas <b>y todavía puede
    /// ver</b>, de la más recientemente marcada a la más antigua. Sin ingredientes,
    /// como el resto de listados.
    /// </summary>
    /// <remarks>
    /// El filtro de visibilidad va <b>dentro de la consulta</b>, igual que en
    /// <see cref="BuscarAsync"/> y por una razón más fuerte: la marca sobrevive a
    /// que el autor despublique, así que sin ese filtro los favoritos serían una
    /// forma de seguir viendo lo que alguien dejó de compartir — o lo que se
    /// retiró por moderación.
    /// </remarks>
    Task<IReadOnlyCollection<Receta>> ListarFavoritasAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default);

    Task AnadirAsync(Receta receta, CancellationToken cancelacion = default);

    Task BorrarAsync(Receta receta, CancellationToken cancelacion = default);

    Task GuardarCambiosAsync(CancellationToken cancelacion = default);
}
