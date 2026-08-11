# 040 · Android: imprimir y exportar mis datos — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Implementación

1. **`android/app/src/main/java/com/angelgf/recetas/ui/Impresion.kt`** (nuevo)
   — `imprimirReceta(contexto, receta)`: construye un `WebView` sin adjuntar
   a ninguna pantalla, le carga un HTML propio (`htmlDeLaReceta`, sin fotos
   ni navegación) y en `onPageFinished` pide `createPrintDocumentAdapter` +
   `PrintManager.print`.
2. **`Pantallas.kt`** — botón "Imprimir" junto al de favoritos en
   `PantallaDeFicha`, con `LocalContext.current`.
3. **`ClienteDeApi.kt`** — `descargarMisDatos(): Resultado<ByteArray>`,
   `GET yo/datos` + `readRawBytes()`, propagando el error (a diferencia de
   `imagen()`, que se lo traga).
4. **`AppViewModel.kt`** — `descargarMisDatos()` trae los bytes a
   `EstadoDeLaApp.datosDescargados` (evento de un solo uso);
   `datosDescargadosConsumidos()` lo limpia. Nada de `Context` ni `File` en
   el `ViewModel`: eso es de la pantalla.
5. **`PantallaDeAjustes.kt`** — `LaunchedEffect(estado.datosDescargados)`
   escribe el archivo y llama a `compartirDatosExportados`; sección
   "Descargar mis datos" nueva, justo después de "Cerrar sesión" y antes de
   "Cambiar mi contraseña" (mismo orden que `MiCuenta.razor`).
6. **`AndroidManifest.xml`** — `<provider>` de `FileProvider`,
   `android:authorities="com.angelgf.recetas.fileprovider"`,
   `exported="false"`.
7. **`res/xml/file_paths.xml`** (nuevo) — un único `<cache-path>` acotado al
   subdirectorio `datos-exportados/`, no el caché entero.

## Decisiones

- **`WebView` sin mostrar, solo para el adaptador de impresión** — es el
  camino documentado de Android para imprimir HTML sin escribir un
  `PrintDocumentAdapter` a mano; no hace falta que el `WebView` esté en
  ninguna jerarquía de vistas para que funcione.
- **Compartir (`ACTION_SEND`), no `ACTION_CREATE_DOCUMENT`** — menos
  código, ningún permiso de almacenamiento que pedir, y cubre el mismo
  caso de uso ("aquí tienes tu archivo") con una interacción que cualquier
  usuario de Android ya conoce.
- **El `Context`/`File`/`Intent` viven en la pantalla, no en el
  `ViewModel`** — mismo criterio que ya sigue el resto de la aplicación
  (la política de privacidad se abre con un `Intent` directo en
  `PantallaDeAjustes.kt`, no desde `AppViewModel`); el `ViewModel` solo
  conoce datos, no la plataforma.
- **`FileProvider` acotado a un subdirectorio, no a todo el caché** — el
  caché también guarda la copia sin conexión (031) y las miniaturas; una
  regla de `file_paths.xml` que cubriera todo el directorio expondría eso
  también por `content://` si algún día se compartiera por error otra ruta.

## Riesgos

- **El `.zip` exportado se queda en el caché tras compartirlo.** Aceptado:
  es caché de la propia aplicación, Android puede reclamarlo bajo presión
  de espacio como con cualquier otro archivo de `cacheDir`, y no es un dato
  sensible nuevo —es el mismo contenido que la cuenta ya expone por la web—.
  Si molestara, limpiarlo en `onStop`/al cerrar sesión sería una mejora
  aparte, no algo que esta feature necesite para ser correcta.
