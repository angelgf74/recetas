# 028 · Android: al día con la web — Tareas

## Contratos

- [x] `RespuestaDeReceta.esFavorita`, `RespuestaDeReceta.etiquetas`.
- [x] `PeticionDeReceta.etiquetas`.
- [x] `FotoRespuesta.esPortada`.
- [x] `RespuestaDeImportacion.imagen`.
- [x] `PeticionDeCambioDeContrasena`.

## Cliente de API

- [x] `misFavoritas`, `marcarFavorita`, `desmarcarFavorita`.
- [x] `elegirPortada`.
- [x] `cambiarContrasena`.
- [x] `buscar` con `tipoDePlato` y `etiquetas`.

## Estado y acciones (`AppViewModel`)

- [x] Estado del visor (foto abierta) sobre `Pantalla.Ficha`.
- [x] Acciones de favorito, portada, cambiar contraseña, favoritas,
      búsqueda con los filtros nuevos.
- [x] `aBorrador`/`guardarReceta` suben la imagen del borrador tras crear
      la receta.

## Pantallas

- [x] `VisorDeFotos`.
- [x] Ficha: tira de miniaturas en vez de fotos completas, toggle de
      favorito, etiquetas, botón de portada dentro del visor.
- [x] `PantallaDeFavoritas`.
- [x] Cambiar contraseña **inline en `PantallaDeAjustes`**, no una pantalla
      aparte — decisión tomada durante la implementación, igual que en la
      web (`MiCuenta.razor`).
- [x] Formulario: campo de etiquetas.
- [x] Búsqueda: desplegable de tipo de plato y campo de etiquetas.
- [x] `MainActivity`: ruta de favoritas y acceso desde la barra.

## Pruebas

- [x] `ClienteDeApiTests`: favoritos, portada, cambiar contraseña
      (incluido que un 401 por contraseña incorrecta no cierra la sesión),
      búsqueda con los parámetros nuevos.

## Cierre

- [x] `gradlew test` y `gradlew assembleDebug` en verde.
- [x] Probado en el dispositivo real: sesión, recetario, favoritos
      (marcar/desmarcar), visor (abrir/cerrar, iconos legibles), etiquetas
      (añadir/guardar/ver/quitar de verdad), escalado (round-trip al
      servidor), búsqueda con los filtros nuevos, sección de cambiar
      contraseña visible. Sin probar en vivo: visor con dos fotos
      (anterior/siguiente, hacer portada) e importar desde una URL real.
- [x] `android/README.md` actualizado ("paridad" pasa a incluir 021-027).
- [x] `CLAUDE.md` y `roadmap.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
