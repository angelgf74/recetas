# 052 · Android: al día con la 050 — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Todo es cliente, en `android/`: la API no gana ni pierde nada. La única llamada nueva es a `GET …/mediana`, que la 050 ya publicó.

Las reglas que la web tiene probadas se traen como funciones puras de Kotlin con sus tests de JVM —el proyecto no tiene tests de interfaz ni Robolectric, y no se añaden—: cuándo se numeran los pasos, qué tipos hay en el recetario, cuántas columnas caben. Lo que solo se puede comprobar mirando —la rejilla, la tarjeta, la ficha— se comprueba en el emulador contra la API local.

## Implementación

1. **Reglas puras, con sus tests.**
   - `ui/PasosDeElaboracion.kt`: la misma regla y la misma expresión regular que `src/Recetas.Web/PasosDeElaboracion.cs`. Los tests son los de `PasosDeElaboracionTests.cs`, caso por caso.
   - `ui/Listados.kt`: `tiposPresentes`, `filtrarPorTipo`, `columnasDeLaRejilla`, `marcaDe` e `indiceDeLaPortada`.
   - Tests en `app/src/test/java/com/angelgf/recetas/ui/`.

2. **Foto mediana.**
   - `datos/ClienteDeApi.kt`: `mediana(recetaId, fotoId)`, por el mismo `imagen()` que la miniatura.
   - `ui/AppViewModel.kt`: `portada(recetaId, fotoId)`, que pide la mediana y, si no llega, cae en `miniatura()` —red y, si falla, copia guardada—.
   - Tests: la ruta en `ClienteDeApiTests`; el repliegue en un `AppViewModelTests` nuevo.

3. **Filtro.** `EstadoDeLaApp.tipoDelRecetario` y `AppViewModel.filtrarRecetario`. La pantalla calcula los tipos presentes y las recetas visibles a partir de `estado.recetas`.

4. **Imagen que llena su hueco.** `ui/Componentes.kt`: `ImagenDeLaApi` gana `rellenar` —la imagen y el hueco ocupan todo el tamaño que se les da, recortando— y `descripcion`, que puede ser `null` para las tarjetas. El visor sigue como estaba, con la foto entera.

5. **Rejilla y tarjeta.** `ui/Pantallas.kt`: `ListaDeRecetas` pasa a `RejillaDeRecetas`, una `LazyVerticalGrid` con cabecera y pie opcionales a todo el ancho. `TarjetaDeReceta` es una `Card` con la foto 4:3, la marca encima y los datos debajo.

6. **Recetario, favoritas y búsqueda.** El recetario pone el filtro como cabecera de la rejilla. La búsqueda pone el formulario como cabecera y «Cargar más» como pie; el banner queda fuera, al pie de la pantalla.

7. **Ficha.** Portada con `modelo.portada`, bloque de datos, tira solo con dos fotos o más, ingredientes con casilla, pasos numerados.

8. **Vista impresa.** `ui/Impresion.kt`: `<ol>` cuando los pasos se numeran.

9. **Documentación.** `android/README.md`, `CLAUDE.md`, `.claude/skills/android-paridad/SKILL.md` y `roadmap.md` (la entrada del backlog pasa a «Hecho» y la barra inferior se queda allí, sola).

## Decisiones

- **La barra inferior, fuera.** La 047 puso el título en una línea y las cinco acciones debajo porque no cabían; una barra al pie obliga a rehacerla. Y al pie del recetario está el banner: un anuncio pegado a los botones de navegación invita a toques por error, que es lo que AdMob penaliza. No se ha leído la política; hasta que se lea, no se mueve.
- **Dos columnas como mínimo, y no `GridCells.Adaptive`.** `Adaptive(160.dp)` da una sola columna por debajo de unos 364 dp de ancho, y hay teléfonos de 360 y de 320. La regla es «las que quepan con 160 dp de mínimo, y nunca menos de dos», en una función que se puede probar; la `GridCells` propia solo la aplica.
- **El filtro vive en el `AppViewModel`, no en la pantalla.** La navegación es un `when` sobre `estado.pantalla`, sin pila: al abrir una receta la pantalla del recetario sale de la composición y un `rememberSaveable` se pierde. En un teléfono, filtrar por «Postre», abrir uno y volver para abrir otro es el uso normal del filtro. Sigue siendo estado de la interfaz: no se guarda en disco y cerrar sesión lo borra con el resto. En la web se pierde al volver; es una diferencia a favor de Android, no una regla distinta.
- **El filtro y el formulario de búsqueda son la cabecera de la rejilla**, no una franja fija. La cabecera del recetario ya ocupa dos líneas y el banner otra al pie; una fila fija más deja poco más de dos filas de tarjetas en un teléfono de 800 dp. En la búsqueda el formulario fijo dejaba a los resultados unos 110 dp: con tarjetas no cabría ni una.
- **Los ingredientes tachados sí viven en la pantalla** (`rememberSaveable` con el identificador de la receta). Al cambiar de raciones la ficha no sale de la composición, así que sobreviven; al abrir otra receta, desaparecen. Es lo que pide la spec y no hace falta más.
- **La mediana no se guarda en disco.** La 031 decidió «texto y miniaturas, nunca fotos a tamaño completo» para acotar lo que ocupa la copia. Una mediana son 100–200 KB por receta abierta. El repliegue a la miniatura da una portada algo borrosa sin conexión, que es mejor que un hueco y no cambia lo que la 031 prometió.
- **Toda la línea del ingrediente es la casilla** (`toggleable` con `Role.Checkbox`), no solo el cuadro: con las manos ocupadas se acierta mejor a una línea de 48 dp que a un cuadro de 20. Es el equivalente de la etiqueta ampliada de la web.
- **La olla sigue siendo el emoji 🍲** que ya usaba `ImagenDeLaApi`. El proyecto no tiene biblioteca de iconos y no se añade una por un dibujo.
- **La regla de numeración se copia, no se comparte.** Vive en la web porque es presentación; el plan de la 050 ya avisaba de que Android tendría que repetirla. Para que no diverjan, los tests de Kotlin son los mismos casos que los de C#.
- **Una sola regla de marcas para los tres listados**: ajena, «De otra persona»; propia y publicada, «Publicada». En «Mi recetario» todas son propias, así que solo sale la segunda.
- **Sin dependencias nuevas.**

