package com.angelgf.recetas.ui

import android.graphics.BitmapFactory
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp

/**
 * Pinta una imagen que solo se sirve con autenticación.
 *
 * No se usa una biblioteca de carga de imágenes apuntada a la URL: el endpoint
 * exige la cabecera `Authorization` y una carga normal no la manda. Se piden los
 * bytes con el cliente autenticado y se decodifican aquí.
 *
 * @param rellenar Si la imagen ocupa todo el tamaño que le da [modifier],
 *   recortando lo que sobre (052). Es lo que necesitan la tarjeta, la portada y
 *   las miniaturas, que tienen un hueco de proporción fija. Sin él, la imagen
 *   toma el ancho y el alto que le corresponda: así la enseña el visor, entera.
 * @param descripcion Lo que lee un lector de pantalla, o `null` si la imagen
 *   acompaña a un texto que ya lo dice todo, como en las tarjetas.
 */
@Composable
fun ImagenDeLaApi(
    cargar: suspend () -> ByteArray?,
    clave: String,
    modifier: Modifier = Modifier,
    esquinas: Dp = 8.dp,
    rellenar: Boolean = false,
    descripcion: String? = "Foto de la receta"
) {
    var bytes by remember(clave) { mutableStateOf<ByteArray?>(null) }
    var fallo by remember(clave) { mutableStateOf(false) }

    LaunchedEffect(clave) {
        val descargados = cargar()
        bytes = descargados
        fallo = descargados == null
    }

    val actuales = bytes
    val mapa = remember(actuales) {
        actuales?.let {
            runCatching { BitmapFactory.decodeByteArray(it, 0, it.size) }.getOrNull()
        }
    }

    val tamano = if (rellenar) Modifier.fillMaxSize() else Modifier.fillMaxWidth()

    Box(
        modifier = modifier.clip(RoundedCornerShape(esquinas)),
        contentAlignment = Alignment.Center
    ) {
        when {
            mapa != null -> Image(
                bitmap = mapa.asImageBitmap(),
                contentDescription = descripcion,
                // Sin rellenar, la foto se enseña entera (`Fit`). Con `Crop` y
                // solo el ancho fijado, Compose le daba a la imagen el alto en
                // píxeles del archivo y el visor enseñaba una franja de la foto
                // en vez de la foto (052).
                contentScale = if (rellenar) ContentScale.Crop else ContentScale.Fit,
                modifier = tamano
            )

            // El hueco se pinta igual aunque la imagen falte: si no, las tarjetas
            // de al lado quedarían desalineadas. Y es el mismo para una receta
            // sin foto que para una foto que no se ha podido descargar: en un
            // listado, las dos son «aquí no hay foto que enseñar».
            else -> Box(
                modifier = tamano.background(MaterialTheme.colorScheme.surfaceVariant),
                contentAlignment = Alignment.Center
            ) {
                if (fallo) {
                    Text(
                        text = "🍲",
                        style = if (rellenar) {
                            MaterialTheme.typography.headlineMedium
                        } else {
                            MaterialTheme.typography.titleLarge
                        },
                        // Es un dibujo de relleno: leído en voz alta sería «olla
                        // de comida» delante de cada receta sin foto.
                        modifier = Modifier
                            .padding(4.dp)
                            .clearAndSetSemantics { }
                    )
                }
            }
        }
    }
}

/** Miniatura cuadrada, para la tira de fotos de la ficha. */
@Composable
fun MiniaturaDeReceta(
    cargar: suspend () -> ByteArray?,
    clave: String,
    lado: Dp = 64.dp
) {
    ImagenDeLaApi(cargar = cargar, clave = clave, modifier = Modifier.size(lado), rellenar = true)
}
