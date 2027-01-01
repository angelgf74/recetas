# 053 · Android: el botón «atrás» y el teclado — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

La navegación sigue siendo un `when` sobre `estado.pantalla`, sin pila. Lo que falta es una sola regla que diga **adónde se vuelve desde cada estado**, y que la usen tanto el botón del sistema como «‹ Volver». Esa regla es una función pura sobre `EstadoDeLaApp`, así que se prueba en la JVM sin Android.

Para que la ficha sepa adónde volver, el estado guarda desde qué listado se abrió. Para que volver a la búsqueda tenga sentido, lo escrito en el formulario pasa de la pantalla al estado, como pasó el filtro del recetario en la 052.

El teclado se arregla en la raíz y no pantalla a pantalla: `adjustResize` en el manifiesto y `imePadding` en el contenedor de `MainActivity`. La búsqueda añade lo suyo: acción de buscar y el banner fuera de la vista mientras se escribe.

## Implementación

1. **Tests en rojo** — `android/app/src/test/.../ui/AtrasTests.kt` (regla pura) y `AppViewModelTests.kt` (origen de la ficha, volver a la búsqueda, criterios, «Cargar más»). Estos últimos necesitan `Dispatchers.setMain`, porque `abrirReceta` lanza en `viewModelScope`.
2. **Regla de «atrás»** — `ui/Atras.kt`: `EstadoDeLaApp.pantallaAnterior(haySesion)` y `EstadoDeLaApp.hayAdondeVolver`.
3. **Estado y modelo** — `ui/AppViewModel.kt`:
   - `origenDeLaFicha`, que `abrirReceta` fija cuando se llama desde un listado y conserva en otro caso; `irAlRecetario` lo devuelve al recetario.
   - `CriteriosDeBusqueda` y `criterios` en el estado, `cambiarCriterios`, y `criteriosBuscados` para «Cargar más». `buscar(cargarMas)` deja de recibir los campos.
   - `irABuscar` vacía criterios y resultados; `volverALaBusqueda` (privada) no.
   - `atras()`: cierra el visor si está abierto; si no, va a `pantallaAnterior`.
4. **Un solo `BackHandler`** — `MainActivity.kt`, activo cuando `hayAdondeVolver`. Se quita el del visor (`Pantallas.kt`).
5. **«‹ Volver» llama a `atras()`** — `Pantallas.kt`, `PantallaDeAjustes.kt`, `PantallasDeEscritura.kt`.
6. **Teclado, en la raíz** — `AndroidManifest.xml` (`windowSoftInputMode="adjustResize"`) y `MainActivity.kt` (`consumeWindowInsets` + `imePadding`).
7. **Búsqueda** — `Pantallas.kt`: campos ligados a `estado.criterios`; `ImeAction.Search` con `keyboardActions` en los cinco campos de texto; buscar quita el foco; el banner no se coloca mientras el teclado está abierto.
8. **Comprobar** — `gradlew test`, `assembleDebug`, emulador contra la API local.
9. **Documentación** — `android/README.md`, skill `android-paridad`, `roadmap.md`.

## Decisiones

- **Una regla pura, no una pila.** Con diez pantallas y un solo nivel bajo el recetario, una pila es más estado que mantener —y que restaurar tras un giro— para llegar al mismo sitio. La excepción es la ficha, que se abre desde tres listados: para ella basta recordar cuál. Se descartó `navigation-compose` por lo mismo que en la 012.
- **«‹ Volver» y «atrás» comparten la regla.** Dos reglas son dos sitios donde equivocarse, y que el botón de la pantalla lleve a un sitio y el del teléfono a otro no se puede explicar. Cambia lo que hacía «‹ Volver» en la ficha y en el formulario de edición; es el cambio que se busca.
- **El origen se fija al abrir desde un listado, y solo entonces.** Cambiar raciones y guardar una edición vuelven a llamar a `abrirReceta` desde la ficha o el formulario: ahí se conserva. `irAlRecetario` lo reinicia, para que una receta nueva creada más tarde no herede el origen de otra.
- **Los criterios viven en el estado.** La pantalla de búsqueda sale de la composición al abrir una receta y pierde su `rememberSaveable`. Es lo mismo que la 052 hizo con el filtro.
- **Entrar en «Buscar» desde la cabecera empieza en limpio.** Hoy el formulario sale vacío y los resultados no: se elige el lado del formulario. Conservar la última búsqueda es la idea del backlog «recordar el último filtro», que no tiene decisión tomada; no se adelanta aquí.
- **«Cargar más» usa los criterios con los que se buscó**, no los del formulario. Si no, cambiar un campo sin buscar y pedir más mezcla dos búsquedas en una lista.
- **El teclado, en la raíz.** El fallo es de toda la aplicación —va de borde a borde sin atender el teclado—, no de la búsqueda. Arreglarlo en una pantalla dejaría el formulario de receta, que es donde más se escribe, como está.
- **El banner no sube encima del teclado.** Con la pantalla encogida, el banner quedaría pegado a la fila de sugerencias del teclado: sitio de toques por error. Hoy el teclado lo tapa; se mantiene eso. No se saca de la composición —eso lo destruiría y pediría un anuncio nuevo cada vez que se abre el teclado—: se mide y no se coloca. **No se ha leído la política de AdMob para esto**; se elige lo conservador, que es dejarlo como estaba.
- **Desde «Elige tu contraseña» se vuelve al recetario si hay sesión y al inicio de sesión si no.** A esa pantalla se llega por un enlace de correo, con o sin sesión abierta.

