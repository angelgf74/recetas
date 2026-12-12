# 047 · Android: el título del recetario se ve entero — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

`Barra` (`ui/Pantallas.kt`) es una `Row` con el título (`weight(1f)`) y, si no hay «‹ Volver», cinco `TextButton`. En una `Row` los hijos sin peso se miden antes: los botones se llevan el ancho y el título recibe el resto. La cabecera del recetario pasa a dos líneas: el título arriba, a todo el ancho, y las acciones debajo, repartidas en una fila que se puede desplazar en horizontal si no caben. Las cabeceras con «‹ Volver» no se tocan.

## Implementación

1. `android/app/src/main/java/com/angelgf/recetas/ui/Pantallas.kt`: en `Barra`, cuando `atras == null`, una `Column` con el título y, debajo, la `Row` de acciones con `horizontalScroll` y `Arrangement.SpaceBetween`. La rama con `atras` queda como está.
2. Probar en un emulador o teléfono con sesión iniciada: recetario y una pantalla con «‹ Volver».

## Decisiones

- **Dos líneas y no un menú de desbordamiento** — un menú «⋮» con Ajustes y Ayuda deja el título y tres acciones en unos 400 dp, que sigue sin caber en un teléfono de 360 dp, y además esconde Ajustes, por donde se llega a las opciones de privacidad de los anuncios. Dos líneas cuestan unos 30 dp de alto y arreglan cualquier ancho.
- **Solo en el recetario** — es la única cabecera sin «‹ Volver» y la única con cinco acciones; partir las demás les quitaría alto sin arreglar nada.
- **Se mantiene el relleno reducido de los botones** (6 dp) — con el relleno por defecto las cinco acciones miden unos 386 dp y no caben en la línea ni en un teléfono de 390 dp.
- **Desplazamiento horizontal como red** — en un ancho de 320 dp las acciones (unos 326 dp) no caben; sin desplazamiento la última quedaría cortada. Con sitio de sobra no se nota: la fila ocupa el ancho y reparte los botones.
- **Sin tests nuevos** — el proyecto Android no tiene tests de interfaz (solo de `datos/`) y montarlos para una fila es desproporcionado; la comprobación es visual y queda apuntada en las tareas.

## Riesgos

- **Que el desplazamiento horizontal no se descubra** — solo afecta a pantallas de menos de unos 350 dp, minoritarias; las acciones más usadas (Nueva, Buscar) quedan a la vista por ir primero.
- **Alto de la cabecera** — unos 30 dp menos de lista en el recetario; el banner ya ocupa el pie. Se acepta: es la pantalla con más recorrido vertical.
