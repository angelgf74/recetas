# 031 · Android sin conexión — Tareas

## Datos

- [x] `AlmacenLocal` (interfaz), `CacheEnDisco` (real, sobre `File`),
      `CacheEnMemoria` (test/preview).
- [x] `CacheDeRecetario`, `CacheDeReceta` con `guardadoEl`.

## AppViewModel

- [x] `cargarRecetario()` recurre a `cache` en fallo.
- [x] `abrirReceta()` recurre a `cache` en fallo, solo si `raciones == null`.
- [x] `miniatura()` guarda en éxito, recurre a `cache` en fallo.
- [x] `cerrarSesion()` y `borrarMiCuenta()` llaman a `cache.limpiar()`.
- [x] `EstadoDeLaApp.cacheDelRecetario`, `EstadoDeLaApp.cacheDeLaFicha`.

## Pantallas

- [x] Aviso "Sin conexión · visto el DD/MM" en `PantallaDeRecetario` y
      `PantallaDeFicha`.

## MainActivity

- [x] Construye `CacheEnDisco` sobre `filesDir` y la pasa a `AppViewModel`.

## Pruebas

- [x] `CacheEnDiscoTests` (JVM puro, directorio temporal): guardar y leer
      recetario/receta/miniatura; leer sin nada guardado da `null`; un
      archivo corrupto da `null` en vez de reventar; `limpiar()` borra
      todo. Sabotaje comprobado en `limpiar()`: comentada la llamada
      real, el test que lo verifica cae; revertido, vuelve a pasar.

## Cierre

- [x] `gradlew test` y `gradlew assembleDebug` en verde, sin avisos.
- [x] Probado en el dispositivo real: modo avión (wifi **y** datos
      apagados, comprobado con `dumpsys connectivity` que no quedaba
      ninguna red activa) más proceso matado del todo. Recetario y una
      receta ya vistos siguen viéndose con el aviso; una receta nunca
      abierta da el error de siempre. No probado a mano: cerrar sesión y
      entrar con otra cuenta (cubierto solo por lectura del código).
- [x] `CLAUDE.md`, `android/README.md` y `roadmap.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