## Riesgos

- **El giro de pantalla recrea la actividad, no el modelo.** El origen y los criterios están en el `ViewModel` y sobreviven. Se comprueba en el emulador.
- **`imePadding` en la raíz cambia todas las pantallas con teclado.** Las de sesión centran su contenido sin desplazamiento: en un teléfono bajo podría no caber. Se mira cada una en el emulador, también a 320 dp.
- **Un `BackHandler` siempre activo se comería el «atrás» que cierra la aplicación.** Por eso se activa solo con `hayAdondeVolver`, y hay test de que en el recetario y en el inicio de sesión no lo hay.
- **Los diálogos** (ayuda, denuncia, confirmaciones) son ventanas aparte y atienden «atrás» por su cuenta, antes que la actividad. No se tocan; se comprueba uno.
- **El teclado atiende «atrás» antes que la aplicación**: con el teclado abierto, el primer «atrás» lo cierra. Es del sistema y es lo esperado.

## Lo que cambió al implementarlo

- **Los campos de la búsqueda leen una copia local de los criterios**, no el estado del modelo directamente. Un campo de texto necesita que su valor cambie en el mismo instante en que se teclea; lo que pasa por el `StateFlow` y vuelve por `collectAsState` llega un fotograma después, y eso es lo que hace saltar el cursor o perder letras. La copia se inicia con lo que hay en el modelo y cada cambio va a los dos sitios. No hace falta `rememberSaveable`: tras un giro se vuelve a iniciar desde el modelo, que sobrevive.
- **El banner no se oculta: se queda donde estaba.** El plan decía medirlo y no colocarlo mientras el teclado estuviera abierto. Es más simple no tocarlo: la raíz deja de aplicar `imePadding` en la búsqueda, y es la rejilla la que se encoge, con `consumeWindowInsets` por el alto del banner. El `AdView` ni se destruye ni cambia de tamaño, y queda tapado por el teclado exactamente como antes de esta feature.
- **Un solo `BackHandler` de verdad**: el del visor se quitó y `atras()` cierra el visor si está abierto. Con dos, cuál atiende depende del orden en que se compusieron.
- **Los tests del modelo ponen un hilo principal de pruebas** (`Dispatchers.setMain`). Los de la 052 lo esquivaban yendo sin sesión; navegar lanza en `viewModelScope` y no se puede esquivar.

## Qué se comprobó y qué no

- **Tests de JVM:** 88 en verde, 19 nuevos. 16 se vieron fallar antes de escribir el código; los otros 3 dicen lo que no debe cambiar (sin adónde volver en el recetario ni en el inicio de sesión) y pasaban ya con el esqueleto.
- **Emulador `Pixel_10` contra la API local:**
  - «Atrás» desde la ficha, la búsqueda, favoritas, ajustes, el formulario de edición y el de receta nueva; con el visor abierto; con el diálogo de ayuda abierto; desde «Crear cuenta». Desde el recetario y desde el inicio de sesión sale al escritorio.
  - Receta abierta desde la búsqueda: vuelve con lo escrito y los resultados, y el registro de la API enseña una sola petición de búsqueda. Entrar otra vez desde la cabecera: formulario vacío, sin resultados.
  - Editar desde la ficha y «atrás»: ficha, y otro «atrás», recetario.
  - Tecla de buscar en el teclado: busca y lo cierra. Con el teclado abierto se llega a «Buscar» desplazando.
  - Formulario de receta con el teclado abierto: el campo con el foco queda a la vista y se llega a «Crear receta» desplazando. Ajustes: el campo de contraseña sube sobre el teclado.
  - Girar la pantalla en la búsqueda conserva lo escrito y los resultados.
  - Inicio de sesión y alta a 320 dp con el teclado abierto: se ven los campos y el botón. En el inicio de sesión el último enlace, «Crear una cuenta», queda bajo el teclado hasta cerrarlo: la pantalla centra su contenido y no se desplaza. Antes también quedaba tapado.
- **El banner con el teclado abierto no se vio en el emulador**, que no tiene salida a internet y no carga anuncios. Lo comprobó Angel el 1 de enero de 2027 en su teléfono, con la 1.3.1 instalada desde el canal de prueba interna de Play (anuncios reales, compilación de publicación): el banner queda oculto bajo el teclado. Que entre la rejilla y el teclado no quede una franja vacía no se ha confirmado aparte.
- **Por test y no en el emulador:** «Cargar más» tras cambiar un campo (hacen falta más de cincuenta resultados), «Recuperar contraseña» y «Elige tu contraseña» (a esta se llega por un enlace de correo).
- **En un teléfono real** solo consta esa comprobación del banner, con la compilación de publicación (R8) instalada desde Play y sin cierres en su registro. No se probó con la navegación por tres botones ni con TalkBack.
