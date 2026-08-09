# 028 · Android: al día con la web — Plan

## Enfoque

Mismo enfoque que la 014: la API ya tiene todo lo necesario, así que esta
feature **no toca el servidor**, solo el cliente Android. Cada apartado
mapea a endpoints que la web ya consume desde 021-027.

## Implementación

1. **Contratos** (`datos/Contratos.kt`): `esFavorita` y `etiquetas` en
   `RespuestaDeReceta`, `etiquetas` en `PeticionDeReceta`, `esPortada` en
   `FotoRespuesta`, `imagen` (`ByteArray?`) en `RespuestaDeImportacion`,
   `PeticionDeCambioDeContrasena`.
2. **`ClienteDeApi`**: `misFavoritas`, `marcarFavorita`,
   `desmarcarFavorita`, `elegirPortada`, `cambiarContrasena`; `buscar` gana
   `tipoDePlato` y `etiquetas` como parámetros repetibles/opcionales, igual
   que ya hace con `ingrediente`.
3. **`AppViewModel`**: acciones para lo anterior; estado del visor (índice
   de la foto abierta, o `null` si está cerrado) en vez de una pantalla
   nueva — es un overlay sobre la ficha, no una navegación.
4. **Pantallas**:
   - `PantallaDeFicha` cambia sus fotos completas por una tira de
     `MiniaturaDeReceta` (ya existente) que abre el visor al tocarlas, y
     añade el toggle de favorito y las etiquetas.
   - `VisorDeFotos`: composable nuevo, `Box` a pantalla completa sobre un
     fondo oscuro, con el contador, las flechas y (si es propia y no es la
     portada) el botón de hacer portada. Mismo patrón que 022 en la web:
     ni JavaScript ni librería nueva, todo con lo que ya trae Compose.
   - `PantallaDeFavoritas`: calco de `ListaDeRecetas` sobre
     `GET /recetas/favoritas`.
   - `PantallaDeCambiarContrasena`: mismo patrón que
     `PantallaDeElegirContrasena`, pero pidiendo la actual primero.
   - `PantallaDeFormulario` gana un campo de etiquetas (chips con texto
     libre, añadir con Enter o botón, quitar tocando la `×`).
   - `PantallaDeBusqueda` gana el desplegable de tipo de plato (mismo que
     el formulario) y un campo de etiquetas.
5. **`MainActivity`**: rutas nuevas `Pantalla.Favoritas` y
   `Pantalla.CambiarContrasena`; la barra gana un acceso a favoritos.

## Decisiones

- **El visor es estado, no una `Pantalla` nueva** en el `sealed interface`
  de navegación: es un overlay sobre la ficha (igual que en la web es una
  capa sobre la misma página), no un sitio al que se navega con "volver".
  Cerrar el visor no debe recargar la ficha ni perder el scroll.
- **La ficha sigue pidiendo la receta entera con sus fotos**, no solo
  miniaturas: a diferencia de la web, aquí no hace falta un segundo
  endpoint para la miniatura por separado en la lista, porque ya existe
  (`GET /fotos/{id}/miniatura`) y es lo que se usa para pintar la tira.
  El visor pide la foto completa (`GET /fotos/{id}`) solo cuando se abre,
  no antes: es la ganancia real de esta parte de la feature, la misma que
  motivó la 022 en la web.
- **Las etiquetas se escriben como texto libre separado por Enter/coma**,
  no autocompletado: no hay endpoint para listar etiquetas existentes y
  añadir uno solo para esto sería una superficie nueva para un ahorro de
  tecleo menor.
- **Cambiar contraseña reutiliza el mismo límite de peticiones que ya
  aplica el servidor** (`CambioDeContrasena`); el cliente no necesita
  saber nada de eso, solo mostrar el mensaje de error si llega.

## Riesgos

- **Tamaño**, otra vez: siete apartados en una sola feature. Mitigación:
  cada apartado es independiente en el código (una pantalla, una acción),
  así que un fallo en uno no bloquea probar los demás.
- **El visor reutiliza `ImagenDeLaApi`**, que cachea por `clave`; hay que
  vigilar que la clave de la foto grande y la de la miniatura no choquen
  (usan rutas de descarga distintas, así que la clave ya es distinta).
