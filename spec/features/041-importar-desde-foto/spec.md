# 041 · Importar receta desde una foto (OCR)

**Estado:** hecha

## Qué hace

El usuario hace o elige una foto de una página de receta — de un libro
impreso o de una nota manuscrita — y la aplicación **rellena el formulario
de receta nueva** con lo que ha podido reconocer en esa foto. Nada se guarda
hasta que el usuario revisa y pulsa guardar, exactamente igual que al
importar desde una URL (011).

## Por qué

`mission.md` nombra "libretas, capturas, enlaces" como los sitios donde hoy
viven las recetas dispersas. La 011 resolvió "enlaces". Esta resuelve
"libretas y capturas": la receta de un libro de cocina físico o de una nota
manuscrita de la abuela hoy solo se puede teclear a mano, letra por letra.

## Encaje con la misión

Mismos límites que ya fijó la 011 y que aquí se mantienen igual:

- **De una en una**, una foto por importación.
- **Sin catálogo**: lo reconocido va al recetario privado de quien lo pide.
- **Nace privada**, como cualquier receta. Publicarla sigue siendo un acto
  explícito.
- **El autor manda sobre sus datos**: nada se persiste hasta que el usuario
  revisa el borrador y guarda.

## Motor de reconocimiento

El texto se reconoce con **PaddleOCR, en local**, no con un servicio en la
nube: sin cuenta de un tercero que crear, sin coste por llamada y sin enviar
fotos del usuario fuera del servidor. A cambio, el reconocimiento de
manuscrito es notablemente peor que el de una nube — se acepta ese límite a
propósito, y el borrador es siempre revisable, igual que ya lo es un JSON-LD
mal formado en la 011.

## Criterios de aceptación

### Reconocimiento

- [x] `POST /recetas/importaciones/foto` con una foto legible de una receta
      impresa devuelve un **borrador**: nombre, ingredientes y elaboración
      reconocibles en la mayoría de casos.
- [x] Una foto manuscrita razonablemente clara también produce texto
      aprovechable — no exacto, pero revisable.
- [x] **No crea ninguna receta.** El borrador se guarda solo si el usuario
      envía después el formulario.
- [x] **La foto no se guarda como foto de la receta.** Solo se usa para
      extraer texto.
- [x] Exige sesión: sin JWT, `401`.

### Segmentación

- [x] Con encabezados reconocibles ("Ingredientes", "Elaboración",
      "Preparación"...) el texto reconocido se reparte correctamente entre
      ingredientes y pasos.
- [x] Sin encabezados reconocibles, se aplica una heurística de reserva y el
      borrador llega igual, aprovechable aunque menos fiable.
- [x] Una línea de ingrediente no interpretable no se descarta: entra con su
      texto como nombre, igual que ya hace `AnalizadorDeIngrediente` con las
      importaciones por URL.

### Límites y errores

- [x] Mismo tope de tamaño y mismos formatos admitidos (JPEG/PNG/WebP por
      bytes, no por lo que declare el cliente) que `POST /recetas/{id}/fotos`.
- [x] Formato no admitido → `400`.
- [x] Foto mayor que el máximo → `413`.
- [x] Sin texto reconocible en absoluto → `422`, con mensaje de que hay que
      copiarla a mano.
- [x] Fallo del motor de OCR → `502` genérico, sin detalle interno.
- [x] El endpoint tiene límite de frecuencia propio.

### Calidad

- [x] `dotnet build`/`dotnet test` en verde.
- [x] Test de que un texto sin encabezados igualmente produce un borrador
      aprovechable.
- [x] Test de que una imagen sin texto responde `422`.

## Fuera de alcance

- **Guardar la foto fotografiada como foto de la receta.**
- **Reconocer varias recetas en una sola foto**, o varias fotos en una
  importación — de una en una, igual que la 011.
- **Traducir o corregir la ortografía** del texto reconocido.
- **Cliente Android.** La paridad se añade después, como ya ocurrió entre la
  011 y la 014, y entre la 027 y la 028.
