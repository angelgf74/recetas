# 047 · Android: el título del recetario se ve entero — Tareas

- [x] `Barra` en dos líneas cuando no hay «‹ Volver» (`ui/Pantallas.kt`).
- [x] `gradlew test` en verde y `compileReleaseKotlin` sin errores.
- [x] Comprobación visual con sesión iniciada: recetario (título entero, cinco acciones) y una pantalla con «‹ Volver». Hecha el 2026-12-13 en un teléfono de 372 dp de ancho, con una copia de publicación de paquete `.dev` instalada por `adb`: «Mi recetario» entero, las cinco acciones repartidas en la segunda línea, y «Buscar» con su cabecera de una fila.
- [x] Comprobar el desplazamiento de las acciones en una pantalla de menos de 350 dp. Hecha el 2026-12-13 en el mismo teléfono, subiendo la densidad por `adb` (`wm density 640`, 317 dp de ancho) y devolviéndola después: «Ayuda» salía cortada y al deslizar la fila queda entera.
- [x] Validar contra los criterios de aceptación de `spec.md`. De las pantallas con «‹ Volver» se abrió «Buscar»; las demás usan la misma rama de `Barra`, que no cambió.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
