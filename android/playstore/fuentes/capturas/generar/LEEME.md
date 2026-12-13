# Capturas de la ficha de Play

Genera las seis capturas de `../../../listing/es-ES/images/phoneScreenshots/`
(1080×2160, titular arriba y pantalla de la app debajo).

No sale ningún dato real: la cuenta es de demostración, vive solo en la base local y
sus recetas son las de `datos/recetas-de-ejemplo.json`.

## Qué hace falta

- Docker en marcha (PostgreSQL local) y la API local: `docker compose up -d` y
  `dotnet run --project src/Recetas.Api`, desde la raíz. Guarda la salida de la API
  en un fichero si la cuenta de demostración aún no existe: el alta saca de ahí el
  enlace `[CORREO SIMULADO]`.
- Un emulador (se hicieron con `Pixel_10`, 1080×2424 a 420 ppp) y la compilación de
  depuración contra la API local.
- Las fotos en `fotos/` (no están en git; la tabla de abajo dice de dónde salen).
- Node y Chrome.

## Pasos

Desde `android/`, con el JDK de Android Studio:

    ./gradlew.bat :app:assembleDebug -PapiLocal
    adb -s emulator-5554 install -r app/build/outputs/apk/debug/app-debug.apk

**No uses `installDebug`**: instala en todos los dispositivos conectados, y con un
teléfono enchufado intentaría sustituir la copia de Play.

Preparar el emulador (tema claro, sin Internet para que no cargue el anuncio de
prueba; la API llega por `adb reverse`, que no pasa por la red):

    adb -s emulator-5554 reverse tcp:5199 tcp:5199
    adb -s emulator-5554 shell cmd uimode night no
    adb -s emulator-5554 shell svc wifi disable
    adb -s emulator-5554 shell svc data disable

Y desde esta carpeta, con la contraseña de la cuenta de demostración en una variable
de entorno (12 caracteres como mínimo; nunca en la línea de comandos):

    node sembrar.mjs --log <salida de la API>   # cuenta, recetas, fotos y favoritas
    node capturar.mjs                           # recorre la app y deja crudas/
    node componer.mjs                           # monta las seis capturas

    cd ../../../..          # android/
    gplay ficha publicar --solo-imagenes        # ensayo; --publicar con el sí de Angel

`sembrar.mjs` se niega a hablar con otra cosa que la API local, y es idempotente.
`capturar.mjs` toca la pantalla por el texto de los botones: si cambia un rótulo de
la app, hay que cambiarlo también ahí. Los titulares están en `componer.mjs`.

Al terminar, devuelve la red al emulador (`svc wifi enable`, `svc data enable`).

## Fotos

De Wikimedia Commons, todas CC0 o de dominio público (sin obligación de atribución),
bajadas a 1280 px de ancho el 2026-12-13. Son ilustrativas: el plato de la foto no
siempre es exactamente el de la receta.

| Fichero | Original | Autor | Licencia |
| --- | --- | --- | --- |
| `crema-calabaza.jpg` | [Autumn Soup (Unsplash).jpg](https://commons.wikimedia.org/wiki/File:Autumn_Soup_(Unsplash).jpg) | Cala cala_maffia | CC0 |
| `lentejas.jpg` | [Fakes - Kouzina 2025-06-02.jpg](https://commons.wikimedia.org/wiki/File:Fakes_-_Kouzina_2025-06-02.jpg) | Andy Li | CC0 |
| `hummus.jpg` | [Houmous.jpg](https://commons.wikimedia.org/wiki/File:Houmous.jpg) | Popo le Chien | CC0 |
| `arroz-pollo.jpg` | [Pollo con arroz - Flickr - Marieloreto.jpg](https://commons.wikimedia.org/wiki/File:Pollo_con_arroz_-_Flickr_-_Marieloreto.jpg) | Mariela Morales | CC0 |
| `torrijas.jpg` | [French toast 003.jpg](https://commons.wikimedia.org/wiki/File:French_toast_003.jpg) | Ocdp | CC0 |
| `arroz-leche.jpg` | [Arros amb llet.jpg](https://commons.wikimedia.org/wiki/File:Arros_amb_llet.jpg) | Slastic | Public domain |
| `tarta-queso.jpg` | [Blueberry Basque cake.jpg](https://commons.wikimedia.org/wiki/File:Blueberry_Basque_cake.jpg) | Fumikas Sagisavas | CC0 |
| `gazpacho.jpg` | [Gazpacho 001.jpg](https://commons.wikimedia.org/wiki/File:Gazpacho_001.jpg) | Nasobema lyricum | CC0 |
| `croquetas.jpg` | [Chashu Croquettes - Bone Daddies 2026-03-24.jpg](https://commons.wikimedia.org/wiki/File:Chashu_Croquettes_-_Bone_Daddies_2026-03-24.jpg) | Andy Li | CC0 |
| `ensaladilla.jpg` | [Russian salad.jpg](https://commons.wikimedia.org/wiki/File:Russian_salad.jpg) | Cmkeating2 | Public domain |
| `albondigas.jpg` | [Polpette Al Sugo - Nanninella.jpg](https://commons.wikimedia.org/wiki/File:Polpette_Al_Sugo_-_Nanninella.jpg) | Andy Li | CC0 |
| `flan.jpg` | [Leche flan from the Philippines.jpg](https://commons.wikimedia.org/wiki/File:Leche_flan_from_the_Philippines.jpg) | Obsidian Soul | CC0 |
