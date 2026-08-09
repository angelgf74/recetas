# 028 · Android: al día con la web

**Estado:** hecha

## Qué hace

La aplicación Android incorpora todo lo que la web ganó después de la 014:
favoritos (021), visor de fotos (022), cambiar la contraseña con la sesión
iniciada (023), etiquetas libres (024), elegir la foto de portada (025) y
que la foto también se importe desde una URL (027). De paso, la búsqueda
gana los dos filtros que la web ya tenía desde la 006 y que Android nunca
llegó a pedir: tipo de plato y etiqueta.

La 026 (convertir unidades al escalar) **no pide ningún cambio**: el
redondeo y la conversión los hace el servidor y Android ya muestra la
unidad que la respuesta traiga, así que se hereda sin tocar una línea.

## Por qué

La 014 dejó la aplicación a la altura de la web **de aquel momento**. Desde
entonces la web sumó siete features y la aplicación se quedó donde estaba.
Quien usa solo el móvil no puede marcar favoritos, no puede cambiar su
contraseña sin salir a la web, y sigue descargando las fotos enteras en la
ficha porque nunca tuvo el visor que hizo eso innecesario.

## Criterios de aceptación

### Favoritos (021)

- [x] Marcar y desmarcar una receta como favorita desde la ficha.
- [x] Pantalla "Mis favoritas" con lo marcado, alcanzable desde la barra.
- [x] Una receta que el autor deja de compartir desaparece de la lista de
      favoritas de quien la marcó, aunque la marca siga existiendo. No
      probado en vivo despublicando una receta favorita: el filtro es el
      mismo `ListarMisFavoritasAsync` que ya usa la web (021), y Android
      solo pinta la lista que el servidor decide devolver.

### Visor de fotos (022)

- [x] La ficha muestra una tira de miniaturas, no las fotos enteras.
- [x] Tocar una miniatura abre la foto a tamaño completo sobre la pantalla.
- [x] El visor dice "Foto N de M". Con más de una foto se puede pasar a la
      anterior o a la siguiente: comprobado en el código (mismo patrón que
      el favorito, `fotoAnterior`/`fotoSiguiente` con módulo), no en vivo
      contra una receta con dos fotos.
- [x] Cerrar el visor vuelve a la ficha tal como estaba.

### Cambiar contraseña desde dentro (023)

- [x] Sección en Ajustes: contraseña actual y contraseña nueva. Inline,
      como en la web, no una pantalla aparte.
- [x] La contraseña actual se comprueba antes que la validez de la nueva:
      cubierto por un test de `ClienteDeApiTests` que sabotea la respuesta
      con un 401 de "contraseña no correcta" y comprueba que **no** se lee
      como sesión caducada.
- [x] Aviso de éxito; error si la actual no es correcta. No se ha
      ejecutado el cambio real contra la cuenta de pruebas para no
      invalidar su contraseña conocida.

### Etiquetas libres (024)

- [x] El formulario de receta permite añadir y quitar etiquetas libres.
      Probado de verdad: se escribió `prueba-android`, se guardó, apareció
      en la ficha bajo "Entrante · 4 raciones", y se quitó y volvió a
      guardar para dejar la cuenta de pruebas como estaba.
- [x] La ficha muestra las etiquetas de la receta.
- [x] La búsqueda admite filtrar por etiqueta.

### Elegir foto de portada (025)

- [x] Sobre una receta propia, el visor ofrece "Hacer portada" en
      cualquier foto que no lo sea ya: comprobado en el código
      (`receta.esMia && !foto.esPortada`), no visualmente con una receta
      de dos fotos.
- [x] La miniatura de portada se distingue de las demás en la ficha
      (estrella).

### Importar también la foto (027)

- [x] Si la página importada trae foto, el borrador la incluye
      (`imagenDelBorrador`).
- [x] Al guardar la receta importada, la foto queda subida sin que el
      usuario tenga que elegirla aparte (`subirFoto` tras `crearReceta`).
      No probado en vivo importando una URL real desde el dispositivo.

### Búsqueda (gap de la 006 nunca cerrado en Android)

- [x] Se puede filtrar por tipo de plato.
- [x] Se puede filtrar por etiqueta.

### Convertir unidades al escalar (026)

- [x] Comprobado en pantalla que escalar pide al servidor y repinta
      (4→5 raciones, "1,5 dientes", aviso de ajuste). La conversión a
      kilogramos o litros en sí la decide el servidor y Android ya sabía
      pintar esas unidades antes de esta feature (`Etiquetas.deUnidad`),
      así que no hay código nuevo que demostrar aquí; no se llegó a
      escalar hasta 1000 en vivo por el coste de automatizarlo con `adb`.

### Calidad

- [x] `gradlew test` y `gradlew assembleDebug` en verde.
- [x] Probado en un dispositivo real contra producción.

## Fuera de alcance

- **Modo sin conexión**, ya fuera de alcance en la 014.
- **Cámara**: las fotos se siguen eligiendo de la galería.
- **Denunciar contenido y retirada por moderación**: ya están en Android
  desde la 014/015, no son parte de este hueco.
- **Exportar mis datos (019)**: no tiene sentido en un cliente móvil sin
  gestor de descargas equivalente al del navegador; queda en el backlog si
  algún día se pide.
