# Aplicación Android

Cliente nativo (Kotlin + Compose) de la misma API que la web. Ver
`spec/features/012-android-esqueleto/`.

Proyecto Gradle **aparte de la solución .NET**: son dos cadenas de construcción
que no se hablan. `dotnet build` no compila esto, y `gradlew` no compila aquello.

## Qué hace falta

- **Android Studio**, por su SDK y por su JDK.
- **JDK 21, el que trae Android Studio.** No vale el JDK del sistema si es más
  nuevo: el complemento de Gradle para Android no sigue el ritmo de Java.

  ```powershell
  $env:JAVA_HOME = "$env:ProgramFiles\Android\Android Studio\jbr"
  ```

- **`local.properties` con la ruta del SDK.** No está en el repositorio porque es
  de cada máquina. Android Studio lo crea al abrir el proyecto; a mano:

  ```
  sdk.dir=C:\\Users\\TUUSUARIO\\AppData\\Local\\Android\\Sdk
  ```

## Comandos

```powershell
.\gradlew.bat test            # tests de las piezas con lógica
.\gradlew.bat assembleDebug   # APK en app/build/outputs/apk/debug/
.\gradlew.bat installDebug    # compila e instala en el dispositivo conectado
```

La compilación de publicación (AAB o APK firmados) la hace `gplay compilar`: ver
«Publicar en Google Play» en el CLAUDE.md de la raíz y `playstore/fuentes/publicar.md`.

## Apuntar a la API local

**Por defecto, incluso en depuración, la aplicación apunta a producción**
(`https://recetas-api.angelgf.com.es/`).

Es deliberado. `installDebug` instala en **todos** los dispositivos conectados, y
una compilación de depuración acaba en teléfonos reales. Si apuntara a `localhost`
solo funcionaría con el cable puesto y la API encendida; en cuanto se desconecta,
la aplicación solo sabe decir *"no se ha podido contactar con el servidor"*. Ya
pasó una vez.

Para desarrollar contra la API del equipo, hay que pedirlo:

```powershell
.\gradlew.bat installDebug -PapiLocal
adb reverse tcp:5199 tcp:5199
```

**Por qué así y no con `10.0.2.2`**, que es la dirección con la que el emulador ve
al anfitrión: esa entra por la red y la para el cortafuegos de Windows, cuya
apertura exige permisos de administrador. `adb reverse` va por el canal de
depuración, no toca nada, y además funciona igual con un teléfono real por cable.

Hay que rehacerlo cada vez que se reconecta el dispositivo.

