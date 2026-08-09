# 031 · Android sin conexión — Plan

## Enfoque

Todo el trabajo es de cliente Android; la API no cambia. Una pieza nueva,
`AlmacenLocal`, guarda en disco lo mínimo que pide el alcance —recetario,
recetas abiertas, sus miniaturas— y `AppViewModel` recurre a ella **solo
cuando la llamada a la API falla**, nunca antes.

## Implementación

1. **`datos/AlmacenLocal.kt`** — interfaz `AlmacenLocal` con
   `guardarRecetario`/`leerRecetario`, `guardarReceta`/`leerReceta`,
   `guardarMiniatura`/`leerMiniatura` y `limpiar`. Dos implementaciones:
   - `CacheEnDisco(directorio: File)` — la real. Recibe un `File`, no un
     `Context`: así se puede probar con un directorio temporal normal de
     JVM, sin Robolectric, que este proyecto no tiene instalado.
   - `CacheEnMemoria` — para tests y previews, mismo patrón que
     `SesionEnMemoria`.

   `CacheDeRecetario` y `CacheDeReceta` envuelven los datos con
   `guardadoEl: Long` (milisegundos desde época), que es lo que pinta el
   aviso.
2. **`MainActivity`** — construye `CacheEnDisco(File(applicationContext.filesDir, "cache_sin_conexion"))`
   y se la pasa a `FabricaDeAppViewModel` junto al `ClienteDeApi`.
3. **`AppViewModel`**:
   - `cargarRecetario()` — en fallo, `cache.leerRecetario()`; si hay
     algo, lo pinta con `cacheDelRecetario = guardadoEl`; si no, el error
     de siempre. En éxito, guarda y pone `cacheDelRecetario = null`.
   - `abrirReceta(id, raciones)` — mismo patrón, pero **solo cuando
     `raciones == null`**: pedir un escalado sin red no cae en caché, cae
     en el error de siempre (ver spec, "un cuidado que no estaba…" no,
     ver "qué NO se puede hacer").
   - `miniatura(recetaId, fotoId)` — pide a la API; si trae bytes, los
     guarda en caché y los devuelve; si no, intenta la caché antes de
     devolver `null`. Sin aviso propio: el de la pantalla ya lo cubre.
   - `cerrarSesion()` y `borrarMiCuenta()` (rama de éxito) — `cache.limpiar()`.
4. **`EstadoDeLaApp`** — `cacheDelRecetario: Long? = null`,
   `cacheDeLaFicha: Long? = null`.
5. **Pantallas** — `PantallaDeRecetario` y `PantallaDeFicha` pintan un
   aviso ("Sin conexión · visto el DD/MM") cuando el campo
   correspondiente no es `null`, con `SimpleDateFormat("dd/MM")`.

## Decisiones

- **`File`, no `Context`, en el constructor de `CacheEnDisco`.** Es lo
  que hace la clase probable con JUnit normal: un directorio temporal es
  un `File` como cualquier otro. Meter `Context` habría exigido
  Robolectric o dejar esta pieza sin tests unitarios, que es justo lo que
  ya le pasa a `AppViewModel` por depender de él indirectamente — no hace
  falta que `AlmacenLocal` herede el mismo problema.
- **Repliegue, no modo aparte.** No hay ninguna bandera "trabajar sin
  conexión": siempre se intenta la red, y la caché solo entra si esa
  petición ya ha fallado. Es la lectura más simple de "cubre el caso real
  sin sincronización completa" del backlog.
- **Sin distinguir el motivo del fallo.** No se usa
  `ConnectivityManager` para saber si de verdad no hay red antes de
  intentarlo: cualquier fallo de la llamada activa el repliegue a caché
  si hay algo guardado. Un error de servidor de cinco segundos también
  enseñaría la copia vieja con su aviso, que es una lectura razonable del
  mismo mensaje ("esto no es lo último") y ahorra una pieza entera de
  infraestructura para un caso que ya se cubre igual de bien así.
- **Limpiar la caché al cerrar sesión y al borrar la cuenta.** No estaba
  en el backlog, pero omitirlo sería un usuario viendo sin red el
  recetario de otra cuenta en el mismo teléfono. Mismo tratamiento que ya
  recibe el testigo de sesión.

## Riesgos

- **Fuga entre cuentas si se olvida limpiar en algún camino de salida de
  sesión.** Mitigado poniendo `cache.limpiar()` junto a
  `sesion.borrar()`/`api.cerrarSesion()` en los dos sitios donde eso
  ocurre hoy, no en uno nuevo.
- **Archivo de caché corrupto** (aplicación matada a mitad de escritura,
  etc.). Se lee con `runCatching`; si no se puede interpretar, se trata
  como si no hubiera nada guardado, nunca como un fallo que tumbe la
  pantalla.
