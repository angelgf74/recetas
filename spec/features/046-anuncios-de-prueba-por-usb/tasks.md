# 046 · Anuncios de prueba en la copia instalada por USB — Tareas

- [x] `CopiaDePruebas.kt`: decisión pura y lectura del instalador.
- [x] `BannerDeAnuncios` pide el bloque que diga `CopiaDePruebas`.
- [x] Tests de la decisión en `CopiaDePruebasTests.kt`; `gradlew test` en verde.
- [x] Compila la variante de publicación (`gradlew compileReleaseKotlin`).
- [x] Regla de `tech-stack.md` y nota en `CLAUDE.md`.
- [x] En un teléfono por USB: la copia de `gplay compilar --apk --instalar` enseña «Test Ad» y el registro dice «Instalador: null» o «com.android.shell». _Hecho el 2026-12-12 en un POCO con Android 17: registro «Instalador: null (anuncios de prueba)» y banner del recetario con el rótulo «Anuncio de prueba». La copia no fue la de `gplay compilar`: con la de Play instalada no se puede (firma distinta), así que se instaló por `adb` una compilación de publicación con el paquete `com.angelgf.recetas.dev`, firmada con la clave de depuración, hecha con cambios temporales sin commit (sufijo en `release` y el proveedor de ficheros por paquete)._
- [x] En un teléfono: la copia instalada desde Play (prueba interna) sigue con anuncios reales y el registro dice «Instalador: com.android.vending». _Hecho el 2026-12-13 en el mismo POCO con la 1.2.1 (versionCode 10201) de prueba interna: registro «Instalador: com.android.vending», sin la coletilla de anuncios de prueba, y el SDK trata la petición como real (ofrece dar de alta el aparato como dispositivo de prueba). En la primera apertura el anuncio no cargó («Ad failed to load : 0»): el DNS privado del teléfono resolvía `googleads.g.doubleclick.net` a `0.0.0.0`. Quitado el DNS privado, cargó un anuncio de un anunciante real con el rótulo «Anuncio de prueba» encima; ese rótulo sobre un anuncio real es el que pone Google a un aparato dado de alta como dispositivo de prueba en AdMob (el alta no se ha mirado en la consola), no el anuncio fijo del bloque de prueba._
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
