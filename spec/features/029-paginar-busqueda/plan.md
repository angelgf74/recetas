# 029 · Paginar la búsqueda — Plan

## Enfoque

`desde` viaja como parámetro de consulta aparte de `CriteriosDeBusqueda`,
igual que `maximo` ya viaja aparte hoy: no es un criterio de búsqueda, es
un desplazamiento sobre el resultado. Se valida en el endpoint, con el
mismo patrón que `raciones` en la ficha (010): comprobar antes de tocar
nada y devolver `400` con mensaje claro.

## Implementación

1. **`IRepositorioDeRecetas.BuscarAsync`** — parámetro `desde` (`int`,
   por defecto `0`).
2. **`RepositorioDeRecetasEf.BuscarAsync`** — `.Skip(desde).Take(maximo + 1)`,
   después de `Include` y `OrderByDescending`, antes de materializar.
3. **`DoblesDeRecetas.BuscarAsync`** (test) — mismo `Skip`/`Take` en LINQ
   a objetos, para que los tests de aplicación seleccionen la misma página
   que el repositorio real.
4. **`GestionDeRecetas.BuscarAsync`** — gana `desde` y lo reenvía. El
   tope (`MaximoDeResultados`) no cambia.
5. **`RecetasEndpoints.BuscarAsync`** — parámetro de consulta `desde`
   (`int`, por defecto `0`); `400` si es negativo, antes de construir
   `CriteriosDeBusqueda`.
6. **Web**: `ClienteDeApi.BuscarAsync` gana `desde`; `Buscar.razor`
   guarda el desplazamiento actual y la lista acumulada, con un botón
   "Cargar más" que pide la página siguiente y concatena. Cambiar
   cualquier campo del formulario y reenviar el `form` reinicia todo.
7. **Android**: mismo cambio en `ClienteDeApi.buscar`, `AppViewModel` y
   `PantallaDeBusqueda`.

## Decisiones

- **Desplazamiento, no número de página.** El cliente ya sabe cuántos
  resultados tiene acumulados (`Resultados.Count`), así que pedir la
  siguiente página es `desde = acumulados.Count`, sin que el cliente
  tenga que conocer ni sincronizar el tamaño de página con el servidor.
- **Sin cursor por fecha+id.** Documentado en el "Fuera de alcance" de la
  spec: el desplazamiento simple tiene un punto débil conocido (ediciones
  concurrentes pueden repetir o saltar una fila), aceptado a propósito
  para no complicar la consulta por un caso raro a este volumen.
- **El tope de 50 sigue siendo `GestionDeRecetas.MaximoDeResultados`**,
  no algo que el cliente pueda pedir más grande: cambiar el tamaño de
  página no es el problema que esta feature resuelve.

## Riesgos

- **Resultados duplicados o saltados si algo se edita entre páginas.**
  Aceptado y documentado; no se mitiga en esta feature.
- **`Skip` sobre una consulta grande es más lento que un cursor.** A la
  escala actual (recetario personal + lo publicado) no es un problema
  real; se anota en el backlog si algún día lo fuera.
