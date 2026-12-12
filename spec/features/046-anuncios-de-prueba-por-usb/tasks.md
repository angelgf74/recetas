# 046 · Anuncios de prueba en la copia instalada por USB — Tareas

- [x] `CopiaDePruebas.kt`: decisión pura y lectura del instalador.
- [x] `BannerDeAnuncios` pide el bloque que diga `CopiaDePruebas`.
- [x] Tests de la decisión en `CopiaDePruebasTests.kt`; `gradlew test` en verde.
- [x] Compila la variante de publicación (`gradlew compileReleaseKotlin`).
- [x] Regla de `tech-stack.md` y nota en `CLAUDE.md`.
- [x] En un teléfono por USB: la copia de `gplay compilar --apk --instalar` enseña «Test Ad» y el registro dice «Instalador: null» o «com.android.shell». _Hecho el 2026-12-12 en un POCO con Android 17: registro «Instalador: null (anuncios de prueba)» y banner del recetario con el rótulo «Anuncio de prueba». La copia no fue la de `gplay compilar`: con la de Play instalada no se puede (firma distinta), así que se instaló por `adb` una compilación de publicación con el paquete `com.angelgf.recetas.dev`, firmada con la clave de depuración, hecha con cambios temporales sin commit (sufijo en `release` y el proveedor de ficheros por paquete)._
- [ ] En un teléfono: la copia instalada desde Play (prueba interna) sigue con anuncios reales y el registro dice «Instalador: com.android.vending». _Pendiente de la próxima versión: la 1.2 que hay en Play es anterior a esta feature._
- [ ] Validar contra los criterios de aceptación de `spec.md`.
- [ ] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
