# 029 · Paginar la búsqueda

**Estado:** hecha

## Qué hace

`GET /recetas/busqueda` admite un parámetro `desde` para pedir la página
siguiente de resultados. La web y Android ofrecen "Cargar más" cuando la
respuesta dice que hay más, en vez del aviso de "afina la búsqueda" que
era toda la respuesta hasta ahora.

## Por qué

La 006 puso un tope de 50 resultados con un aviso de que se habían
recortado, y lo dejó anotado como "la mitad barata del problema: la
paginación entra cuando este tope moleste". Con más recetas publicadas
en el recetario compartido, una búsqueda amplia (o sin criterios) puede
superar el tope sin que quien busca tenga forma de ver el resto.

## Cómo se resuelve

- `desde` es un desplazamiento (offset), no un número de página: encaja
  con cómo ya se pide la página siguiente en la práctica —"lo que
  llevo visto hasta ahora"— y no exige que el cliente sepa el tamaño de
  página de memoria.
- El **tope de 50 por respuesta no cambia**. `desde` solo mueve la
  ventana; `HayMas` sigue diciendo si queda algo después de esta página.
- El orden de la consulta (`FechaDeModificacion` descendente) ya
  existía; `desde` se apoya en que ese orden es estable mientras no se
  edite ninguna receta de por medio. Editar una receta que ya se había
  visto puede reordenarla y producir un duplicado o un salto en la
  página siguiente: aceptado, es el mismo compromiso que cualquier
  paginación por desplazamiento sin cursor, y no vale la pena un cursor
  para un caso tan raro.
- **La web y Android acumulan resultados**, no sustituyen: "Cargar más"
  añade a la lista que ya se veía. Cambiar cualquier criterio y volver a
  buscar sí sustituye y vuelve a `desde=0`.

## Criterios de aceptación

- [x] `GET /recetas/busqueda?desde=N` devuelve la página siguiente a la
      de `desde=0`, con el mismo criterio. Cubierto por
      `Desde_SaltaLosYaVistosEnLaPaginaAnterior`.
- [x] `desde` negativo responde `400`. Cubierto por `DesdeNegativo_Responde400`.
- [x] Sin `desde`, el comportamiento es idéntico al de antes (`desde=0`):
      el resto de `BusquedaTests` no manda `desde` y sigue en verde.
- [x] La web muestra "Cargar más" cuando `HayMas` es cierto, y al pulsarlo
      añade la página siguiente a la lista sin perder la ya mostrada.
      Comprobado con `BuscarTests` (bUnit): renderiza el componente real y
      simula el clic, no un navegador; verificado además saboteando el
      código a sumar-vs-sustituir y viendo caer el test.
- [x] Android hace lo mismo en su pantalla de búsqueda. El mismo patrón
      que ya usa el resto del `AppViewModel` (favoritos, portada…);
      comprobado que compila y que `gradlew test` pasa, **no** probado a
      mano en el dispositivo con más de 50 resultados reales —el coste de
      sembrar esa cantidad de recetas para verlo en pantalla no compensa
      frente a lo que ya prueba el código compartido con la web.
- [x] Cambiar cualquier campo del formulario y volver a buscar sustituye
      los resultados y vuelve a `desde=0`, no los acumula: `BuscarAsync`
      (web) y `buscar(..., cargarMas = false)` (Android) son el único
      camino que el botón "Buscar" usa; "Cargar más" es una función y una
      acción aparte.

## Fuera de alcance

- **Cursor estable frente a ediciones concurrentes.** Anotado arriba: el
  desplazamiento simple puede saltarse o repetir una fila si algo se
  edita entre una página y la siguiente. Para el volumen actual no
  compensa la complejidad de un cursor por fecha+identificador.
- **Paginar el recetario propio ni los favoritos.** Ninguno de los dos
  tiene tope hoy; esta feature es solo para `GET /recetas/busqueda`.
