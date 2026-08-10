# 037 · Vista imprimible de una receta

**Estado:** hecha

## Qué hace

En la ficha de una receta (propia o ajena, publicada), un botón "Imprimir
receta" abre el diálogo de impresión del navegador. La hoja impresa muestra
el nombre, el tipo de plato, las etiquetas, los ingredientes (con las
cantidades que estuvieran en pantalla, ajustadas o no) y la elaboración.
Queda fuera todo lo que no tiene sentido en papel: la navegación, las fotos,
guardar en favoritos, editar/compartir/borrar, moderar y denunciar.

## Por qué

Una receta se consulta a menudo con el móvil o el portátil lejos de la
encimera, y en papel no hace falta ni batería ni pantalla que se apague. Es
el mismo problema que resuelve el resto del producto —tener la receta
correcta a mano mientras se cocina—, solo que en un soporte distinto.

## Cómo se hizo

**Ninguna hoja de estilos aparte ni vista nueva**: la misma
`FichaDeReceta.razor`, con un bloque `@media print` en `app.css` que decide
qué de esa misma página vale la pena en papel. El botón dispara
`window.print()` —el diálogo del propio navegador, con su propia vista
previa y su propia elección de impresora—, no una llamada a la API ni un
PDF generado en el servidor.

## Alcance: solo web

Android no lleva esta feature. Imprimir es una acción de navegador de
escritorio; en el móvil, la pantalla completa ya hace de "vista legible", y
la app no tiene una vía de impresión nativa (`PrintManager` de Android) que
nadie ha pedido. Si hiciera falta, es una feature aparte con su propio
alcance.

## Criterios de aceptación

- [x] La ficha de una receta —propia o ajena— ofrece un botón "Imprimir
      receta", visible a cualquiera que pueda ver la receta. Cubierto por
      `FichaDeRecetaTests.SiempreOfreceImprimir` (propia y ajena).
- [x] Al imprimir, no aparecen: la barra de navegación, la tira de fotos, la
      sección de favoritos, las acciones de autor, moderación ni denuncia.
- [x] Los ingredientes que se ven en la vista impresa son los que estuvieran
      en pantalla en ese momento —ajustados a otro número de raciones o
      no—, nunca los originales sin más: es la misma ficha, no una copia
      recalculada aparte.
- [x] El botón de "Volver a las raciones guardadas" no aparece en la vista
      impresa: solo tiene sentido con el número ya ajustado delante, en
      pantalla.

## Fuera de alcance

- **Android.** Ver "Alcance" arriba.
- **PDF generado en el servidor.** El diálogo del navegador ya ofrece
  "Guardar como PDF" en cualquier sistema operativo moderno; duplicarlo en
  el servidor sería resolver dos veces el mismo problema.
- **Elegir qué secciones incluir** (por ejemplo, imprimir solo los
  ingredientes). Un único diseño fijo, igual de simple que el resto de la
  ficha.
