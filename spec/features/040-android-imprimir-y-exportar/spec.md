# 040 · Android: imprimir y exportar mis datos

**Estado:** hecha

## Qué hace

Cierra los dos únicos huecos de paridad que quedaban entre Android y la
web, ambos delimitados como "solo web" en su feature original hasta que se
pidieran explícitamente:

- **Imprimir una receta** (037): un botón "Imprimir" en la ficha abre el
  diálogo de impresión del propio sistema Android.
- **Descargar mis datos** (019): una sección en Ajustes trae el mismo
  `.zip` que ya podía descargarse desde la web, y ofrece guardarlo o
  compartirlo con el selector del sistema.

## Por qué

`019-exportar-mis-datos/spec.md` decía textualmente: *"Exportar desde
Android [...] Si se pide, se añade"*. `037-vista-imprimible/spec.md`
dejaba la puerta abierta igual: *"Si hiciera falta, es una feature aparte
con su propio alcance"*. Las dos veces se pidió, así que las dos se
cierran aquí.

## Imprimir: mismo enfoque que la web, con la API nativa

La web usa `window.print()` del navegador. Android no tiene navegador de
por medio, pero sí tiene su propio servicio de impresión del sistema
(`android.print.PrintManager`), con el mismo espíritu: un HTML sencillo —
sin fotos, sin acciones— y es el propio diálogo quien decide papel e
impresora, no la aplicación. Se genera con un `WebView` que nunca llega a
mostrarse en pantalla, solo para obtener su `PrintDocumentAdapter`: es el
camino estándar de Android para imprimir HTML sin escribir un adaptador de
impresión a mano.

## Exportar: no hay "carpeta de descargas", así que se comparte

En un navegador de escritorio "descargar" tiene un sitio claro donde caer.
En Android no existe ese concepto de la misma forma: lo natural es
**compartir** el archivo con el selector del sistema (`Intent.ACTION_SEND`)
y dejar que el usuario elija dónde —Drive, un gestor de archivos, otra
aplicación—. El `.zip` se escribe primero a un subdirectorio propio del
caché de la aplicación y se expone por un `FileProvider` acotado a ese
subdirectorio exacto (`file_paths.xml`): nunca una ruta de archivo real,
nunca el caché entero —que también guarda la copia sin conexión (031) y
las miniaturas—.

## Criterios de aceptación

- [x] La ficha de cualquier receta que se pueda ver ofrece "Imprimir",
      igual que el botón de favoritos: no es una acción de autor.
- [x] Imprimir abre el diálogo del sistema con el nombre, el tipo de
      plato, las raciones y el tiempo si los hay, los ingredientes y la
      elaboración. Sin fotos.
- [x] Ajustes ofrece "Descargar mis datos", trae el mismo `.zip` que la
      web y abre el selector para guardarlo o compartirlo.
- [x] El fallo al descargar se dice, no se traga (mismo criterio que el
      resto de `ClienteDeApi.kt`: propagar el error de una acción que el
      usuario ha pedido a propósito, no tragárselo como hacen las
      miniaturas).
- [x] El archivo se sirve por `FileProvider`, nunca por una ruta de
      archivo directa, y solo desde el subdirectorio dedicado a esto —no
      el caché entero de la aplicación.

## Fuera de alcance

- **Elegir formato o carpeta de destino para la impresión.** Lo decide el
  propio diálogo del sistema, como en la web.
- **Guardar el `.zip` en un sitio fijo sin pasar por el selector.** El
  Storage Access Framework (`ACTION_CREATE_DOCUMENT`) lo permitiría, pero
  compartir cubre el mismo caso con menos código y sin pedir el permiso de
  almacenamiento aparte.
