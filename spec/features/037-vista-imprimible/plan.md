# 037 · Vista imprimible de una receta — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

CSS de impresión sobre el HTML que ya existe, más un botón que llama a
`window.print()`. Nada de plantilla, endpoint ni componente nuevos: el
principio es "la misma página, menos lo que no sirve en papel".

## Implementación

1. **`src/Recetas.Web/Componentes/Icono.razor`** — nuevo caso `"imprimir"`
   (icono de impresora, mismo estilo de trazo que el resto).
2. **`src/Recetas.Web/Pages/FichaDeReceta.razor`** —
   - `@inject IJSRuntime Js`.
   - Botón `.boton-accion.no-imprimir` justo después del `<header>`,
     visible siempre (no solo `EsMia`): imprimir es una forma de consultar
     la receta, no una acción de autoría.
   - `ImprimirAsync()` → `Js.InvokeVoidAsync("print")`. `print` es una
     función global del navegador; no hace falta ningún wrapper en un
     archivo `.js` propio para una sola línea.
3. **`src/Recetas.Web/wwwroot/css/app.css`** — bloque `@media print` al
   final del archivo:
   - Oculta `.cabecera`, `.tira-de-fotos`, `.favorito`, `.acciones`,
     `.moderacion`, `.denuncia`, `.aviso` y cualquier elemento con la clase
     nueva `.no-imprimir` (el propio botón de imprimir).
   - Oculta el botón "Volver a X" dentro de `.comensales` (`.comensales
     button`): sin él, el número de raciones ajustado sigue visible como
     texto e input, pero el enlace para deshacer el ajuste —que no se
     puede pulsar en papel— desaparece.
   - `main.contenido` sin ancho máximo ni relleno de pantalla, para
     aprovechar el ancho del papel.
   - `break-inside: avoid` en cada línea de ingrediente y cada párrafo de
     la elaboración, para no partir uno entre dos páginas.
4. **Test** — `FichaDeRecetaTests.SiempreOfreceImprimir` (`bUnit`), sobre
   receta propia y ajena: comprueba que el botón está, siguiendo la
   convención del archivo (afirmar sobre lo que se ofrece en pantalla, no
   sobre clases CSS). No hay forma razonable de probar el resultado de
   `@media print` con bUnit —no renderiza CSS—, así que esa parte queda
   verificada por lectura del código y, si hace falta, a mano en un
   navegador.

## Decisiones

- **`window.print()`, no un PDF generado en el servidor** — cualquier
  navegador moderno ya ofrece "Guardar como PDF" desde el propio diálogo de
  impresión, en cualquier sistema operativo. Generarlo en el servidor
  duplicaría esa capacidad, con el coste añadido de tener que reproducir el
  diseño de la receta en una plantilla aparte (¿HTML a PDF? ¿una librería de
  maquetación?) que además habría que mantener sincronizada con
  `FichaDeReceta.razor` cada vez que cambiara.
- **Un solo `@media print` en la hoja global, no una `.razor.css` propia
  para la ficha** — `FichaDeReceta.razor` no tiene hoja de estilos propia
  hoy (su estilo vive ya en `app.css`, compartido con el resto de páginas
  de receta); añadir una `.razor.css` solo para las reglas de impresión
  separaría el "cómo se ve" de la ficha en dos sitios sin necesidad.
- **Disponible para cualquiera que vea la receta, no solo el autor** —
  mismo criterio que ya sigue "Guardar en favoritos": es una forma de
  consultar, no de administrar.

## Riesgos

- **`window.print()` no dispara nada en algunos navegadores in-app**
  (algunos navegadores embebidos en otras aplicaciones bloquean el diálogo
  de impresión). Aceptado: es una limitación del propio navegador de quien
  visita, no algo que este producto pueda evitar, y el caso normal —Chrome,
  Firefox, Safari, Edge— funciona.
- **El resultado de `@media print` no tiene test automático.** Mitigado
  parcialmente: el test de bUnit comprueba que el botón existe (la parte
  que sí falló en la 015 para otra feature), y las reglas de CSS en sí son
  legibles y acotadas —ocultar por clase, sin lógica—, con bajo margen de
  error silencioso.
