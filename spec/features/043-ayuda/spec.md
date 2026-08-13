# 043 · Página de ayuda en un modal

**Estado:** implementado ✅

## Qué hace

Un botón "Ayuda", visible en la cabecera en cualquier página (con sesión o sin
ella), abre un modal con una guía de uso completa de la aplicación: alta,
inicio de sesión, recetario, fotos, búsqueda, favoritos, ajustar raciones,
las dos formas de importar, imprimir, exportar datos, denunciar y la gestión
de la cuenta. Se cierra con el botón de cerrar, con Escape o pulsando fuera
del contenido.

## Por qué

La aplicación ha acumulado 42 features desde el lanzamiento y no hay ningún
sitio dentro de ella que explique qué se puede hacer: quien no lee el
repositorio no sabe que existe importar desde foto, ajustar raciones o
denunciar. Un modal accesible desde cualquier página resuelve eso sin mandar
a nadie fuera de la aplicación ni depender de que exista una web de marketing.

## Criterios de aceptación

- [x] El botón "Ayuda" aparece en la cabecera en toda página, con sesión
      iniciada o sin ella.
- [x] Pulsarlo abre un modal con el contenido de ayuda; la página de detrás
      no se desplaza.
- [x] El modal se cierra con el botón de cerrar, con la tecla Escape y al
      pulsar fuera del contenido (en el fondo).
- [x] Al abrirse, el foco entra en el modal (accesibilidad con teclado y
      lector de pantalla).
- [x] El contenido cubre, como mínimo: alta en dos pasos, inicio de sesión y
      recuperar contraseña; crear/editar recetas y fotos; búsqueda; público
      y privado; favoritos; ajustar raciones; las dos importaciones (URL,
      foto); imprimir; exportar datos; denunciar; y la gestión de la
      cuenta (cambiar contraseña, cerrar sesiones, borrar cuenta).
- [x] No requiere JavaScript propio ni toca la política de seguridad de
      contenido — mismo patrón que el visor de fotos (022).

## Fuera de alcance

- Ayuda contextual por página o buscador dentro del propio texto de ayuda:
  un único modal con todo basta para el tamaño actual del contenido: si crece
  mucho más, se separará en otra feature.
- Capturas de pantalla o vídeo: solo texto, coherente con que la aplicación
  no aloja imágenes de su propia documentación.
- Traducción: la aplicación entera está en español; la ayuda también.
