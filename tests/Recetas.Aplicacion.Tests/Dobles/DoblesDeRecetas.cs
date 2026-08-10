using Recetas.Dominio.Favoritos;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Tests.Dobles;

/// <param name="catalogo">
/// Catálogo para resolver los nombres de ingrediente al buscar. El dominio solo
/// guarda el identificador en la línea; en el repositorio real la relación la
/// resuelve EF, y aquí hay que dársela.
/// </param>
/// <param name="favoritos">
/// Marcas para poder listar las favoritas. En el repositorio real la unión la
/// hace la consulta; aquí hay que dársela igual que el catálogo.
/// </param>
public sealed class RepositorioDeRecetasEnMemoria(
    RepositorioDeIngredientesEnMemoria? catalogo = null,
    RepositorioDeFavoritosEnMemoria? favoritos = null)
    : IRepositorioDeRecetas
{
    private readonly List<Receta> _recetas = [];

    public IReadOnlyList<Receta> Todas => _recetas;

    public Task<Receta?> BuscarPorIdAsync(Guid id, CancellationToken cancelacion = default) =>
        Task.FromResult(_recetas.FirstOrDefault(receta => receta.Id == id));

    public Task<IReadOnlyCollection<Receta>> ListarPorAutorAsync(
        Guid autorId,
        CancellationToken cancelacion = default) =>
        Task.FromResult<IReadOnlyCollection<Receta>>(
            _recetas.Where(receta => receta.AutorId == autorId).ToList());

    /// <summary>
    /// En memoria las entidades ya están completas, así que devuelve lo mismo.
    /// La diferencia entre los dos métodos existe en el repositorio real, donde
    /// uno omite los ingredientes para no leer filas de más.
    /// </summary>
    public Task<IReadOnlyCollection<Receta>> ListarCompletasPorAutorAsync(
        Guid autorId,
        CancellationToken cancelacion = default) =>
        ListarPorAutorAsync(autorId, cancelacion);

    /// <summary>
    /// Reproduce el filtro de visibilidad y los criterios del repositorio real.
    /// </summary>
    /// <remarks>
    /// Que sea un doble no lo exime de la regla que importa: no devolver recetas
    /// privadas ajenas. Si aquí se relajara, los tests de aplicación pasarían con
    /// una implementación real insegura.
    /// </remarks>
    /// <remarks>
    /// No reproduce "Lo que tienes" (038, <c>criterios.Tengo</c>): nada en
    /// <c>Recetas.Aplicacion.Tests</c> ejerce ese camino hoy —está cubierto de
    /// extremo a extremo contra PostgreSQL real en <c>BusquedaTests</c>—, así
    /// que <see cref="ResultadoDeBusqueda.IngredientesQueFaltan"/> y
    /// <see cref="ResultadoDeBusqueda.IngredientesTotales"/> siempre salen
    /// <c>null</c> de este doble.
    /// </remarks>
    public Task<IReadOnlyCollection<ResultadoDeBusqueda>> BuscarAsync(
        Guid usuarioId,
        CriteriosDeBusqueda criterios,
        int maximo,
        int desde = 0,
        CancellationToken cancelacion = default)
    {
        var visibles = _recetas.Where(receta => receta.PuedeVerla(usuarioId));

        if (criterios.Nombre is { Length: > 0 } nombre)
        {
            visibles = visibles.Where(receta => receta.NombreParaBusqueda.Contains(nombre));
        }

        if (criterios.TipoDePlato is { } tipo)
        {
            visibles = visibles.Where(receta => receta.TipoDePlato == tipo);
        }

        // Todos los ingredientes, no cualquiera de ellos.
        foreach (var ingrediente in criterios.Ingredientes)
        {
            var buscado = ingrediente;

            visibles = visibles.Where(receta => receta.Ingredientes
                .Any(linea => catalogo?.NombreDeBusquedaDe(linea.IngredienteId)?.Contains(buscado) == true));
        }

        var encontradas = visibles
            .OrderByDescending(receta => receta.FechaDeModificacion)
            .Skip(desde)
            .Take(maximo + 1)
            .ToList();

        return Task.FromResult<IReadOnlyCollection<ResultadoDeBusqueda>>(
            encontradas.Select(receta => new ResultadoDeBusqueda(receta, null, null)).ToList());
    }

    /// <summary>
    /// Reproduce el filtro de visibilidad del repositorio real, y por el mismo
    /// motivo: la marca sobrevive a que el autor despublique, así que si el doble
    /// devolviera todo lo marcado, los tests pasarían con una implementación que
    /// enseña recetas retiradas.
    /// </summary>
    public Task<IReadOnlyCollection<Receta>> ListarFavoritasAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default)
    {
        var marcadas = favoritos?.Todos.Where(favorito => favorito.UsuarioId == usuarioId)
            .OrderByDescending(favorito => favorito.FechaDeMarca)
            .ToList() ?? [];

        return Task.FromResult<IReadOnlyCollection<Receta>>(
            marcadas
                .Select(favorito => _recetas.FirstOrDefault(receta => receta.Id == favorito.RecetaId))
                .Where(receta => receta is not null && receta.PuedeVerla(usuarioId))
                .ToList()!);
    }

    public Task AnadirAsync(Receta receta, CancellationToken cancelacion = default)
    {
        _recetas.Add(receta);
        return Task.CompletedTask;
    }

    public Task BorrarAsync(Receta receta, CancellationToken cancelacion = default)
    {
        _recetas.Remove(receta);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken cancelacion = default) => Task.CompletedTask;
}

