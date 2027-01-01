# 052 · Android: al día con la 050

**Estado:** implementado ✅

## Qué hace

Lleva a la aplicación Android lo que la 050 cambió en la web, salvo la barra inferior.

- **Listados en rejilla.** «Mi recetario», «Mis favoritas» y los resultados de «Buscar» dejan de ser filas con una miniatura de 64 dp y pasan a ser tarjetas con la foto arriba y, debajo, el nombre, el tipo de plato, el tiempo y lo que falta («Te faltan 2 de 7»). Sobre la foto, la marca «Publicada» o «De otra persona». Dos columnas en un teléfono y más según el ancho.
- **Filtro por tipo de plato en «Mi recetario».** «Todas» y un botón por cada tipo que haya en el recetario.
- **La búsqueda se desplaza entera.** El formulario deja de estar fijo encima de los resultados: va al principio de la misma lista, como en la web.
- **Ficha con la foto de portada en grande**, pedida en el tamaño mediano de la 050. Tocarla abre el visor.
- **Datos clave en un bloque**: tiempo, raciones y número de ingredientes.
- **Ingredientes que se tachan** mientras se cocina. No se guarda en ningún sitio.
- **Pasos numerados** en la elaboración, en la pantalla y en la vista impresa.

## Por qué

La 050 dejó Android fuera a propósito y lo apuntó en el backlog. Desde entonces las dos superficies enseñan el mismo recetario de dos maneras: en la web la foto es lo primero que se ve y en Android sigue siendo un cuadrado de 64 dp al lado del texto. La ficha es la pantalla que se lee cocinando —por eso no lleva anuncios y mantiene la pantalla encendida—, y es justo donde tachar un ingrediente o retomar el paso 4 ahorra más.

No añade ninguna función de producto ni toca la API: el endpoint de la foto mediana existe desde la 050 y se diseñó contando con esto.

## Criterios de aceptación

_Listados_

- [x] En «Mi recetario», «Mis favoritas» y los resultados de «Buscar», cada receta es una tarjeta con la foto de portada arriba (4:3) y debajo el nombre, el tipo de plato y el tiempo si lo tiene.
- [x] Una receta sin foto, o cuya foto no se puede descargar, enseña un hueco del mismo tamaño con el icono de la olla: la rejilla no queda desalineada.
- [x] En un teléfono de 360 dp de ancho la rejilla tiene dos columnas; en uno más estrecho, también dos; a partir de unos 600 dp, tres o más.
- [x] Un nombre largo ocupa dos líneas como mucho y no se sale de la tarjeta.
- [x] Una receta propia publicada lleva la marca «Publicada»; una ajena, «De otra persona».
- [x] En la búsqueda con «Lo que tienes», la tarjeta sigue diciendo cuántos ingredientes faltan.
- [x] «Cargar más» sigue al final de los resultados de la búsqueda, a todo el ancho.
- [x] El banner de anuncios sigue al pie del recetario y de la búsqueda, fuera de la rejilla, y no hay ninguno en la ficha. Comprobado en el código, no con un anuncio en pantalla (ver el plan).

_Filtro por tipo_

- [x] En «Mi recetario», con recetas de dos tipos o más, aparece «Todas» y un botón por cada tipo presente, en el orden de la lista de tipos, y ninguno de un tipo sin recetas.
- [x] Tocar un tipo deja solo las recetas de ese tipo; tocar «Todas» las devuelve todas. No se hace ninguna petición a la API.
- [x] Con recetas de un solo tipo, o con el recetario vacío, la fila no aparece.
- [x] El botón activo se distingue sin depender solo del color y un lector de pantalla lo anuncia como seleccionado. Lo segundo lo da `FilterChip`; no se ha oído con TalkBack.
- [x] El filtro se conserva al abrir una receta y volver. Si el tipo filtrado deja de tener recetas, se ven todas.

_Búsqueda_

- [x] El formulario y los resultados se desplazan juntos: con resultados, se puede llegar al último sin que el formulario ocupe la pantalla.
- [x] Lo escrito en el formulario sigue ahí al volver arriba y al girar la pantalla.

_Ficha_

- [x] Una receta con fotos enseña la de portada en grande al principio, pedida a `GET /recetas/{id}/fotos/{fotoId}/mediana`; tocarla abre el visor en esa foto.
- [x] Si la foto mediana no se puede descargar, se enseña la miniatura —de la red o de la copia guardada—. Sin conexión, una receta ya vista sigue enseñando su portada.
- [x] Una receta sin fotos no enseña ni la portada ni un hueco en su lugar.
- [x] Con dos fotos o más sigue habiendo una tira de miniaturas; con una sola, la tira no aparece.
- [x] El bloque de datos enseña el tiempo y las raciones solo si la receta los tiene, y siempre el número de ingredientes.
- [x] Cada ingrediente se puede marcar y desmarcar tocando cualquier punto de su línea; marcado, se ve tachado. Las marcas sobreviven a un cambio de raciones y a girar la pantalla, y desaparecen al abrir otra receta. No viaja nada a la API.
- [x] Con dos párrafos o más, los pasos salen numerados; con uno solo, no. Si algún párrafo ya empieza con su propio número («1.», «2)», «3 -», «Paso 4:»), no se numera ninguno. Una cantidad o una temperatura al principio («200 g de harina», «90 °C») no cuenta como numeración.
- [x] La vista impresa numera los pasos con la misma regla, y sigue sin casillas ni tachados.

_Calidad_

- [x] `gradlew test` en verde, con tests nuevos para la numeración de pasos, los tipos presentes y el filtro, el número de columnas, la ruta de la foto mediana y el repliegue a la miniatura.
- [x] `gradlew assembleDebug` compila sin avisos nuevos.
- [x] Visto en un emulador contra la API local: recetario, filtro, búsqueda, favoritas y ficha, en tema claro y oscuro. Lo que no se pudo ver está en el plan.
- [x] No cambia nada fuera de `android/` salvo la documentación: ni la API, ni la web, ni los contratos.
- [x] No se añade ninguna dependencia.

## Fuera de alcance

- **La barra inferior.** Rehace la cabecera que la 047 fijó y quedaría pegada al banner de AdMob. Antes hay que mirar qué dice la política de AdMob sobre anuncios junto a la navegación; nadie lo ha mirado todavía. Sigue en el backlog de `roadmap.md`.
- **Mover las acciones de autor al final de la ficha**, donde están en la web. En Android están antes de los ingredientes y ahí se quedan: cambiar de sitio «Editar» a quien ya lo tiene localizado es una decisión aparte de esta paridad.
- **Campo numérico de raciones.** La web lo conserva junto a los botones − y +; Android solo tiene los botones, desde la 014, y no se le añade.
- **Guardar la foto mediana para verla sin conexión.** La 031 guarda texto y miniaturas, y así sigue.
- **Guardar el filtro o los ingredientes tachados entre sesiones.** «Recordar el último filtro de búsqueda» sigue en el backlog.
- **Dejar de pedir otra vez las miniaturas al desplazar la lista.** Ya pasaba con las filas; no empeora ni se arregla aquí.
- **Subir la versión y publicar en Play.** Es otro paso, con `gplay`.
