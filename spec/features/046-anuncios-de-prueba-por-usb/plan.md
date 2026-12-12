# 046 · Anuncios de prueba en la copia instalada por USB — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Android guarda quién instaló cada aplicación. Una copia instalada con `adb` no tiene instalador, o tiene `com.android.shell`; una instalada desde Play tiene `com.android.vending`. Con ese dato se decide en ejecución qué bloque se pide, justo donde el banner lo usa. Los bloques de `BuildConfig` no cambian: siguen siendo de prueba en depuración y reales en publicación; esto solo sustituye el real por el de prueba cuando la copia no viene de una tienda.

## Implementación

1. `android/app/src/main/java/com/angelgf/recetas/datos/CopiaDePruebas.kt` (nuevo): la decisión como funciones puras (`esInstaladorDePruebas`, `bloqueQueSePide`) y la lectura del instalador con `PackageManager` (`getInstallSourceInfo` desde Android 11, `getInstallerPackageName` antes; `minSdk` es 26), una vez por proceso y escrita en el registro.
2. `android/app/src/main/java/com/angelgf/recetas/ui/Banner.kt`: `BannerDeAnuncios` pide el bloque que diga `CopiaDePruebas`, no el que recibe tal cual.
3. `android/app/src/test/java/com/angelgf/recetas/datos/CopiaDePruebasTests.kt` (nuevo): tests de las funciones puras.
4. `spec/constitution/tech-stack.md`: la regla de los bloques de prueba nombra también la copia instalada por USB.
5. `CLAUDE.md`: junto a «probar el APK de publicación en un teléfono», que esa copia pide anuncios de prueba.

## Decisiones

- **Decidir por el instalador y no por un tercer tipo de compilación** — un tipo «publicación de pruebas» con bloques de prueba dejaría de ser lo que se publica, y la prueba en el teléfono existe para ver exactamente eso (R8 incluido). El instalador distingue las dos copias sin cambiar un byte del APK.
- **En `BannerDeAnuncios` y no en `Pantallas.kt`** — hay dos banners hoy y es el único sitio por el que pasa cualquier bloque; un tercero quedaría cubierto sin acordarse de nada.
- **El mismo bloque de prueba que la depuración** (`ca-app-pub-3940256099942544/6300978111`) — es el que ya se ha visto funcionar en esta app con el banner adaptable.
- **Ante la duda, bloque real** — un fallo al leer el instalador no debe dejar sin anuncios a los usuarios de Play. El riesgo contrario (una prueba a mano con anuncios reales) es el que ya había.
- **Sin dependencias nuevas.** `PackageManager` es del sistema.

## Riesgos

- **Una tienda que no registre instalador** serviría anuncios de prueba a usuarios reales — la app solo se distribuye por Play, que sí lo registra; si se publicara en otra tienda, comprobarlo antes.
- **No está probado en un teléfono** — la decisión tiene tests, pero que Android devuelva lo esperado en cada caso solo se ve en el aparato. Queda como tarea abierta y la línea del registro lo enseña.
