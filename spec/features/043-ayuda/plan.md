# 043 · Página de ayuda en un modal — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Componente de presentación puro en Blazor, sin llamada a la API ni estado que
persista: el texto de ayuda es estático y vive en el propio componente. Mismo
patrón de modal que `VisorDeFotos` (022) — `<div role="dialog" aria-modal>`
con foco al abrir y Escape para cerrar, sin JavaScript propio, porque la
política de seguridad de contenido en producción no admite `unsafe-inline`.
A diferencia del visor, este modal gestiona su propio estado abierto/cerrado
(como `Confirmacion`): quien lo usa no tiene nada que orquestar, solo lo
coloca en la cabecera.

## Implementación

1. `src/Recetas.Web/Componentes/Ayuda.razor` — botón "Ayuda" + modal con el
   contenido, estado `_abierta` interno. Estructura por secciones (`<h2>`)
   dentro de un `<div class="ayuda-contenido">` con scroll propio.
2. `src/Recetas.Web/Componentes/Icono.razor` — nuevo `case "ayuda"` (signo de
   interrogación en círculo), para el botón de la cabecera y el de cerrar del
   modal (reutiliza `"cerrar"`, ya existe).
3. `src/Recetas.Web/Layout/MainLayout.razor` — envuelve el botón de menú/nav
   existente y `<Ayuda />` en un contenedor `.cabecera-acciones` que se
   renderiza siempre (con sesión o sin ella), a la derecha de la marca.
4. `src/Recetas.Web/Layout/MainLayout.razor.css` — añade `.cabecera-acciones`
   con `margin-left: auto` y quita el `margin-left: auto` que hoy llevan
   `.boton-menu` y `.navegacion` en escritorio, porque ese margen pasa al
   contenedor nuevo (dos elementos con `margin-left: auto` a la vez repartirían
   el hueco entre ambos en lugar de agruparlos a la derecha).
5. `src/Recetas.Web/wwwroot/css/app.css` — modal `.ayuda`/`.ayuda-contenido`
   sobre fondo claro (a diferencia de `.visor`, que es oscuro para fotos):
   tarjeta centrada, alto máximo con scroll interno, cabecera con el título y
   el botón de cerrar fijos mientras el cuerpo hace scroll.

## Decisiones

- **Contenido estático en el propio `.razor`, no en un `.md` ni traído de la
  API** — es texto de la aplicación, no un dato de usuario ni algo que deba
  administrarse sin desplegar; un fichero de contenido aparte para un texto
  que solo cambia con el código sería una capa sin ningún beneficio.
- **Estado interno al componente, no controlado desde `MainLayout`** — igual
  que `Confirmacion`: quien coloca el botón no necesita una variable `bool`
  ni un método para abrirlo. Si en el futuro hiciera falta abrirlo desde
  otro sitio (por ejemplo, un enlace "¿Cómo funciona esto?" en una página
  concreta), se añadiría un parámetro para abrirlo ya abierto, no se movería
  el estado fuera.
- **Un único modal con todas las secciones, no una página de ayuda aparte
  con ruta propia** — no hace falta indexarla, compartirla por URL ni que
  sobreviva a una recarga en un estado concreto; y así funciona igual con
  sesión que sin ella, sin que `RutaProtegida` decida nada.

## Riesgos

- **Contenido que se desactualiza según se añadan features** — no hay forma
  automática de detectarlo. Mitigación: al cerrar cada feature nueva que
  cambie algo visible para el usuario, revisar si `Ayuda.razor` necesita una
  frase. No se añade ningún test que lo fuerce porque no hay nada que
  comprobar mecánicamente sobre si un texto sigue siendo cierto.
- **Modal largo en pantallas pequeñas** — se mitiga con scroll interno del
  cuerpo y cabecera fija, mismo patrón ya usado por el desplegable móvil de
  navegación (que sí se prueba visualmente, no con bUnit).
