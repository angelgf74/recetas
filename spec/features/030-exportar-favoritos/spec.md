# 030 · Exportar los favoritos con el resto de los datos

**Estado:** hecha

## Qué hace

El paquete de `GET /yo/datos` (019) añade una lista de las recetas
marcadas como favoritas: nombre y tipo de plato de cada una, no su
contenido.

## Por qué

La 019 exporta las recetas propias, completas. Los favoritos —marca
propia de la 021— se quedaron fuera: hoy no hay ninguna forma de
llevarse la lista de "lo que guardé para volver a encontrarlo".

## La decisión que este backlog dejó pendiente

El propio backlog anotaba la tensión sin resolverla: *"un favorito ajeno
es una referencia a contenido de otra persona: exportar solo
identificadores no sirve de nada, y exportar los nombres metería
contenido ajeno en el paquete de uno"*. Las dos posturas son ciertas a
la vez, así que ninguna de ellas es la respuesta completa:

- **Solo el identificador** no sirve de nada fuera de la aplicación: un
  UUID no le dice nada a quien abre el archivo dentro de un año.
- **La receta entera** sí sería colarle a alguien el trabajo de otra
  persona en su propio paquete —justo lo que el `LEEME.txt` de la 019 ya
  promete que no pasa: *"Recetas de otras personas, aunque las hubieras
  podido ver"*—.

La resolución: **nombre y tipo de plato, nada más**. Es el mismo nivel de
detalle que ya ve cualquier usuario registrado en el recetario compartido
al mirar una tarjeta de receta pública —ninguna receta llega a ser
favorita sin ser antes visible, `PuedeVerla` de por medio (021)—, así que
no expone nada que ese usuario no pudiera ver ya. Lo que no se lleva es
justo lo que sí sería "la receta": ingredientes, elaboración y fotos.
Eso sigue siendo de quien la escribió, y el `LEEME.txt` se actualiza para
decirlo con esta precisión en vez de la más amplia de antes.

## Criterios de aceptación

- [x] `datos.json` incluye una lista `favoritos`, cada uno con `nombre`,
      `tipoDePlato` y `esMia`.
- [x] Un favorito no lleva ingredientes, elaboración, raciones,
      visibilidad ni fotos — el tipo que lo representa no tiene esos
      campos, así que no hay manera de que se cuelen. Comprobado además
      contra el JSON crudo en `Exportar_IncluyeUnaFavoritaAjena_SoloNombreYTipo`.
- [x] Una receta ajena favorita que el autor haya dejado de compartir (o
      que ya no exista) no aparece: mismo filtro de visibilidad que ya
      usa `GET /recetas/favoritas` (`ListarFavoritasAsync`), reutilizado
      tal cual. Cubierto por `Exportar_DespublicarLaFavoritaAjena_LaSacaDeFavoritos`.
- [x] Una receta propia marcada como favorita aparece en `favoritos` con
      `esMia: true`, además de en `recetas` con su contenido completo:
      son dos listas con propósitos distintos, no hace falta que se
      excluyan entre sí. Cubierto por
      `Exportar_FavoritaPropia_ApareceEnFavoritosYCompletaEnRecetas`, y
      comprobado que `esMia` distingue de verdad: saboteado a invertirlo,
      caen los dos tests que miran ese campo; revertido, vuelven a pasar.
- [x] `LEEME.txt` explica qué hay en `favoritos` y deja claro que no es
      el contenido de esas recetas.

## Fuera de alcance

- **Exportar cuándo se marcó cada favorito.** El dominio no guarda esa
  fecha para nada más (`ListarFavoritasAsync` ordena por ella pero no la
  expone), y añadirla solo para esto sería una columna nueva por un dato
  de curiosidad, no de portabilidad.
- **Android.** La exportación ya era "fuera de alcance" en la 028 por no
  tener un gestor de descargas equivalente al del navegador; esto no lo
  cambia.