## Probar en el emulador

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd NOMBRE_DEL_AVD
adb wait-for-device
adb reverse tcp:5199 tcp:5199
.\gradlew.bat installDebug -PapiLocal
adb shell am start -n com.angelgf.recetas/.MainActivity
```

Con varios dispositivos conectados, `adb` exige elegir uno: `adb -s emulator-5554 …`.

Y la API local, escuchando y con la base de datos en pie:

```powershell
docker compose up -d
dotnet run --project ..\src\Recetas.Api
```

## Paridad con la web

Desde la feature 014 hace lo mismo que la web: crear, editar y borrar recetas,
fotos, publicar, escalar cantidades, importar desde URL, alta y recuperar
contraseña.

Desde la 028, también favoritos, el visor de fotos, cambiar la contraseña con
la sesión iniciada (en Ajustes, no en pantalla aparte), etiquetas libres,
elegir la foto de portada, que la foto se importe junto con el resto, y
buscar por tipo de plato y por etiqueta. La conversión de unidades al escalar
(026) no pidió nada aquí: la decide el servidor y Android ya sabía pintar
kilogramos y litros.

Desde la 052, lo que la 050 cambió en la web: los listados son una rejilla de
tarjetas con la foto arriba (dos columnas como mínimo), «Mi recetario» se filtra
por tipo de plato, la búsqueda se desplaza entera —el formulario es la cabecera
de la rejilla—, y la ficha abre con la portada en grande (`…/mediana`), un
bloque con tiempo, raciones y número de ingredientes, ingredientes que se
tachan y pasos numerados. **La barra inferior de la web no está**: rehace la
cabecera de la 047 y quedaría pegada al banner; ver el backlog de `roadmap.md`.

Dos reglas están escritas dos veces, aquí y en la web, porque son presentación:
cuándo se numeran los pasos (`PasosDeElaboracion.kt` y `PasosDeElaboracion.cs`)
y las marcas de las tarjetas. Los tests de Kotlin de la primera son los mismos
casos que los de C#: un caso nuevo en un lado va también al otro.

### Navegar y volver (053)

No hay pila de navegación ni `navigation-compose`: la pantalla es un campo del
estado. **Adónde se vuelve** lo dice una sola función, `pantallaAnterior`
(`ui/Atras.kt`), y la usan por igual el botón «atrás» del sistema y «‹ Volver»,
los dos a través de `AppViewModel.atras()`. Una pantalla nueva se añade ahí; el
`when` es exhaustivo, así que el compilador avisa si falta.

- Hay **un solo `BackHandler`**, en `MainActivity`, activo solo cuando hay
  adónde volver: desde el recetario y el inicio de sesión, «atrás» sigue
  cerrando la aplicación. No añadir otro dentro de una pantalla.
- La ficha vuelve al listado desde el que se abrió (`origenDeLaFicha`): el
  recetario, la búsqueda o favoritas.
- Lo escrito en «Buscar» vive en el estado (`criterios`), no en la pantalla,
  para que siga ahí al volver de un resultado. Los campos leen una copia local
  porque un campo de texto necesita que su valor cambie en el mismo instante en
  que se teclea.

### El teclado (053)

La aplicación se dibuja de borde a borde, así que del teclado se ocupa ella:
`adjustResize` en el manifiesto e `imePadding` en el contenedor de
`MainActivity`. Una pantalla nueva con campos de texto no tiene que hacer nada,
salvo poder desplazarse.

La búsqueda es la excepción, por el banner: se encoge ella sola y descuenta el
alto del banner, que se queda debajo del teclado en vez de subir pegado a él.

## Sin conexión (031)

El recetario y cada receta que se abre se guardan en el dispositivo —texto y
miniaturas, nunca fotos a tamaño completo—. Si una petición a la API falla, la
pantalla enseña la última copia guardada con un aviso ("Sin conexión · visto
el DD/MM") en vez de quedarse en blanco. Es solo repliegue: la aplicación pide
red siempre primero, y la copia guardada solo entra si esa petición ya ha
fallado. Sin escalado offline ni escritura offline; ver el detalle y lo que
queda fuera en `spec/features/031-android-sin-conexion/spec.md`.

Cerrar sesión y borrar la cuenta limpian esta copia, para que otra cuenta en
el mismo dispositivo no la herede sin red.

### Enlaces de aplicación

El enlace del correo del alta y del restablecimiento abre la aplicación en lugar
del navegador. Lo autoriza `/.well-known/assetlinks.json`, publicado en la web con
la huella del certificado de **depuración**.

**Para la aplicación descargada de Google Play hace falta además la huella del
certificado con el que Play refirma**, no la de la clave de subida. Ya está
añadida y comprobada: ver el apartado 6 de `playstore/fuentes/publicar.md`.

**AdMob está integrado en el código** (feature 013) y el mensaje de consentimiento
del RGPD ya existe en la consola. Ver más abajo.

## AdMob

Identificadores ya creados en la consola. **No son secretos**: acaban dentro del
APK y cualquiera puede leerlos, así que se versionan.

| Qué | Identificador |
| --- | --- |
| Aplicación | `ca-app-pub-8600791204816041~1145017083` |
| Banner del recetario | `ca-app-pub-8600791204816041/2095402606` |
| Banner de la búsqueda | `ca-app-pub-8600791204816041/9782320932` |

**Dónde van y dónde no.** Banner al pie del recetario y de la búsqueda. **Ninguno
en la ficha de receta**: es la pantalla que se lee cocinando, y `mission.md` dice
que un anuncio que estorbe ahí se quita. Por lo mismo no hay intersticial.

Un bloque por pantalla en vez de uno compartido, para poder medir cuál rinde y
retirar el que moleste sin tocar el otro.

La aplicación figura como **"Debe revisarse"** y con servicio de anuncios
limitado, porque no está publicada en ninguna tienda. Es lo esperado hasta que se
suba a Google Play.

### En depuración se usan bloques de prueba, y no es opcional

Servir o pulsar anuncios **reales** mientras se desarrolla genera lo que AdMob
considera tráfico inválido, y la consecuencia habitual no es un aviso: es la
**suspensión de la cuenta de publicador**, que tiene otras diez aplicaciones
dentro.

Por eso hay dos defensas, a propósito:

1. La compilación de depuración usa los **bloques de prueba públicos de Google**;
   los reales solo entran en la de publicación (`app/build.gradle.kts`).
2. El emulador se registra como **dispositivo de prueba** en `Anuncios.kt`.

Si vas a probar en un teléfono propio, añade su identificador a esa lista: sale en
el logcat la primera vez que se pide un anuncio.

### El mensaje de consentimiento

Hasta que se creó, UMP respondía `no form(s) configured for the input app ID` y el
código no pedía anuncios. El mensaje se crea en **AdMob → Privacidad y mensajes →
Reglamentos europeos**. El 2026-12-12 el formulario salió en un teléfono y, tras
responderlo, el recetario pidió y enseñó el banner (el de prueba: era una copia sin
instalador, ver la 046). Que la copia de Play sirva anuncios reales no se ha
comprobado en un teléfono.

### Lo demás que falta

- **Política de privacidad**: actualizarla cuando los anuncios se sirvan de
  verdad. Hoy dice que no hay publicidad, y es cierto.
- **Declaración de datos** en Google Play, marcando que la aplicación contiene
  anuncios.
