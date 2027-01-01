---
name: android-paridad
description: Particularidades del proyecto Android (Gradle separado, JDK, adb) y estado de paridad de features con la web. Usar al trabajar dentro de android/, o al decidir si un cambio en la web/API necesita tambien un cambio en Android.
---

# Android en Recetas

## Es un proyecto Gradle aparte, no parte de la solución .NET

`android/` es Kotlin + Compose con **su propio proyecto Gradle**, independiente de `Recetas.slnx`. `dotnet build` no lo compila, y `gradlew` no compila la parte .NET. Sus comandos están documentados en `android/README.md`, no en el CLAUDE.md raíz.

- Usa el **JDK 21 embebido en Android Studio**, no el JDK del sistema — un JDK distinto suele dar errores de compilación de Gradle difíciles de relacionar con la causa real.
- Para llegar a la API local desde el emulador/dispositivo: `adb reverse tcp:5199 tcp:5199`, **no** la dirección clásica `10.0.2.2` del emulador — esa entra por la red y el cortafuegos la para.

## Estado de paridad con la web

Android arrancó como esqueleto en la 012 (sesión, recetario, ficha, búsqueda) y desde la 014 escribe recetas igual que la web. Desde la 028 está al día con lo que la web sumó después (favoritos, visor de fotos, cambiar contraseña, etiquetas, portada, importar la foto). Desde la 031 guarda copia local del recetario y las recetas abiertas para repliegue sin red tras un fallo — **nunca escritura offline, solo lectura de lo último bueno.** Desde la 044 también importa desde foto y tiene ayuda en la app.

Desde la 052 tiene lo que la 050 cambió en la web: rejilla de tarjetas, filtro por tipo, portada con la foto mediana, ingredientes que se tachan y pasos numerados.

**Pendiente de paridad: solo la barra inferior de la 050.** Rehace la cabecera de la 047 y quedaría pegada al banner de AdMob al pie; antes hay que leer qué dice la política de AdMob sobre anuncios junto a la navegación. Está en el backlog de `roadmap.md`.

**Reglas de presentación escritas dos veces** (web y Android), con los mismos casos de test en los dos lados: cuándo se numeran los pasos (`PasosDeElaboracion.cs` / `PasosDeElaboracion.kt`). Si se toca una, se toca la otra.

**Navegar (053):** no hay pila. Adónde se vuelve lo dice `pantallaAnterior` (`ui/Atras.kt`), que comparten el botón «atrás» del sistema y «‹ Volver» a través de `AppViewModel.atras()`. Hay un solo `BackHandler`, en `MainActivity`; una pantalla nueva se añade a esa función, no lleva el suyo. El teclado se atiende en la raíz (`adjustResize` + `imePadding`); la búsqueda se lo hace ella misma por el banner.

**Al probar en un emulador con un teléfono conectado por adb, nunca `installDebug`**: instala en todos los dispositivos. Compilar con `assembleDebug -PapiLocal` e instalar con `adb -s emulator-5554 install -r`.

Cuando se añade una feature nueva a la web o a la API, comprobar si Android necesita su propia feature de paridad (patrón habitual: `0NN · Android: al día con la web`, ver 014, 028, 040, 044 en `roadmap.md`) — no asumir que queda pendiente sin más, algunas features son deliberadamente solo-web (ej. 037 vista imprimible se dio por no tener vía de impresión nativa pedida, hasta que la 040 sí la trajo).

## Publicidad

Lleva AdMob desde la 013 (banner al pie del recetario y de la búsqueda, ninguno en la ficha; consentimiento con UMP), **única monetización del producto y solo en esa superficie** — la web y la API no la conocen ni la mencionan en el contrato. Una copia sin instalador (USB/adb) pide el bloque de prueba de Google (`CopiaDePruebas`, 046). Lo que falta en la consola de AdMob está en `android/README.md`. Si se toca, revisar primero `tech-stack.md`: cualquier campo relacionado con publicidad en el contrato compartido (`Recetas.Contratos`) rompería esa separación a propósito mantenida.
