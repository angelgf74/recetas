# 038 · Buscar por lo que tienes — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Un criterio nuevo en `CriteriosDeBusqueda` (`Tengo`), que no filtra —no
añade ningún `Where`— sino que decide el `OrderBy` de la consulta existente
cuando se usa. El recuento de cuántos ingredientes faltan se calcula en la
misma consulta EF, como una subconsulta agregada, para no romper el
principio ya asentado en la 006/029: el filtro y el orden van en la
consulta, nunca se resuelven cargando de más y descartando en memoria.

## Implementación

1. **`src/Recetas.Dominio/Recetas/CriteriosDeBusqueda.cs`** — nuevo
   parámetro `Tengo` (`IReadOnlyCollection<string>`), normalizado y sin
   duplicados igual que `Ingredientes`/`Etiquetas`. `Crear(...)` gana un
   parámetro `tengo` opcional.
2. **`src/Recetas.Dominio/Recetas/ResultadoDeBusqueda.cs`** (nuevo) —
   `public sealed record ResultadoDeBusqueda(Receta Receta, int? IngredientesQueFaltan, int? IngredientesTotales);`
   Los dos `int?` son `null` cuando no se ha usado "Lo que tienes": no hay
   nada que mostrar, y `null` lo dice sin necesitar un booleano aparte.
3. **`src/Recetas.Dominio/Puertos/IRepositorioDeRecetas.cs`** —
   `BuscarAsync` pasa a devolver `Task<IReadOnlyCollection<ResultadoDeBusqueda>>`.
4. **`src/Recetas.Infraestructura/Persistencia/RepositorioDeRecetasEf.cs`**
   — dentro de `BuscarAsync`:
   - Los filtros existentes (visibilidad, nombre, tipo, `Ingredientes` Y,
     `Etiquetas` Y) **no cambian**.
   - Si `criterios.Tengo.Count > 0`: el `OrderByDescending(FechaDeModificacion)`
     de hoy pasa a `OrderBy(receta => receta.Ingredientes.Count(linea =>
     !criterios.Tengo.Any(item => linea.Ingrediente!.NombreParaBusqueda.Contains(item))))
     .ThenByDescending(receta => receta.FechaDeModificacion)` — mismo
     desempate que hoy cuando hay igualdad en cuántos faltan.
   - Si no, el orden no cambia.
   - `Skip`/`Take` igual que hoy.
   - Tras materializar, si `Tengo.Count > 0`, se calcula
     `IngredientesQueFaltan`/`IngredientesTotales` por receta con los
     ingredientes ya cargados (ver siguiente punto); si no, los dos quedan
     `null`.
5. **Necesita los ingredientes cargados solo cuando se usa "Lo que
   tienes"** — `Include(Ingredientes).ThenInclude(Ingrediente)` **condicional**,
   solo en esa rama. Sin "Lo que tienes" la consulta no carga nada nuevo:
   mismo coste que hoy. Con él, el `Include` recae sobre el resultado ya
   paginado (como mucho `MaximoDeResultados + 1` filas), no sobre el
   conjunto completo de candidatas — ese es precisamente el motivo de
   calcular el orden como subconsulta en el propio `OrderBy` en vez de
   traer todo a memoria para ordenarlo ahí.
6. **`src/Recetas.Aplicacion/Recetas/GestionDeRecetas.cs`** — `BuscarAsync`
   cambia su tipo de retorno de `IReadOnlyList<Receta>` a
   `IReadOnlyList<ResultadoDeBusqueda>`; la lógica de tope/`HayMas` no
   cambia, solo el tipo que envuelve.
7. **`src/Recetas.Contratos/Recetas/ContratosDeRecetas.cs`** —
   `ResumenDeReceta` gana `int? IngredientesQueFaltan = null` e
   `int? IngredientesTotales = null` al final (parámetros opcionales:
   los otros dos sitios que construyen un `ResumenDeReceta` —recetario y
   favoritos— no cambian).
8. **`src/Recetas.Api/Endpoints/RecetasEndpoints.cs`** —
   - `BuscarAsync`: lee `tengo` igual que `ingrediente`/`etiqueta`
     (`peticion.Query["tengo"]`), lo pasa a `CriteriosDeBusqueda.Crear`.
   - `AResumen` gana los dos parámetros opcionales nuevos; solo la llamada
     dentro de `BuscarAsync` los rellena, con los que trae cada
     `ResultadoDeBusqueda`.
9. **`src/Recetas.Web/Servicios/ClienteDeApi.cs`** — `BuscarAsync` gana
   `IEnumerable<string>? tengo = null`, añadido a la query string con el
   mismo patrón que `ingredientes`/`etiquetas` (repetido, no por comas).
