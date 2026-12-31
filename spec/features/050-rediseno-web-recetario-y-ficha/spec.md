# 050 · Web: recetario en rejilla y ficha más visual

**Estado:** implementado ✅

## Qué hace

Cambia cómo se ven y se recorren, en la web, las dos pantallas que más se usan: los listados de recetas y la ficha.

- **Listados en rejilla.** «Mi recetario», «Mis favoritos» y los resultados de «Buscar» dejan de ser filas con una miniatura pequeña y pasan a ser tarjetas con la foto grande arriba y, debajo, el nombre, el tipo de plato, el tiempo y las marcas que ya había («Publicada», «De otra persona», «Te faltan 2 de 7»). Dos columnas en el móvil y más según el ancho.
- **Filtro por tipo de plato en «Mi recetario».** Una fila de botones —«Todas» y un botón por cada tipo que haya en el recetario— deja a la vista solo las recetas de ese tipo.
- **Barra inferior en pantallas estrechas.** «Mi recetario», «Buscar», «Nueva», «Favoritos» y «Mi cuenta» quedan siempre a la vista al pie, en lugar de detrás del botón de menú. «Salir» pasa a la cabecera, junto a «Ayuda».
- **Ficha con la foto de portada en grande**, a todo el ancho de la columna, servida en un tamaño intermedio nuevo. Pulsarla abre el visor, igual que las miniaturas.
- **Datos clave en un bloque**: tiempo, raciones y número de ingredientes, cada uno solo si la receta lo tiene.
- **Raciones con botones − y +** a los lados del número, que se sigue pudiendo escribir.
- **Ingredientes que se tachan.** Cada ingrediente lleva una casilla para marcarlo mientras se cocina. No se guarda en ningún sitio.
- **Pasos numerados** en la elaboración.
- **Acciones de autor con nombre.** Editar, añadir foto, compartir y borrar siguen a la vista, cada una con su icono y su texto. «Imprimir» también.

