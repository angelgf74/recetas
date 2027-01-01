# 053 · Android: el botón «atrás» y el teclado — Tareas

- [x] Tests en rojo: regla de «atrás» (`AtrasTests.kt`).
- [x] Tests en rojo: origen de la ficha, volver a la búsqueda, criterios y «Cargar más» (`AppViewModelTests.kt`).
- [x] `Atras.kt`: `pantallaAnterior` y `hayAdondeVolver`.
- [x] `AppViewModel`: `origenDeLaFicha`, `CriteriosDeBusqueda`, `cambiarCriterios`, `buscar(cargarMas)`, `irABuscar` en limpio y `atras()`.
- [x] Un solo `BackHandler` en `MainActivity`; fuera el del visor.
- [x] «‹ Volver» llama a `atras()` en todas las pantallas.
- [x] Teclado en la raíz: `adjustResize` e `imePadding`.
- [x] Búsqueda: campos ligados al estado, tecla de buscar, quitar el foco al buscar, y el banner debajo del teclado, donde estaba (ver el plan: cambió el cómo).
- [x] `gradlew test` y `gradlew assembleDebug`.
- [x] Emulador contra la API local: «atrás» desde cada pantalla, búsqueda, teclado en búsqueda, formulario, sesión y ajustes.
- [x] Documentación: `android/README.md`, skill `android-paridad`.
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
