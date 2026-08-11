# 040 · Android: imprimir y exportar mis datos — Tareas

## Imprimir

- [x] `Impresion.kt` — `imprimirReceta` + `htmlDeLaReceta`.
- [x] Botón "Imprimir" en `PantallaDeFicha` (`Pantallas.kt`).

## Exportar mis datos

- [x] `ClienteDeApi.kt` — `descargarMisDatos()`.
- [x] `AppViewModel.kt` — estado `datosDescargados`/`descargandoDatos` +
      `descargarMisDatos()`/`datosDescargadosConsumidos()`.
- [x] `PantallaDeAjustes.kt` — sección nueva, `LaunchedEffect`,
      `compartirDatosExportados`.
- [x] `AndroidManifest.xml` — `<provider>` de `FileProvider`.
- [x] `res/xml/file_paths.xml`.

## Cierre

- [x] `gradlew test`/`assembleDebug` en verde.
- [x] Probado en dispositivo real: `installDebug` sobre el dispositivo
      conectado, confirmado por el usuario ("probado").
- [x] Mover a "Hecho" en `../../constitution/roadmap.md`.
- [x] Marcar resueltos los "Fuera de alcance: Android" de la 019 y la 037.
