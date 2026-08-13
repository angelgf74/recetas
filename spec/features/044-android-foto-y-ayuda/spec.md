# 044 · Android: importar desde foto y ayuda

**Estado:** implementada ✅

## Qué hace

Cierra los dos huecos de paridad que quedaban entre la web y Android tras la
041 (importar desde foto) y la 043 (ayuda) — ninguna de las dos llegó a
Android cuando se hizo en la web, igual que la 019 y la 037 se dejaron
pendientes hasta la 040:

- **Importar desde foto (041):** en "Nueva receta", junto al campo de
  importar por enlace, un botón "Elegir o hacer una foto" abre el selector de
  imágenes del sistema (el mismo que ya usa Android para añadir una foto a
  una receta existente). El texto se reconoce en el servidor con el mismo
  endpoint que la web, `POST /recetas/importaciones/foto`, y el resultado
  rellena el formulario igual que la importación por URL: revisable, no
  guardado hasta que el usuario pulsa "Crear receta".
- **Ayuda (043):** un botón "Ayuda" en la barra superior de las cuatro
  pantallas principales (Recetario, Buscar, Favoritas, Ajustes) abre un
  diálogo con el mismo contenido que el modal de la web — cuenta, recetario,
  búsqueda, ajustar raciones, las dos importaciones, imprimir/exportar y
  denunciar.

## Por qué

Mismo motivo que la 014 y la 028: la web y Android son dos clientes del mismo
contrato, y un hueco de paridad que no está anotado a propósito es una
regresión silenciosa. Ninguna de las dos figuraba entre los "si se pide, se
añade" de sus features originales — son huecos, no decisiones.

## Criterios de aceptación

- [x] Desde "Nueva receta", elegir una foto de la galería reconoce el texto y
      rellena el formulario (nombre, ingredientes, elaboración, foto si la
      traía) sin crear ninguna receta hasta guardar.
- [x] El mensaje de "texto reconocido, revisa antes de guardar" se distingue
      del de "importado de [origen]" — son dos caminos, no el mismo aviso.
- [x] El botón "Ayuda" abre un diálogo con el contenido completo; se cierra
      con el botón de cerrar, con el sistema (atrás/tocar fuera) o con
      "Cerrar".
- [x] `RespuestaDeImportacion.origen` pasa a nulable en el contrato Android —
      la importación desde foto no tiene URL de origen que devolver, y sin
      este cambio la deserialización del JSON del servidor revienta.
- [x] `./gradlew assembleDebug` compila sin avisos nuevos.

## Fuera de alcance

- **Captura de cámara en vivo.** El selector de imágenes de Android
  (`GetContent`) es el mismo que ya usa la subida de fotos a una receta
  existente (12), que tampoco ofrece cámara en vivo — no se introduce una
  capacidad que el resto de la aplicación no tiene. La web sí ofrece
  `capture="environment"` porque es una simple diferencia de atributo HTML,
  sin coste added; en Android exigiría `ACTION_IMAGE_CAPTURE` y un
  `FileProvider` nuevo — una pieza aparte que no pidió esta feature.
- **Ayuda en las pantallas previas a iniciar sesión** (login, alta,
  recuperar contraseña). No comparten `Barra`; añadirla ahí es una pieza de
  UI aparte, no una extensión de esta.
