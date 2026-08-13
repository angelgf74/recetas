# 044 · Android: importar desde foto y ayuda — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Mismo enfoque que la 014/028: la API no gana nada, todo es cliente. Se
reutilizan patrones ya existentes en el proyecto Android en vez de crear
otros nuevos:

- El selector de imágenes (`ActivityResultContracts.GetContent`) es el mismo
  que ya usa `MainActivity.kt` para subir una foto a una receta existente.
- El diálogo de ayuda usa `AlertDialog` de Material3, igual que el de
  confirmar borrado de foto — no un `Dialog` a medida.
- El estado sigue el mismo patrón que `borrador`/`origenDelBorrador` para la
  importación por URL (011/033 en Android).

## Implementación

1. `datos/Contratos.kt` — `RespuestaDeImportacion.origen` de `String` a
   `String?`. Sin este cambio, `kotlinx.serialization` revienta al
   deserializar la respuesta de `POST /recetas/importaciones/foto`: el
   servidor no manda ese campo cuando no hay foto de la que salga URL de
   origen, y el campo no tenía valor por defecto.
2. `datos/ClienteDeApi.kt` — `importarDesdeFoto(contenido: ByteArray)`:
   mismo patrón que `subirFoto`, `POST recetas/importaciones/foto` con el
   cuerpo en bruto, sin `multipart` ni cabecera de tipo — igual que la web
   y la API esperan (cuerpo binario puro).
3. `ui/AppViewModel.kt`:
   - `EstadoDeLaApp.importadoDeFoto: Boolean = false` — distingue el aviso
     de "reconocido en la foto" del de "importado de [origen]"; se resetea
     en `irACrearReceta`/`irAEditarReceta` igual que `borrador`.
   - `importarDesdeFoto(contenido: ByteArray)`: mismo cuerpo que `importar`,
     llamando a `api.importarDesdeFoto` y marcando `importadoDeFoto = true`,
     `origenDelBorrador = null` (la respuesta ya lo trae nulo, pero se deja
     explícito por legibilidad).
   - `importar(direccion)` pone `importadoDeFoto = false` al tener éxito,
     para no arrastrar el aviso de una foto importada antes en la misma
     sesión del formulario.
4. `ui/PantallasDeEscritura.kt` — `ImportarDesdeFoto(estado, modelo)`,
   composable nuevo junto a `ImportarDesdeUrl`, llamado justo después en el
   mismo bloque `if (recetaId == null)` de `PantallaDeFormulario`:
   - `rememberLauncherForActivityResult(ActivityResultContracts.GetContent())`
     local al composable — no necesita sobrevivir a un cambio de pantalla
     como el `elegirFoto` global de `MainActivity.kt`, así que no hace falta
     subirlo de nivel.
   - Botón "Elegir o hacer una foto" (mismo texto que la web, aunque aquí no
     abra cámara — ver "Fuera de alcance").
   - Aviso de éxito bajo `estado.importadoDeFoto`, con el mismo texto que
     `Ayuda.razor`/`NuevaReceta.razor` en la web.
5. `ui/Pantallas.kt` — `Barra`: botón "Ayuda" en el bloque `atras == null`
   (las cuatro pantallas principales), junto a "Nueva"/"Buscar"/"Favoritas"/
   "Ajustes". Abre el diálogo de `AyudaDialog`.
6. `ui/Ayuda.kt` (nuevo fichero) — `AyudaDialog(alCerrar: () -> Unit)`:
   `AlertDialog` con el título "Ayuda", cuerpo en una `Column` con
   `verticalScroll` y las mismas secciones que `Ayuda.razor` de la web,
   texto idéntico traducido a `Text`/`Column` de Compose en vez de HTML.
   Sin estado propio de apertura: quien lo usa (`Barra`) decide cuándo se
   muestra, con un `rememberSaveable` local — mismo patrón que
   `confirmandoBorrado` en `PantallaDeFicha`.

## Decisiones

- **`AlertDialog`, no un `Dialog` a medida** — ya es el patrón del proyecto
  para modales, maneja back/tocar fuera/foco sin código adicional, y el
  contenido cabe en su slot `text` con scroll. Construir uno a medida solo
  para imitar el estilo de tarjeta clara de la web sería una pieza nueva sin
  necesidad real: en Android ya se ve como un diálogo nativo, no como una
  superposición de página completa.
- **Sin cámara en vivo** — ver "Fuera de alcance" en `spec.md`. Añadirla es
  una pieza propia (`ACTION_IMAGE_CAPTURE` + `FileProvider`) que ninguna
  otra pantalla de la aplicación pide todavía; introducirla de rondón en
  esta feature mezclaría dos cambios.
- **`importadoDeFoto` como campo aparte, no derivado de `origenDelBorrador == null`**
  — derivarlo confundiría "sin origen porque es una foto" con "sin origen
  porque ha fallado algo antes de rellenarlo"; un campo explícito es más
  barato de leer que esa inferencia.

## Riesgos

- **`origen` nulable es un cambio de contrato compartido** — cualquier otro
  sitio que asuma `origen` no nulo revienta. Se ha comprobado que solo
  `origenDelBorrador` (ya nulable) y el `Text` bajo `ImportarDesdeUrl` (ya
  usa `?.let`) lo consumen; ningún otro punto del código Android lo toca.
