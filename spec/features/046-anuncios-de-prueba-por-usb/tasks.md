# 046 · Anuncios de prueba en la copia instalada por USB — Tareas

- [x] `CopiaDePruebas.kt`: decisión pura y lectura del instalador.
- [x] `BannerDeAnuncios` pide el bloque que diga `CopiaDePruebas`.
- [x] Tests de la decisión en `CopiaDePruebasTests.kt`; `gradlew test` en verde.
- [x] Compila la variante de publicación (`gradlew compileReleaseKotlin`).
- [x] Regla de `tech-stack.md` y nota en `CLAUDE.md`.
- [ ] En un teléfono por USB: la copia de `gplay compilar --apk --instalar` enseña «Test Ad» y el registro dice «Instalador: null» o «com.android.shell».
- [ ] En un teléfono: la copia instalada desde Play (prueba interna) sigue con anuncios reales y el registro dice «Instalador: com.android.vending».
- [ ] Validar contra los criterios de aceptación de `spec.md`.
- [ ] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
