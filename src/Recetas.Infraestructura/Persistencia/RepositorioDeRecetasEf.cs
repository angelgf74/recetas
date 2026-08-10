using Microsoft.EntityFrameworkCore;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Infraestructura.Persistencia;

public sealed class RepositorioDeRecetasEf(RecetasDbContext contexto) : IRepositorioDeRecetas
{
    public Task<Receta?> BuscarPorIdAsync(Guid id, CancellationToken cancelacion = default) =>
        contexto.Recetas
            // Carga explícita de las líneas y de su ingrediente: sin esto, pintar
            // la ficha dispararía una consulta por ingrediente.
            .Include(receta => receta.Ingredientes)
            .ThenInclude(linea => linea.Ingrediente)
            // Las fotos también: son pocas por receta y la ficha siempre las
            // necesita, igual que el borrado, que debe conocerlas para borrar sus
            // archivos del disco.
            .Include(receta => receta.Fotos)
            // Y las etiquetas, que la ficha muestra junto al tipo de plato.
            .Include(receta => receta.Etiquetas)
            .ThenInclude(vinculo => vinculo.Etiqueta)
            .FirstOrDefaultAsync(receta => receta.Id == id, cancelacion);

    public async Task<IReadOnlyCollection<Receta>> ListarCompletasPorAutorAsync(
        Guid autorId,
        CancellationToken cancelacion = default) =>
        // Todo cargado: esto alimenta la exportación de datos, donde una receta a
        // medias es una receta perdida para quien se la lleva.
        await contexto.Recetas
            .Include(receta => receta.Ingredientes)
            .ThenInclude(linea => linea.Ingrediente)
            .Include(receta => receta.Fotos)
            .Where(receta => receta.AutorId == autorId)
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyCollection<Receta>> ListarPorAutorAsync(
        Guid autorId,
        CancellationToken cancelacion = default) =>
        // Sin los ingredientes: el listado no los muestra, y traerlos multiplicaría
        // las filas leídas sin que nadie las use. Las fotos sí, desde la 009: el
        // listado pinta la portada, y sin ellas cargadas saldría siempre vacía.
        await contexto.Recetas
            .Include(receta => receta.Fotos)
            .Where(receta => receta.AutorId == autorId)
            .OrderByDescending(receta => receta.FechaDeModificacion)
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyCollection<Receta>> ListarFavoritasAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default) =>
        // Se parte de los favoritos y se une con las recetas, en lugar de traer las
        // marcas y luego las recetas: una consulta, y el filtro de visibilidad
        // aplicado por la base de datos.
        //
        // Ese filtro es lo que impide que los favoritos sirvan para seguir viendo
        // algo que su autor dejó de compartir —o que se retiró por moderación—: la
        // marca sobrevive al cambio de visibilidad a propósito, así que si no se
        // comprobara aquí, no se comprobaría en ninguna parte.
        await (from favorito in contexto.Favoritos
               where favorito.UsuarioId == usuarioId
               join receta in contexto.Recetas.Include(receta => receta.Fotos)
                   on favorito.RecetaId equals receta.Id
               where receta.AutorId == usuarioId || receta.Visibilidad == Visibilidad.Publica
               orderby favorito.FechaDeMarca descending
               select receta)
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyCollection<ResultadoDeBusqueda>> BuscarAsync(
        Guid usuarioId,
        CriteriosDeBusqueda criterios,
        int maximo,
        int desde = 0,
        CancellationToken cancelacion = default)
    {
        // El filtro de visibilidad es LO PRIMERO y va en la consulta.
        //
        // Se podría cargar todo y descartar después en memoria, y funcionaría
        // igual mientras el código fuera correcto. Pero entonces existiría un
        // momento en el que las recetas privadas de otros están cargadas y solo
        // una condición las separa de la respuesta. Aquí no llegan a salir de la
        // base de datos.
        var consulta = contexto.Recetas
            .Where(receta => receta.AutorId == usuarioId || receta.Visibilidad == Visibilidad.Publica);

        if (criterios.Nombre is { Length: > 0 } nombre)
        {
            // Contra la columna normalizada, que ya está en minúsculas y sin
            // acentos, igual que el texto de la consulta.
            consulta = consulta.Where(receta => receta.NombreParaBusqueda.Contains(nombre));
        }

        if (criterios.TipoDePlato is { } tipo)
        {
            consulta = consulta.Where(receta => receta.TipoDePlato == tipo);
        }

        if (criterios.TiempoMaximo is { } tiempoMaximo)
        {
            // Excluye también lo que no declara tiempo (039): lo que no se puede
            // confirmar, no cuenta como que sí, igual que el resto de criterios.
            consulta = consulta.Where(receta =>
                receta.TiempoDePreparacion != null && receta.TiempoDePreparacion <= tiempoMaximo);
        }

        // Un Where por ingrediente, no un Contains sobre la lista: así se exige
        // que estén TODOS. Un único Any con una lista significaría "cualquiera de
        // ellos", que es lo contrario de lo que se busca al afinar.
        foreach (var ingrediente in criterios.Ingredientes)
        {
            var buscado = ingrediente;

            consulta = consulta.Where(receta => receta.Ingredientes
                .Any(linea => linea.Ingrediente!.NombreParaBusqueda.Contains(buscado)));
        }

        // Mismo patrón que los ingredientes: un Where por etiqueta pedida, no un
        // único Any con la lista entera, para exigir que estén todas.
        foreach (var etiqueta in criterios.Etiquetas)
        {
            var buscada = etiqueta;

            consulta = consulta.Where(receta => receta.Etiquetas
                .Any(vinculo => vinculo.Etiqueta!.NombreParaBusqueda.Contains(buscada)));
        }

        // "Lo que tienes" (038) no filtra: cambia el orden. Con él, primero las
        // recetas a las que menos les falta; sin él, por fecha de modificación
        // como siempre. El recuento se calcula como parte de la propia consulta
        // —no cargando todo y ordenando en memoria—, para que el Skip/Take de
        // abajo lo aplique la base de datos, igual que con cualquier otro orden.
        consulta = criterios.Tengo.Count > 0
            ? consulta
                .OrderBy(receta => receta.Ingredientes.Count(linea =>
                    !criterios.Tengo.Any(tenido => linea.Ingrediente!.NombreParaBusqueda.Contains(tenido))))
                .ThenByDescending(receta => receta.FechaDeModificacion)
            : consulta.OrderByDescending(receta => receta.FechaDeModificacion);

        if (criterios.Tengo.Count > 0)
        {
            // Solo aquí hacen falta los ingredientes cargados, y solo recaen
            // sobre la página ya acotada por Skip/Take —como mucho maximo + 1
            // filas—, no sobre el conjunto completo de candidatas.
            consulta = consulta
                .Include(receta => receta.Ingredientes)
                .ThenInclude(linea => linea.Ingrediente);
        }

        var encontradas = await consulta
            // Igual que en el recetario: hacen falta para la portada del resultado.
            // Va al final para no estorbar a los filtros de arriba.
            .Include(receta => receta.Fotos)
            // Salta las páginas ya vistas (029) y pide uno más que el tope de esta
            // página: si vuelve, es que hay recorte.
            .Skip(desde)
            .Take(maximo + 1)
            .ToListAsync(cancelacion);

        if (criterios.Tengo.Count == 0)
        {
            return encontradas
                .Select(receta => new ResultadoDeBusqueda(receta, null, null))
                .ToList();
        }

        // Con los ingredientes ya cargados por el Include de arriba, el recuento
        // final es en memoria, pero solo sobre esta página pequeña.
        return encontradas
            .Select(receta =>
            {
                var faltan = receta.Ingredientes.Count(linea =>
                    !criterios.Tengo.Any(tenido => linea.Ingrediente!.NombreParaBusqueda.Contains(tenido)));

                return new ResultadoDeBusqueda(receta, faltan, receta.Ingredientes.Count);
            })
            .ToList();
    }

    public async Task AnadirAsync(Receta receta, CancellationToken cancelacion = default)
    {
        await contexto.Recetas.AddAsync(receta, cancelacion);
        await contexto.SaveChangesAsync(cancelacion);
    }

    public async Task BorrarAsync(Receta receta, CancellationToken cancelacion = default)
    {
        // Las líneas caen por la cascada declarada en la configuración.
        contexto.Recetas.Remove(receta);
        await contexto.SaveChangesAsync(cancelacion);
    }

    public Task GuardarCambiosAsync(CancellationToken cancelacion = default) =>
        contexto.SaveChangesAsync(cancelacion);
}