El diseño de referencia está en el lienzo «Recetas: aspecto más visual y fácil de usar» (https://claude.ai/artifact/9JiYUEuDJpfutfiKDBcsxH), con las diferencias que se explican en `plan.md`.

## Por qué

`tokens.css` dice que «la foto de la receta es la protagonista», y en los listados ocupa un cuadrado pequeño al lado del texto. En la ficha salen miniaturas en tira, los datos que se miran antes de empezar a cocinar (cuánto tarda, para cuántos) van en una línea gris y los pasos son párrafos sin número, difíciles de retomar cuando se levanta la vista de la sartén. En el móvil, los cinco destinos de la aplicación están detrás de un botón de menú.

`mission.md` pide que el producto sea «usable con las manos sucias: pocas pantallas, texto legible, sin fricción» y que «encontrar» pese más que «acumular». Esta feature no añade ninguna función de producto: hace más fácil reconocer una receta de un vistazo y seguirla mientras se cocina.

## Criterios de aceptación

_Listados_

- [x] En «Mi recetario», «Mis favoritos» y los resultados de «Buscar», cada receta es una tarjeta con la foto de portada arriba y debajo el nombre, el tipo de plato, el tiempo (si lo tiene) y las mismas marcas que hoy.
- [x] Una receta sin fotos sale con el hueco de la foto ocupado por el icono de la aplicación sobre un fondo de color, del mismo tamaño que las demás: la rejilla no queda desalineada ni con un marco vacío.
- [x] A 360 px de ancho la rejilla tiene dos columnas y ningún nombre se sale de su tarjeta; a 1280 px tiene cuatro o más.
- [x] Toda la tarjeta es un enlace a la ficha y se alcanza con el teclado.

_Filtro por tipo_

- [x] En «Mi recetario», con recetas de dos tipos o más, aparece «Todas» y un botón por cada tipo presente, y ninguno de un tipo que no tenga recetas.
- [x] Pulsar un tipo deja solo las recetas de ese tipo; pulsar «Todas» las devuelve todas. No se hace ninguna petición nueva a la API.
- [x] Con recetas de un solo tipo, o con el recetario vacío, la fila de botones no aparece.
- [x] El botón activo se distingue sin depender solo del color y lo anuncia un lector de pantalla (`aria-pressed`).

_Navegación_

- [x] Con sesión y por debajo de 40rem de ancho, hay una barra fija al pie con «Mi recetario», «Buscar», «Nueva», «Favoritos» y «Mi cuenta», cada uno con icono y texto, y el botón de menú ya no existe.
- [x] El destino en el que se está queda señalado en la barra (`aria-current`).
- [x] La barra no tapa el final de ninguna página: el último elemento se puede desplazar hasta quedar visible por encima de ella.
- [x] «Salir» sigue siendo alcanzable en todos los anchos.
- [x] Sin sesión no hay barra. A partir de 40rem la navegación sigue en la cabecera, como hoy.
- [x] La barra no sale en la vista impresa, ni la portada.

_Foto mediana (API)_

- [x] `GET /recetas/{id}/fotos/{fotoId}/mediana` devuelve la foto reducida a 960 px de ancho como máximo, sin ampliar las que ya son más estrechas.
- [x] Sin sesión responde `401`. Para una receta privada ajena, o una foto que no existe, responde `404`, igual que la miniatura.
- [x] La foto mediana de una foto subida antes de esta feature se genera en la primera petición y **después** de comprobar `PuedeVerla`.
- [x] Borrar una foto, una receta o una cuenta borra también el archivo mediano.

_Ficha_

- [x] Una receta con fotos enseña la de portada en grande al principio, pedida en tamaño mediano; pulsarla abre el visor en esa foto.
- [x] Una receta sin fotos no enseña ni la foto ni un hueco en su lugar.
- [x] Con dos fotos o más sigue habiendo una tira de miniaturas desde la que abrir cualquiera en el visor. Con una sola, la tira no aparece.
- [x] El bloque de datos enseña el tiempo y las raciones solo si la receta los tiene, y siempre el número de ingredientes.
- [x] Los botones − y + cambian las raciones de una en una, dentro de 1–100, y piden las cantidades al servidor igual que hoy el campo numérico, que sigue ahí.
- [x] Cada ingrediente se puede marcar y desmarcar; marcado, se ve tachado. Las marcas sobreviven a un cambio de raciones y desaparecen al abrir otra receta o recargar. No viaja nada a la API.
- [x] Con dos párrafos o más, los pasos de la elaboración salen numerados; con uno solo no hay nada que numerar. Si algún párrafo ya empieza con su propio número («1.», «2)», «3 -», «Paso 4:»), no se añade numeración a ninguno. Una cantidad o una temperatura al principio («200 g de harina», «90 °C») no cuenta como numeración.
- [x] Editar, añadir foto, compartir o dejar de compartir y borrar se ofrecen con texto visible, solo al autor. «Imprimir» y el favorito, a cualquiera que vea la receta.
- [x] La vista impresa sigue sacando la receta sin botones, sin casillas y sin tachados.

_Calidad_

- [x] Los colores, tamaños de letra y medidas que esta feature añade están en `tokens.css`, no escritos en cada regla. Los grosores de borde y de contorno siguen en píxeles, como en el resto de `app.css`.
- [x] Texto y controles cumplen contraste AA, y las áreas táctiles nuevas miden al menos `--altura-tactil`.
- [x] `dotnet test` en verde, con tests nuevos para la foto mediana (aplicación y API), el filtro, la barra, la numeración de pasos y el tachado.
- [x] No cambia nada en `android/`.

## Fuera de alcance

- **Android.** Va en su propia feature de paridad, como la 040 y la 044. La barra inferior rehace allí la cabecera que la 047 acaba de fijar y convive con el banner de AdMob, así que merece su spec.
- **El formulario de receta, «Mi cuenta», el formulario de «Buscar» y las pantallas de alta y contraseña.** No se rediseñan; solo heredan lo que cambie en la cabecera.
- **Cambiar el ancho de la miniatura** (320 px). En una tarjeta de escritorio a doble densidad se verá algo blanda. Subirlo dejaría las miniaturas ya generadas en el tamaño viejo, y regenerarlas es otra tarea.
- **Tema oscuro en la web.** Android lo tiene; la web no, y sigue sin tenerlo.
- **Guardar el filtro o los ingredientes tachados.** Son estado de la pantalla. «Recordar el último filtro de búsqueda» sigue en el backlog.
- **Tipografía descargada.** Se mantiene la pila del sistema: en WebAssembly cada descarga se paga en el arranque.
