# 044 · Android: importar desde foto y ayuda — Tareas

## Contrato

- [x] `Contratos.kt`: `RespuestaDeImportacion.origen` a `String?`.

## Datos

- [x] `ClienteDeApi.kt`: `importarDesdeFoto(contenido: ByteArray)`.

## Estado

- [x] `AppViewModel.kt`: `EstadoDeLaApp.importadoDeFoto`, reseteado en
      `irACrearReceta`/`irAEditarReceta`.
- [x] `AppViewModel.kt`: `importarDesdeFoto(contenido)`; `importar(direccion)`
      resetea `importadoDeFoto` a `false`.

## UI

- [x] `PantallasDeEscritura.kt`: `ImportarDesdeFoto`, llamado tras
      `ImportarDesdeUrl` en `PantallaDeFormulario` (solo al crear).
- [x] `Ayuda.kt` (nuevo): `AyudaDialog`, mismo contenido que `Ayuda.razor`
      (dos importaciones, no tres).
- [x] `Pantallas.kt`: botón "Ayuda" en `Barra`, junto a Nueva/Buscar/
      Favoritas/Ajustes.

## Cierre

- [x] `./gradlew assembleDebug` en verde.
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