## Riesgos

- **Instalar la compilación de depuración en el teléfono de Angel.** `installDebug` instala en todos los dispositivos conectados, y hay uno real por adb. Mitigación: compilar con `assembleDebug -PapiLocal` e instalar con `adb -s <emulador> install`, nunca con `installDebug`.
- **La portada vuelve a descargarse en cada repintado de la ficha** —marcar un ingrediente la repinta—. En la web pasó. Mitigación: `ImagenDeLaApi` ya guarda los bytes con `remember(clave)` y solo descarga en `LaunchedEffect(clave)`; se comprueba en el emulador mirando el registro de la API al tachar.
- **Campos de texto dentro de una lista perezosa.** Al salir de pantalla, el elemento del formulario se descarta. Mitigación: lo escrito ya está en `rememberSaveable` a nivel de pantalla, fuera de la rejilla.
- **`AppViewModel` en un test de JVM.** Nunca se ha instanciado fuera del dispositivo. Mitigación: `portada` es una función `suspend` que no usa `viewModelScope`, y sin sesión el `init` no lanza nada; si aun así no se puede, el repliegue se saca a una función de `datos`.
- **La vista impresa no tiene test**: `htmlDeLaReceta` usa `TextUtils`, que en JVM no existe. Mitigación: se mira la vista previa de impresión en el emulador.
- **Tarjetas de distinto alto en la misma fila** (nombres de una y de dos líneas). Se mira en el emulador; si queda mal, el nombre reserva siempre dos líneas.

## Lo que cambió al implementarlo

- **El visor de fotos recortaba, y se corrige aquí.** No estaba previsto. Al abrirlo desde la portada, una foto apaisada de 1600×1200 salía como una franja vertical de 767×1200 px: `ImagenDeLaApi` pintaba con `ContentScale.Crop` y solo el ancho fijado, y Compose le da entonces a la imagen el alto en píxeles del archivo. Esa ruta era idéntica en `main`; pasaba desde la 022. Sin rellenar, ahora se pinta con `ContentScale.Fit` y la foto sale entera. La spec decía que el visor seguía como estaba: es lo único que esta feature cambia fuera de lo que pedía.
- **La tarjeta lleva borde y fondo de superficie** (`OutlinedCard`), no el fondo gris de `Card`. Con `Card`, el hueco de una receta sin foto tenía el mismo tono que el resto de la tarjeta y no se distinguía. Es además como es en la web.
- **El nombre reserva siempre dos líneas.** Las celdas de una rejilla perezosa no se estiran al alto de la fila: sin esto, una tarjeta con el nombre en dos líneas quedaba más alta que su vecina.
- **El filtro activo y los números de los pasos usan el terracota** (`primary`), no los contenedores de Material. El tema solo define el acento; `primaryContainer` y `secondaryContainer` son el lila por defecto. Arreglar el tema entero es otra tarea, apuntada en el backlog.
- **El alto de la portada se limita al 45 % de la pantalla**, no a 300 dp fijos. Con el teléfono tumbado, 300 dp era casi toda la pantalla; de pie el tope no llega a actuar.
- **El bloque de datos también lleva borde**, como las tarjetas, en vez de fondo de color.
- **El aviso de error de la búsqueda sube bajo la cabecera**, fuera de la rejilla. Dentro de la cabecera de la rejilla quedaba con doble margen.
- **La vista impresa separa los pasos numerados** (`margin-bottom`), para que no queden más apretados que los párrafos de antes.

## Qué se comprobó y qué no

- **Tests de JVM:** 69 en verde, 31 nuevos. Los nuevos se vieron fallar antes de escribir el código (22 en rojo por aserción, sobre esqueletos vacíos; los otros 9 esperan `null` o vacío y pasaban ya con el esqueleto).
- **Emulador `Pixel_10` contra la API local**, con una cuenta y recetas de prueba: recetario, filtro y su conservación al volver, ficha con una y con tres fotos, visor desde la portada, tachado, cambio de raciones, giro, búsqueda con «Lo que tienes», «Cargar más» con 55 resultados, favoritas, tema oscuro, vista previa de impresión, y anchos de 320, 360 y 411 dp cambiando la densidad.
- **Peticiones, mirando el registro de la API:** abrir la ficha pide una vez `…/mediana`; tachar dos ingredientes no pide nada; cambiar de raciones pide solo la receta.
- **Sin conexión**, con la API parada: el recetario y la ficha salen de la copia guardada y la portada sale de la miniatura.
- **No se vio el banner con un anuncio cargado.** El emulador no tenía salida a internet y el consentimiento no llegó a resolverse. El banner no ocupa nada hasta entonces, así que tampoco se vio el hueco. La estructura que lo coloca (`Box(weight(1f))` y el banner debajo) no cambia en el recetario y es la misma en la búsqueda.
- **No se probó en un teléfono real**, ni con TalkBack, ni con la compilación de publicación (R8).
- **Una foto que falla al descargarse en un listado** no se provocó: sigue el mismo camino que una receta sin foto (la descarga devuelve `null`), que sí se vio.