public sealed class RepositorioDeFavoritosEnMemoria : IRepositorioDeFavoritos
{
    private readonly List<Favorito> _favoritos = [];

    public IReadOnlyList<Favorito> Todos => _favoritos;

    public Task<bool> EstaMarcadaAsync(
        Guid usuarioId,
        Guid recetaId,
        CancellationToken cancelacion = default) =>
        Task.FromResult(_favoritos.Any(
            favorito => favorito.UsuarioId == usuarioId && favorito.RecetaId == recetaId));

    public Task AnadirAsync(Favorito favorito, CancellationToken cancelacion = default)
    {
        _favoritos.Add(favorito);
        return Task.CompletedTask;
    }

    public Task QuitarAsync(Guid usuarioId, Guid recetaId, CancellationToken cancelacion = default)
    {
        _favoritos.RemoveAll(
            favorito => favorito.UsuarioId == usuarioId && favorito.RecetaId == recetaId);

        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken cancelacion = default) => Task.CompletedTask;
}

/// <summary>
/// Catálogo en memoria que respeta la regla que importa: un nombre normalizado,
/// una sola entidad.
/// </summary>
public sealed class RepositorioDeIngredientesEnMemoria : IRepositorioDeIngredientes
{
    private readonly Dictionary<NombreDeIngrediente, Ingrediente> _catalogo = [];

    public int Total => _catalogo.Count;

    /// <summary>Nombre normalizado de un ingrediente por su identificador.</summary>
    public string? NombreDeBusquedaDe(Guid ingredienteId) =>
        _catalogo.Values.FirstOrDefault(ingrediente => ingrediente.Id == ingredienteId)?.NombreParaBusqueda;

    public Task<IReadOnlyCollection<Ingrediente>> BuscarPorNombresAsync(
        IReadOnlyCollection<NombreDeIngrediente> nombres,
        CancellationToken cancelacion = default) =>
        Task.FromResult<IReadOnlyCollection<Ingrediente>>(
            nombres.Where(_catalogo.ContainsKey).Select(nombre => _catalogo[nombre]).ToList());

    public Task<IReadOnlyCollection<Ingrediente>> AnadirNuevosAsync(
        IReadOnlyCollection<Ingrediente> ingredientes,
        CancellationToken cancelacion = default)
    {
        foreach (var ingrediente in ingredientes)
        {
            _catalogo.TryAdd(ingrediente.Nombre, ingrediente);
        }

        return Task.FromResult<IReadOnlyCollection<Ingrediente>>(
            ingredientes.Select(ingrediente => _catalogo[ingrediente.Nombre]).ToList());
    }
}

/// <summary>Calco de <see cref="RepositorioDeIngredientesEnMemoria"/>, para etiquetas.</summary>
public sealed class RepositorioDeEtiquetasEnMemoria : IRepositorioDeEtiquetas
{
    private readonly Dictionary<NombreDeEtiqueta, Etiqueta> _catalogo = [];

    public int Total => _catalogo.Count;

    public Task<IReadOnlyCollection<Etiqueta>> BuscarPorNombresAsync(
        IReadOnlyCollection<NombreDeEtiqueta> nombres,
        CancellationToken cancelacion = default) =>
        Task.FromResult<IReadOnlyCollection<Etiqueta>>(
            nombres.Where(_catalogo.ContainsKey).Select(nombre => _catalogo[nombre]).ToList());

    public Task<IReadOnlyCollection<Etiqueta>> AnadirNuevasAsync(
        IReadOnlyCollection<Etiqueta> etiquetas,
        CancellationToken cancelacion = default)
    {
        foreach (var etiqueta in etiquetas)
        {
            _catalogo.TryAdd(etiqueta.Nombre, etiqueta);
        }

        return Task.FromResult<IReadOnlyCollection<Etiqueta>>(
            etiquetas.Select(etiqueta => _catalogo[etiqueta.Nombre]).ToList());
    }
}
