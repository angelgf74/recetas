# 046 · Anuncios de prueba en la copia instalada por USB

**Estado:** implementado ✅

## Qué hace

Una copia de publicación de la app Android instalada por USB (`gplay compilar --apk --instalar`, `adb install`) pide el bloque de anuncios de prueba de Google, igual que ya hace la compilación de depuración. La copia instalada desde Play no cambia: sigue pidiendo los bloques reales.

## Por qué

`CLAUDE.md` manda probar el APK de publicación en un teléfono antes de subir, porque es la única forma de ver lo que R8 deja. Esa copia lleva los bloques reales (`build.gradle.kts`, tipo `release`), así que cada prueba sirve anuncios reales a quien desarrolla. `tech-stack.md` ya dice qué pasa con eso: servir o pulsar anuncios propios es tráfico inválido y la consecuencia habitual es la suspensión de la cuenta de publicador, que tiene otras diez aplicaciones. La regla de la 013 cubría la depuración; la copia de publicación probada a mano se quedó fuera.

## Criterios de aceptación

- [x] Con un instalador vacío, nulo o `com.android.shell` (el de `adb`), el bloque que se pide es el de prueba de Google, sea cual sea el de la compilación.
- [x] Con cualquier otro instalador (`com.android.vending`, otra tienda) se pide el bloque de la compilación, sin cambios.
- [x] Si no se puede leer el instalador, se pide el bloque de la compilación: ante la duda, anuncios reales, para que un fallo aquí no deje sin ingresos a la copia de Play.
- [x] La decisión queda en el registro (`adb logcat -s Anuncios`) con el instalador leído.
- [x] `gradlew test` en verde, con tests de la decisión.
- [x] No cambia nada en la API, en la web ni en `Recetas.Contratos`.

## Fuera de alcance

- **Registrar el teléfono como dispositivo de prueba.** Su identificador depende del aparato y de la firma, y no se conoce en compilación; se da de alta en la consola de AdMob si hace falta. La copia de prueba interna de Play sigue llevando anuncios reales: ahí no se tocan.
- **Forzar el Espacio Económico Europeo en el consentimiento** fuera de depuración: la copia de publicación tiene que comportarse como la de Play en todo lo que no sea el bloque.
- **Comprobarlo en un teléfono** queda como tarea abierta hasta tener uno conectado por USB.