10. **`src/Recetas.Web/Pages/Buscar.razor`** — campo nuevo "Lo que tienes"
    (mismo patrón visual que "Ingredientes"), texto de ayuda explicando el
    orden. Cada tarjeta de resultado muestra "Te faltan N de M" (o "Tienes
    todo lo que hace falta") cuando `receta.IngredientesQueFaltan is not null`.
11. **Android** —
    - `Contratos.kt`: `ResumenDeReceta` gana `ingredientesQueFaltan` e
      `ingredientesTotales`, ambos `Int? = null`.
    - `ClienteDeApi.kt`: `buscar(...)` gana `tengo: List<String> = emptyList()`,
      mismo patrón de parámetros repetidos que `ingredientes`/`etiquetas`.
    - `AppViewModel.kt`: `buscar(...)` gana `tengo: String`, mismo `split`
      que los otros dos campos.
    - `Pantallas.kt`: `PantallaDeBusqueda` — campo nuevo. `ListaDeRecetas`
      —compartida con favoritos— muestra "Te faltan N de M" cuando
      `ingredientesQueFaltan` no es nulo; en favoritos siempre es nulo, así
      que no aparece ahí sin tocar nada.

## Decisiones

- **Ordenar, no filtrar** — ver `spec.md`. Coherente con "encontrar antes
  que acumular": no esconde recetas, las prioriza.
- **Subcadena, no coincidencia exacta** — mismo criterio que el filtro Y de
  "Ingredientes" (006): el catálogo de ingredientes no distingue singular
  de plural (`TextoParaBusqueda.Normalizar` no hace ese trabajo), así que
  una comparación exacta dejaría "tomate" sin encontrar una receta que
  pide "tomates". Usar la misma dirección que ya usa el filtro Y
  (`nombreDelIngrediente.Contains(términoBuscado)`) es consistencia, no
  una elección nueva.
- **El recuento se calcula en la consulta (subconsulta agregada), no
  cargando todo y ordenando en memoria** — es la misma doctrina que ya
  fijaron 006 (visibilidad "dentro de la consulta") y 029 (paginar antes de
  traer, no traer y paginar después). Traer *todo* lo visible para
  ordenarlo en memoria no escala con el tamaño del recetario compartido y
  contradice un principio ya asentado dos veces en este proyecto.
- **El `Include` de ingredientes es condicional y recae sobre la página ya
  acotada** — sin "Lo que tienes", cero coste nuevo. Con él, como mucho
  `MaximoDeResultados + 1` filas —igual orden de magnitud que
  `BuscarPorIdAsync`, que ya carga los ingredientes de una receta cada
  vez—, nunca el conjunto completo de candidatas antes de filtrar.
- **`ResultadoDeBusqueda` como tipo nuevo del dominio, no forzar el
  recuento dentro de `Receta`** — el recuento es un dato de **esta
  búsqueda concreta** (depende de lo que haya escrito quien pregunta), no
  un atributo de la receta. Meterlo en la entidad confundiría estado
  persistente con el resultado de una consulta.

## Riesgos

- **Traducción de la subconsulta a SQL.** `receta.Ingredientes.Count(linea
  => !criterios.Tengo.Any(item => linea.Ingrediente!.NombreParaBusqueda.Contains(item)))`
  combina un `Count` correlacionado con un `Any` sobre una lista capturada
  en tiempo de ejecución — más complejo que los `Where` encadenados que ya
  usa el filtro Y de "Ingredientes" (que evita justo esta forma, con un
  `Where` por elemento en vez de un único `Any` sobre la lista entera).
  **Se valida directamente contra PostgreSQL real** (Testcontainers, igual
  que el resto de tests de integración) antes de dar la feature por
  cerrada: si no traduce, la alternativa documentada es traer el conjunto
  ya paginado por fecha (sin orden por faltantes) y, aparte, una segunda
  consulta acotada a esas mismas filas con los ingredientes cargados,
  ordenando en memoria solo esa página — nunca el conjunto completo. El
  resultado de esta validación queda anotado en `tasks.md`.
- **Empates frecuentes en "cuántos faltan".** Mitigado con el mismo
  desempate que ya existía (`FechaDeModificacion` descendente): dos
  recetas a las que les falta lo mismo mantienen el orden de siempre entre
  ellas.
- **La página siguiente puede repetir o saltar una receta** si se edita
  algo entre una página y la siguiente y eso cambia cuántos ingredientes le
  faltan. Mismo riesgo, ya aceptado, que documentó la 029 para el orden por
  fecha: no se resuelve aquí por el mismo motivo (cursor estable frente a
  ediciones concurrentes, fuera de alcance ya fijado).
