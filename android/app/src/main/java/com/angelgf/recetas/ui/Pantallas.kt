package com.angelgf.recetas.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.consumeWindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.GridItemSpan
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.selection.toggleable
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.foundation.layout.width
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Checkbox
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.FilterChip
import androidx.compose.material3.FilterChipDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedCard
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.platform.LocalFocusManager
import androidx.compose.ui.platform.LocalSoftwareKeyboardController
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Density
import androidx.compose.ui.unit.dp
import com.angelgf.recetas.BuildConfig
import com.angelgf.recetas.datos.RespuestaDeReceta
import com.angelgf.recetas.datos.ResumenDeReceta

// ------------------------------------------------------------ Inicio de sesión

@Composable
fun PantallaDeSesion(estado: EstadoDeLaApp, modelo: AppViewModel) {
    // rememberSaveable y no remember: lo escrito tiene que sobrevivir al giro de
    // pantalla, que es justo cuando más rabia da perderlo.
    var correo by rememberSaveable { mutableStateOf("") }
    var contrasena by rememberSaveable { mutableStateOf("") }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(24.dp),
        verticalArrangement = Arrangement.Center
    ) {
        Text("Recetas", style = MaterialTheme.typography.headlineMedium, fontWeight = FontWeight.Bold)
        Spacer(Modifier.height(24.dp))

        estado.aviso?.let { Aviso(it, esError = false) }
        estado.error?.let { Aviso(it, esError = true) }

        OutlinedTextField(
            value = correo,
            onValueChange = { correo = it },
            label = { Text("Correo electrónico") },
            singleLine = true,
            keyboardOptions = KeyboardOptions(
                keyboardType = KeyboardType.Email,
                imeAction = ImeAction.Next
            ),
            modifier = Modifier.fillMaxWidth()
        )

        Spacer(Modifier.height(12.dp))

        OutlinedTextField(
            value = contrasena,
            onValueChange = { contrasena = it },
            label = { Text("Contraseña") },
            singleLine = true,
            visualTransformation = PasswordVisualTransformation(),
            keyboardOptions = KeyboardOptions(
                keyboardType = KeyboardType.Password,
                imeAction = ImeAction.Done
            ),
            modifier = Modifier.fillMaxWidth()
        )

        Spacer(Modifier.height(20.dp))

        Button(
            onClick = { modelo.iniciarSesion(correo, contrasena) },
            enabled = !estado.cargando && correo.isNotBlank() && contrasena.isNotBlank(),
            modifier = Modifier.fillMaxWidth()
        ) {
            Text(if (estado.cargando) "Entrando…" else "Entrar")
        }

        Spacer(Modifier.height(8.dp))

        TextButton(onClick = { modelo.irARecuperarContrasena() }) {
            Text("¿Has olvidado la contraseña?")
        }

        TextButton(onClick = { modelo.irAlAlta() }) {
            Text("Crear una cuenta")
        }
    }
}

// ------------------------------------------------------------------ Recetario

@Composable
fun PantallaDeRecetario(estado: EstadoDeLaApp, modelo: AppViewModel, anunciosListos: Boolean) {
    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Mi recetario", modelo = modelo)

        estado.cacheDelRecetario?.let { AvisoDeSinConexion(it) }
        estado.error?.let { Aviso(it, esError = true) }

        // weight(1f) para que la rejilla se quede con todo el alto sobrante y el
        // banner no la empuje fuera de la pantalla.
        Box(Modifier.weight(1f)) {
            when {
                estado.cargando && estado.recetas.isEmpty() -> Cargando()

                estado.recetas.isEmpty() -> Vacio(
                    "Todavía no has guardado ninguna receta.",
                    "Empieza por esa que haces de memoria: cuando la busques dentro de seis meses, lo agradecerás."
                )

                else -> {
                    val presentes = remember(estado.recetas) { tiposPresentes(estado.recetas) }

                    // Un tipo que ya no tiene recetas no es un filtro: su botón
                    // ha desaparecido y no habría forma de quitarlo.
                    val tipo = estado.tipoDelRecetario?.takeIf { it in presentes }

                    // Filtro por tipo de plato (052). Solo con dos tipos o más:
                    // con uno, no puede cambiar nada. Va como cabecera de la
                    // rejilla y no fijo encima: entre la cabecera de dos líneas
                    // y el banner, una franja fija más dejaría poco más de dos
                    // filas de tarjetas a la vista.
                    val filtro: (@Composable () -> Unit)? = if (presentes.size > 1) {
                        { FiltroDeTipos(presentes, tipo) { modelo.filtrarRecetario(it) } }
                    } else {
                        null
                    }

                    RejillaDeRecetas(filtrarPorTipo(estado.recetas, tipo), modelo, cabecera = filtro)
                }
            }
        }

        BannerDeAnuncios(BuildConfig.ANUNCIO_RECETARIO, anunciosListos)
    }
}

/**
 * «Todas» y un botón por cada tipo de plato que hay en el recetario (052).
 *
 * No pide nada a la API: deja a la vista una parte de la lista ya cargada.
 */
@Composable
private fun FiltroDeTipos(tipos: List<String>, elegido: String?, alElegir: (String?) -> Unit) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .horizontalScroll(rememberScrollState()),
        horizontalArrangement = Arrangement.spacedBy(8.dp)
    ) {
        BotonDeFiltro("Todas", activo = elegido == null) { alElegir(null) }

        tipos.forEach { tipo ->
            BotonDeFiltro(Etiquetas.deTipo(tipo), activo = elegido == tipo) { alElegir(tipo) }
        }
    }
}

@Composable
private fun BotonDeFiltro(texto: String, activo: Boolean, alPulsar: () -> Unit) {
    FilterChip(
        selected = activo,
        onClick = alPulsar,
        // La marca delante además del color de fondo: el botón activo no puede
        // distinguirse solo por el tono. Al lector de pantalla se lo dice
        // `selected`.
        label = { Text(if (activo) "✓ $texto" else texto) },
        // El acento del producto, no el lila que Material pone por defecto en
        // los contenedores: el tema solo define el terracota (ver Tema.kt).
        colors = FilterChipDefaults.filterChipColors(
            selectedContainerColor = MaterialTheme.colorScheme.primary,
            selectedLabelColor = MaterialTheme.colorScheme.onPrimary
        )
    )
}

private val AnchoMinimoDeTarjeta = 160.dp
private val SeparacionDeLaRejilla = 12.dp

/**
 * Las columnas que quepan, y nunca menos de dos. La cuenta está en
 * [columnasDeLaRejilla], que tiene sus tests; esto solo la aplica y reparte el
 * ancho.
 */
private object DosColumnasOMas : GridCells {
    override fun Density.calculateCrossAxisCellSizes(availableSize: Int, spacing: Int): List<Int> {
        val columnas = columnasDeLaRejilla(availableSize, spacing, AnchoMinimoDeTarjeta.roundToPx())
        val paraRepartir = (availableSize - spacing * (columnas - 1)).coerceAtLeast(0)
        val ancho = paraRepartir / columnas
        val sobrante = paraRepartir % columnas

        return List(columnas) { if (it < sobrante) ancho + 1 else ancho }
    }
}

/**
 * Las recetas de un listado, en tarjetas (052).
 *
 * La comparten «Mi recetario», «Mis favoritas» y los resultados de «Buscar».
 * [cabecera] y [pie] van a todo el ancho y se desplazan con las tarjetas: el
 * filtro del recetario, el formulario de la búsqueda y «Cargar más».
 */
@Composable
private fun RejillaDeRecetas(
    recetas: List<ResumenDeReceta>,
    modelo: AppViewModel,
    cabecera: (@Composable () -> Unit)? = null,
    pie: (@Composable () -> Unit)? = null
) {
    LazyVerticalGrid(
        columns = DosColumnasOMas,
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(start = 16.dp, top = 8.dp, end = 16.dp, bottom = 16.dp),
        horizontalArrangement = Arrangement.spacedBy(SeparacionDeLaRejilla),
        verticalArrangement = Arrangement.spacedBy(SeparacionDeLaRejilla)
    ) {
        if (cabecera != null) {
            item(key = "cabecera", span = { GridItemSpan(maxLineSpan) }) { cabecera() }
        }

        items(recetas, key = { it.id }) { receta -> TarjetaDeReceta(receta, modelo) }

        if (pie != null) {
            item(key = "pie", span = { GridItemSpan(maxLineSpan) }) { pie() }
        }
    }
}

/**
 * Una receta en un listado: la foto arriba y los datos debajo (052).
 *
 * Toda la tarjeta es un solo botón hacia la ficha. Con borde y fondo de
 * superficie, como en la web: así el hueco de una receta sin foto se distingue
 * del resto de la tarjeta.
 */
@Composable
private fun TarjetaDeReceta(receta: ResumenDeReceta, modelo: AppViewModel) {
    OutlinedCard(
        onClick = { modelo.abrirReceta(receta.id) },
        shape = RoundedCornerShape(12.dp),
        modifier = Modifier.fillMaxWidth()
    ) {
        Box {
            val fotoId = receta.fotoDePortadaId

            // Sin descripción: la tarjeta ya se lee entera con el nombre, y «foto
            // de la receta» delante de cada una solo estorbaría.
            ImagenDeLaApi(
                cargar = { fotoId?.let { modelo.miniatura(receta.id, it) } },
                clave = "${receta.id}:${fotoId ?: "sin-foto"}",
                modifier = Modifier
                    .fillMaxWidth()
                    .aspectRatio(4f / 3f),
                esquinas = 0.dp,
                rellenar = true,
                descripcion = null
            )

            marcaDe(receta)?.let { marca ->
                Text(
                    marca,
                    style = MaterialTheme.typography.labelSmall,
                    color = MaterialTheme.colorScheme.onSurface,
                    modifier = Modifier
                        .align(Alignment.TopStart)
                        .padding(8.dp)
                        .background(
                            MaterialTheme.colorScheme.surface.copy(alpha = 0.9f),
                            RoundedCornerShape(6.dp)
                        )
                        .padding(horizontal = 6.dp, vertical = 2.dp)
                )
            }
        }

        Column(Modifier.padding(horizontal = 12.dp, vertical = 10.dp)) {
            // Siempre dos líneas, aunque el nombre quepa en una: las celdas de
            // una rejilla perezosa no se estiran al alto de la fila, y sin esto
            // las tarjetas vecinas medirían distinto.
            Text(
                receta.nombre,
                fontWeight = FontWeight.SemiBold,
                minLines = 2,
                maxLines = 2,
                overflow = TextOverflow.Ellipsis
            )
            Text(
                Etiquetas.deTipo(receta.tipoDePlato)
                    + (receta.tiempoDePreparacion?.let { " · $it min" } ?: ""),
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
            // "Lo que tienes" (038): null si esa búsqueda no se ha usado
            // (recetario, favoritos), así que no aparece ahí.
            receta.ingredientesQueFaltan?.let { faltan ->
                Text(
                    if (faltan == 0) {
                        "Tienes todo lo que hace falta"
                    } else {
                        "Te faltan $faltan de ${receta.ingredientesTotales}"
                    },
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }
    }
}

// ---------------------------------------------------------------------- Ficha

@Composable
fun PantallaDeFicha(estado: EstadoDeLaApp, modelo: AppViewModel, alElegirFoto: (String) -> Unit) {
    // Mientras esta pantalla esté abierta, la pantalla no se apaga: se lee
    // cocinando y con las manos ocupadas. Solo aquí; en toda la aplicación
    // gastaría batería sin motivo.
    MantenerPantallaEncendida()

    val receta = estado.receta

    // Ingredientes tachados (052), por posición y no por nombre: la posición es
    // lo que no cambia al ajustar las raciones. Es estado de esta pantalla: no
    // se guarda ni viaja a la API. Sobrevive al giro y a un cambio de raciones
    // —la ficha no sale de la composición—, y se pierde al abrir otra receta.
    var tachados by rememberSaveable((estado.pantalla as? Pantalla.Ficha)?.recetaId) {
        mutableStateOf(emptyList<Int>())
    }

    Box(Modifier.fillMaxSize()) {
        Column(Modifier.fillMaxSize()) {
            Barra(titulo = receta?.nombre ?: "Receta", modelo = modelo, atras = { modelo.atras() })

            estado.cacheDeLaFicha?.let { AvisoDeSinConexion(it) }
            estado.error?.let { Aviso(it, esError = true) }
            estado.aviso?.let { Aviso(it, esError = false) }

            if (receta == null) {
                if (estado.cargando) Cargando()
            } else {
                Column(
                    modifier = Modifier
                        .verticalScroll(rememberScrollState())
                        .padding(16.dp)
                ) {
                    // Portada en grande (052), pedida en tamaño mediano: la
                    // miniatura se queda borrosa a este ancho, y el archivo
                    // entero es justo lo que la 022 dejó de descargar en cada
                    // apertura. Tocarla abre el visor, igual que la tira.
                    //
                    // Sin fotos no hay ni portada ni hueco: la ficha tiene que
                    // verse igual de terminada.
                    indiceDeLaPortada(receta)?.let { indice ->
                        val foto = receta.fotos[indice]

                        // Con el teléfono tumbado, 4:3 del ancho no cabe en
                        // pantalla: la portada se recorta a menos de media
                        // pantalla en vez de ocuparla entera. De pie nunca llega
                        // a ese tope.
                        val altoMaximo = (LocalConfiguration.current.screenHeightDp * 0.45f).dp

                        ImagenDeLaApi(
                            cargar = { modelo.portada(receta.id, foto.id) },
                            clave = "portada:${receta.id}:${foto.id}",
                            modifier = Modifier
                                .fillMaxWidth()
                                .heightIn(max = altoMaximo)
                                .aspectRatio(4f / 3f)
                                .clip(RoundedCornerShape(12.dp))
                                .clickable(onClickLabel = "Ver la foto a tamaño completo") {
                                    modelo.abrirFoto(indice)
                                },
                            esquinas = 12.dp,
                            rellenar = true
                        )

                        Spacer(Modifier.height(12.dp))
                    }

                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Text(
                            Etiquetas.deTipo(receta.tipoDePlato),
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )

                        if (receta.visibilidad == "Publica") {
                            Spacer(Modifier.width(8.dp))
                            Text(
                                "Publicada",
                                style = MaterialTheme.typography.bodySmall,
                                color = MaterialTheme.colorScheme.primary
                            )
                        }
                    }

                    if (receta.etiquetas.isNotEmpty()) {
                        Spacer(Modifier.height(4.dp))
                        Text(
                            receta.etiquetas.joinToString(" · "),
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                    }

                    Spacer(Modifier.height(12.dp))
                    DatosDeLaReceta(receta)

                    // Miniaturas, no las fotos enteras: la ganancia real del visor
                    // (022) es que la ficha deja de descargar cada archivo completo
                    // solo para enseñar la receta. Solo con dos fotos o más: con
                    // una, la tira repetiría debajo lo que ya se ve en grande.
                    if (receta.fotos.size > 1) {
                        Spacer(Modifier.height(12.dp))
                        TiraDeFotos(receta, modelo)
                    }

                    // El favorito va antes de las acciones de autor y fuera de
                    // ellas: está para todo el que pueda ver la receta, incluida
                    // la propia. Con texto y no solo un corazón: un corazón suelto
                    // se lee como "me gusta", y esto no le cuenta nada a nadie.
                    Spacer(Modifier.height(16.dp))
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        OutlinedButton(onClick = { modelo.cambiarFavorita(receta.id, !receta.esFavorita) }) {
                            Text(if (receta.esFavorita) "Quitar de favoritos" else "Guardar en favoritos")
                        }

                        // Disponible para cualquiera que pueda ver la receta, igual
                        // que el favorito: no es una acción de autor.
                        val contextoDeImpresion = LocalContext.current
                        OutlinedButton(onClick = { imprimirReceta(contextoDeImpresion, receta) }) {
                            Text("Imprimir")
                        }
                    }
                    Text(
                        "Tus favoritos son privados: nadie más los ve.",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )

                    if (receta.esMia) {
                        Spacer(Modifier.height(16.dp))
                        AccionesDeLaReceta(receta, modelo, alElegirFoto)
                    } else {
                Spacer(Modifier.height(12.dp))
                Text(
                    "Esta receta la ha compartido otra persona.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )

                if (receta.puedoRetirarla) {
                    Spacer(Modifier.height(12.dp))
                    Text(
                        "Retirarla la devuelve a privada. No se borra: su autor la conserva.",
                        style = MaterialTheme.typography.bodySmall,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                    ConfirmarAccion(
                        texto = "Retirar de la parte pública",
                        pregunta = "¿Retirar esta receta? Dejará de verse, pero su autor la conserva.",
                        alConfirmar = { modelo.cambiarVisibilidad(receta.id, publicar = false) }
                    )
                }

                DenunciarReceta(receta.id, modelo, yaDenunciada = receta.id in estado.denunciadas)
            }

            Spacer(Modifier.height(20.dp))
            Text("Ingredientes", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
            Spacer(Modifier.height(8.dp))

            receta.raciones?.let { deLaReceta ->
                ControlDeComensales(estado, modelo, deLaReceta)
            }

            receta.ingredientes.forEachIndexed { posicion, linea ->
                LineaDeIngrediente(
                    cantidad = "${Etiquetas.deCantidad(linea.cantidad)} ${Etiquetas.deUnidad(linea.unidad, linea.cantidad)}".trim(),
                    nombre = linea.nombre,
                    marcado = posicion in tachados,
                    alMarcar = { marcar -> tachados = if (marcar) tachados + posicion else tachados - posicion }
                )
            }

            Spacer(Modifier.height(20.dp))
            Text("Elaboración", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
            Spacer(Modifier.height(8.dp))

            // Un párrafo por línea: la API guarda la elaboración como texto y
            // partir en pasos —y numerarlos— es decisión de presentación, igual
            // que en la web.
            val elaboracion = remember(receta.elaboracion) { PasosDeElaboracion.de(receta.elaboracion) }

            elaboracion.pasos.forEachIndexed { posicion, paso ->
                PasoDeLaElaboracion(paso, numero = if (elaboracion.seNumeran) posicion + 1 else null)
            }

                    Spacer(Modifier.height(24.dp))
                }
            }
        }

        if (receta != null) {
            estado.fotoAbierta?.let { indice -> VisorDeFotos(receta, indice, modelo) }
        }
    }
}

/**
 * Lo que se mira antes de empezar a cocinar (052): cuánto tarda, para cuántos
 * es y cuánto lleva. El tiempo y las raciones, solo si la receta los tiene.
 *
 * Las raciones son las guardadas, no las ajustadas: las ajustadas las dice el
 * control de comensales, junto a las cantidades que cambian con ellas.
 */
@Composable
private fun DatosDeLaReceta(receta: RespuestaDeReceta) {
    // Mismo aspecto que una tarjeta del recetario: superficie con borde.
    Surface(
        color = MaterialTheme.colorScheme.surface,
        border = BorderStroke(1.dp, MaterialTheme.colorScheme.outlineVariant),
        shape = RoundedCornerShape(12.dp),
        modifier = Modifier.fillMaxWidth()
    ) {
        Row(Modifier.padding(vertical = 12.dp)) {
            receta.tiempoDePreparacion?.let { Dato("Tiempo", "$it min", Modifier.weight(1f)) }
            receta.raciones?.let { Dato("Raciones", "$it", Modifier.weight(1f)) }
            Dato("Ingredientes", "${receta.ingredientes.size}", Modifier.weight(1f))
        }
    }
}

@Composable
private fun Dato(nombre: String, valor: String, modifier: Modifier = Modifier) {
    // Unidos para el lector de pantalla: «Tiempo, 45 min», no dos paradas.
    Column(
        modifier = modifier.semantics(mergeDescendants = true) { },
        horizontalAlignment = Alignment.CenterHorizontally
    ) {
        Text(
            nombre,
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant
        )
        Text(valor, style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
    }
}

/**
 * Un ingrediente que se puede tachar mientras se cocina (052).
 *
 * Toda la línea es la casilla, no solo el cuadro: con las manos ocupadas se
 * acierta mejor a 48 dp de alto que a un cuadro de 20.
 */
@Composable
private fun LineaDeIngrediente(cantidad: String, nombre: String, marcado: Boolean, alMarcar: (Boolean) -> Unit) {
    val tachado = if (marcado) TextDecoration.LineThrough else null

    Row(
        modifier = Modifier
            .fillMaxWidth()
            .toggleable(value = marcado, role = Role.Checkbox, onValueChange = alMarcar)
            .heightIn(min = 48.dp)
            .padding(vertical = 4.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        // Sin `onCheckedChange`: el toque lo recoge la línea entera.
        Checkbox(checked = marcado, onCheckedChange = null)

        Spacer(Modifier.width(12.dp))

        Text(
            text = cantidad,
            modifier = Modifier.weight(0.35f),
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            textDecoration = tachado
        )
        Text(
            nombre,
            modifier = Modifier.weight(0.65f),
            color = if (marcado) MaterialTheme.colorScheme.onSurfaceVariant else Color.Unspecified,
            textDecoration = tachado
        )
    }
}

/** Un párrafo de la elaboración, con su número delante si los pasos se numeran (052). */
@Composable
private fun PasoDeLaElaboracion(paso: String, numero: Int?) {
    Row(
        modifier = Modifier
            .padding(bottom = 12.dp)
            .semantics(mergeDescendants = true) { }
    ) {
        if (numero != null) {
            Box(
                modifier = Modifier
                    .size(28.dp)
                    .background(MaterialTheme.colorScheme.primary, CircleShape),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    "$numero",
                    style = MaterialTheme.typography.labelLarge,
                    fontWeight = FontWeight.Bold,
                    color = MaterialTheme.colorScheme.onPrimary
                )
            }

            Spacer(Modifier.width(12.dp))
        }

        Text(paso, modifier = Modifier.weight(1f))
    }
}

/**
 * Tira de miniaturas de la ficha (022). Tocar una abre el visor a pantalla
 * completa; solo entonces se pide la foto entera.
 */
@Composable
private fun TiraDeFotos(receta: RespuestaDeReceta, modelo: AppViewModel) {
    LazyRow(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        itemsIndexed(receta.fotos, key = { _, foto -> foto.id }) { indice, foto ->
            Box(Modifier.clickable { modelo.abrirFoto(indice) }) {
                MiniaturaDeReceta(
                    cargar = { modelo.miniatura(receta.id, foto.id) },
                    clave = "mini:${receta.id}:${foto.id}",
                    lado = 88.dp
                )

                if (foto.esPortada) {
                    Text(
                        "★",
                        color = MaterialTheme.colorScheme.primary,
                        style = MaterialTheme.typography.titleMedium,
                        modifier = Modifier
                            .align(Alignment.TopEnd)
                            .padding(2.dp)
                    )
                }
            }
        }
    }
}

/**
 * Foto a tamaño completo sobre la ficha (022 y 025), overlay sobre la
 * pantalla en lugar de una `Pantalla` a la que se navega.
 */
@Composable
private fun VisorDeFotos(receta: RespuestaDeReceta, indiceAbierto: Int, modelo: AppViewModel) {
    val fotos = receta.fotos
    if (fotos.isEmpty()) return

    val indice = indiceAbierto.coerceIn(0, fotos.size - 1)
    val foto = fotos[indice]
    val hayVarias = fotos.size > 1
    var confirmandoBorrado by remember(foto.id) { mutableStateOf(false) }

    // «Atrás» cierra el visor, pero no desde aquí: lo atiende el único
    // `BackHandler` de la aplicación, con `AppViewModel.atras` (053).

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(Color.Black.copy(alpha = 0.92f))
            // Solo el fondo cierra: sin esta parada, pulsar «siguiente» cerraría el visor.
            .clickable(
                indication = null,
                interactionSource = remember { MutableInteractionSource() }
            ) { modelo.cerrarFoto() }
    ) {
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(12.dp)
                .clickable(
                    indication = null,
                    interactionSource = remember { MutableInteractionSource() }
                ) {}
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Text(
                    "Foto ${indice + 1} de ${fotos.size}",
                    color = Color.White,
                    style = MaterialTheme.typography.bodyMedium,
                    modifier = Modifier.weight(1f)
                )

                if (receta.esMia && !foto.esPortada) {
                    BotonDeVisor("★", "Hacer portada") { modelo.hacerPortada(receta.id, foto.id) }
                }

                if (receta.esMia) {
                    BotonDeVisor("🗑", "Borrar foto") { confirmandoBorrado = true }
                }

                BotonDeVisor("×", "Cerrar") { modelo.cerrarFoto() }
            }

            Box(Modifier.weight(1f).fillMaxWidth(), contentAlignment = Alignment.Center) {
                ImagenDeLaApi(
                    cargar = { modelo.foto(receta.id, foto.id) },
                    clave = "grande:${receta.id}:${foto.id}",
                    esquinas = 0.dp,
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = if (hayVarias) 48.dp else 0.dp)
                )

                if (hayVarias) {
                    BotonDeVisor(
                        "‹", "Foto anterior",
                        modifier = Modifier.align(Alignment.CenterStart)
                    ) { modelo.fotoAnterior() }

                    BotonDeVisor(
                        "›", "Foto siguiente",
                        modifier = Modifier.align(Alignment.CenterEnd)
                    ) { modelo.fotoSiguiente() }
                }
            }
        }
    }

    if (confirmandoBorrado) {
        AlertDialog(
            onDismissRequest = { confirmandoBorrado = false },
            title = { Text("Borrar foto") },
            text = { Text("¿Borrar esta foto? No se puede deshacer.") },
            confirmButton = {
                TextButton(onClick = {
                    confirmandoBorrado = false
                    modelo.borrarFoto(receta.id, foto.id)
                    modelo.cerrarFoto()
                }) { Text("Sí, borrar") }
            },
            dismissButton = {
                TextButton(onClick = { confirmandoBorrado = false }) { Text("Cancelar") }
            }
        )
    }
}

@Composable
private fun BotonDeVisor(
    texto: String,
    descripcion: String,
    modifier: Modifier = Modifier,
    onClick: () -> Unit
) {
    Box(
        modifier = modifier
            .padding(4.dp)
            .size(40.dp)
            .clip(CircleShape)
            .background(Color.White.copy(alpha = 0.15f))
            .semantics { contentDescription = descripcion }
            .clickable(onClick = onClick),
        contentAlignment = Alignment.Center
    ) {
        Text(texto, color = Color.White, style = MaterialTheme.typography.titleMedium)
    }
}

/** Editar, foto, compartir y borrar. Solo sobre recetas propias. */
@Composable
private fun AccionesDeLaReceta(
    receta: RespuestaDeReceta,
    modelo: AppViewModel,
    alElegirFoto: (String) -> Unit
) {
    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        OutlinedButton(onClick = { modelo.irAEditarReceta(receta) }) { Text("Editar") }
        OutlinedButton(onClick = { alElegirFoto(receta.id) }) { Text("Foto") }
    }

    Spacer(Modifier.height(8.dp))

    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        val publicada = receta.visibilidad == "Publica"

        OutlinedButton(
            onClick = { modelo.cambiarVisibilidad(receta.id, !publicada) }
        ) { Text(if (publicada) "Dejar de compartir" else "Compartir") }

        ConfirmarAccion(
            texto = "Borrar receta",
            pregunta = "¿Borrar esta receta y sus fotos? No se puede deshacer.",
            alConfirmar = { modelo.borrarReceta(receta.id) }
        )
    }
}

/**
 * Ajuste de comensales.
 *
 * El cálculo y el redondeo los hace el servidor: son reglas de negocio de la
 * feature 010 y reimplantarlas aquí es justo lo que aquella evitó.
 */
@Composable
private fun ControlDeComensales(estado: EstadoDeLaApp, modelo: AppViewModel, deLaReceta: Int) {
    val mostradas = estado.racionesMostradas ?: deLaReceta

    Row(
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(8.dp),
        modifier = Modifier.padding(bottom = 8.dp)
    ) {
        Text("Para")

        OutlinedButton(
            onClick = { modelo.ajustarRaciones(mostradas - 1) },
            enabled = mostradas > 1
        ) { Text("−") }

        Text("$mostradas", fontWeight = FontWeight.Bold)

        OutlinedButton(
            onClick = { modelo.ajustarRaciones(mostradas + 1) },
            enabled = mostradas < 100
        ) { Text("+") }

        Text(if (mostradas == 1) "ración" else "raciones")

        if (mostradas != deLaReceta) {
            TextButton(onClick = { modelo.ajustarRaciones(deLaReceta) }) { Text("Volver a $deLaReceta") }
        }
    }

    if (mostradas != deLaReceta) {
        Text(
            "Cantidades ajustadas. La receta está guardada para $deLaReceta " +
                "${if (deLaReceta == 1) "ración" else "raciones"}, y los pasos siguen citando esas cifras.",
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            modifier = Modifier.padding(bottom = 8.dp)
        )
    }
}

/** Botón con diálogo de confirmación. Borrar no se deshace. */
@Composable
fun ConfirmarAccion(texto: String, pregunta: String, alConfirmar: () -> Unit) {
    var preguntando by remember { mutableStateOf(false) }

    OutlinedButton(onClick = { preguntando = true }) { Text(texto) }

    if (preguntando) {
        AlertDialog(
            onDismissRequest = { preguntando = false },
            title = { Text(texto) },
            text = { Text(pregunta) },
            confirmButton = {
                TextButton(onClick = {
                    preguntando = false
                    alConfirmar()
                }) { Text("Sí, borrar") }
            },
            dismissButton = {
                TextButton(onClick = { preguntando = false }) { Text("Cancelar") }
            }
        )
    }
}

@Composable
fun AvisoDeError(mensaje: String) = Aviso(mensaje, esError = true)

@Composable
fun AvisoDeExito(mensaje: String) = Aviso(mensaje, esError = false)

// -------------------------------------------------------------------- Búsqueda

@Composable
fun PantallaDeBusqueda(estado: EstadoDeLaApp, modelo: AppViewModel, anunciosListos: Boolean) {
    // Lo escrito vive en el modelo (053): la pantalla sale de la composición al
    // abrir un resultado, y al volver tiene que estar como se dejó. Aquí queda
    // una copia, que es la que leen los campos, porque un campo de texto necesita
    // que su valor cambie en el mismo instante en que se teclea, y lo que pasa
    // por el flujo del modelo llega un fotograma después.
    var criterios by remember { mutableStateOf(estado.criterios) }

    fun cambiar(nuevos: CriteriosDeBusqueda) {
        criterios = nuevos
        modelo.cambiarCriterios(nuevos)
    }

    // Buscar suelta el foco, y con él se cierra el teclado: si no, los
    // resultados llegarían detrás de él.
    val foco = LocalFocusManager.current
    val teclado = LocalSoftwareKeyboardController.current

    val buscar = {
        foco.clearFocus()
        teclado?.hide()
        modelo.buscar()
    }

    // La tecla de acción del teclado es «buscar» en todos los campos, y busca.
    val alPulsarBuscar = KeyboardActions(onSearch = { buscar() })
    val conTeclaDeBuscar = KeyboardOptions(imeAction = ImeAction.Search)

    // Alto del banner, para descontarlo del hueco que se le deja al teclado.
    var altoDelBanner by remember { mutableStateOf(0.dp) }
    val densidad = LocalDensity.current

    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Buscar", modelo = modelo, atras = { modelo.atras() })

        estado.error?.let { Aviso(it, esError = true) }

        val resultados = estado.resultados

        // El formulario es la cabecera de la rejilla y se desplaza con los
        // resultados (052), como en la web. Fijo encima les dejaba poco más de
        // cien dp en un teléfono corriente: con tarjetas no cabría ni una fila.
        //
        // Con el teclado abierto, la rejilla se encoge hasta su borde (053), y
        // así se puede desplazar hasta «Buscar» sin cerrarlo. El banner se queda
        // donde está, debajo del teclado, como antes: encima quedaría pegado a
        // la fila de sugerencias, que es sitio de toques por error. Por eso se
        // descuenta su alto, o entre la rejilla y el teclado quedaría una franja
        // vacía de ese tamaño.
        Box(
            Modifier
                .weight(1f)
                .consumeWindowInsets(PaddingValues(bottom = altoDelBanner))
                .imePadding()
        ) {
            RejillaDeRecetas(
                recetas = resultados.orEmpty(),
                modelo = modelo,
                cabecera = {
                    Column {
                        OutlinedTextField(
                            value = criterios.nombre,
                            onValueChange = { cambiar(criterios.copy(nombre = it)) },
                            label = { Text("Nombre") },
                            singleLine = true,
                            keyboardOptions = conTeclaDeBuscar,
                            keyboardActions = alPulsarBuscar,
                            modifier = Modifier.fillMaxWidth()
                        )

                        Spacer(Modifier.height(8.dp))

                        OutlinedTextField(
                            value = criterios.ingredientes,
                            onValueChange = { cambiar(criterios.copy(ingredientes = it)) },
                            label = { Text("Ingredientes, separados por comas") },
                            singleLine = true,
                            keyboardOptions = conTeclaDeBuscar,
                            keyboardActions = alPulsarBuscar,
                            modifier = Modifier.fillMaxWidth()
                        )

                        Spacer(Modifier.height(8.dp))

                        OutlinedTextField(
                            value = criterios.etiquetas,
                            onValueChange = { cambiar(criterios.copy(etiquetas = it)) },
                            label = { Text("Etiquetas, separadas por comas") },
                            singleLine = true,
                            keyboardOptions = conTeclaDeBuscar,
                            keyboardActions = alPulsarBuscar,
                            modifier = Modifier.fillMaxWidth()
                        )

                        Spacer(Modifier.height(8.dp))

                        OutlinedTextField(
                            value = criterios.tengo,
                            onValueChange = { cambiar(criterios.copy(tengo = it)) },
                            label = { Text("Lo que tienes, separado por comas") },
                            supportingText = { Text("No filtra: ordena primero lo que menos falta.") },
                            singleLine = true,
                            keyboardOptions = conTeclaDeBuscar,
                            keyboardActions = alPulsarBuscar,
                            modifier = Modifier.fillMaxWidth()
                        )

                        Spacer(Modifier.height(8.dp))

                        OutlinedTextField(
                            value = criterios.tiempoMaximo,
                            onValueChange = { nuevo ->
                                cambiar(criterios.copy(tiempoMaximo = nuevo.filter { it.isDigit() }.take(3)))
                            },
                            label = { Text("Listo en máximo (minutos)") },
                            supportingText = { Text("Descarta lo más lento, y lo que no dice cuánto tarda.") },
                            singleLine = true,
                            keyboardOptions = KeyboardOptions(
                                keyboardType = KeyboardType.Number,
                                imeAction = ImeAction.Search
                            ),
                            keyboardActions = alPulsarBuscar,
                            modifier = Modifier.fillMaxWidth()
                        )

                        Spacer(Modifier.height(8.dp))

                        Desplegable(
                            "Tipo de plato",
                            listOf("" to "Cualquiera") + TiposDePlato,
                            criterios.tipo,
                            Modifier.fillMaxWidth()
                        ) { cambiar(criterios.copy(tipo = it)) }

                        Spacer(Modifier.height(12.dp))

                        Button(
                            onClick = buscar,
                            enabled = !estado.cargando,
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(if (estado.cargando) "Buscando…" else "Buscar")
                        }

                        if (resultados != null && resultados.isEmpty()) {
                            Vacio(
                                "No hay ninguna receta que cumpla eso.",
                                "Prueba con menos criterios o con otro ingrediente."
                            )
                        }
                    }
                },
                // Página siguiente (029): añade a la lista, no la sustituye.
                // Nunca se ofrece si la búsqueda está en curso, para no pedir
                // dos páginas a la vez. Pide más de la búsqueda que se hizo, no
                // de lo que haya ahora en el formulario: eso lo sabe el modelo.
                pie = if (estado.hayMasResultados) {
                    {
                        Button(
                            onClick = { modelo.buscar(cargarMas = true) },
                            enabled = !estado.cargando,
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(if (estado.cargando) "Cargando…" else "Cargar más")
                        }
                    }
                } else {
                    null
                }
            )
        }

        Box(Modifier.onSizeChanged { altoDelBanner = with(densidad) { it.height.toDp() } }) {
            BannerDeAnuncios(BuildConfig.ANUNCIO_BUSQUEDA, anunciosListos)
        }
    }
}

// ------------------------------------------------------------------ Favoritas

@Composable
fun PantallaDeFavoritas(estado: EstadoDeLaApp, modelo: AppViewModel) {
    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Mis favoritas", modelo = modelo, atras = { modelo.atras() })

        estado.error?.let { Aviso(it, esError = true) }

        Box(Modifier.weight(1f)) {
            when {
                estado.cargando && estado.favoritas.isEmpty() -> Cargando()

                estado.favoritas.isEmpty() -> Vacio(
                    "Todavía no has marcado ninguna receta como favorita.",
                    "Ábrela y toca «Guardar en favoritos» para volver a encontrarla fácilmente."
                )

                else -> RejillaDeRecetas(estado.favoritas, modelo)
            }
        }
    }
}

// ------------------------------------------------------------------- Comunes

@Composable
fun Barra(titulo: String, modelo: AppViewModel, atras: (() -> Unit)? = null) {
    var ayudaAbierta by rememberSaveable { mutableStateOf(false) }

    if (ayudaAbierta) {
        AyudaDialog(alCerrar = { ayudaAbierta = false })
    }

    if (atras != null) {
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .background(MaterialTheme.colorScheme.surface)
                .padding(horizontal = 12.dp, vertical = 8.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            TextButton(onClick = atras) { Text("‹ Volver") }

            Text(
                titulo,
                style = MaterialTheme.typography.titleMedium,
                fontWeight = FontWeight.Bold,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
                modifier = Modifier
                    .weight(1f)
                    .padding(horizontal = 8.dp)
            )
        }

        return
    }

    // Sin «‹ Volver» es la cabecera del recetario, la única con cinco acciones. En
    // una sola fila los botones se miden antes que el título y lo dejaban en «..»
    // (047): el título va en su línea y las acciones debajo.
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(MaterialTheme.colorScheme.surface)
            .padding(horizontal = 12.dp, vertical = 8.dp)
    ) {
        Text(
            titulo,
            style = MaterialTheme.typography.titleMedium,
            fontWeight = FontWeight.Bold,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
            modifier = Modifier.padding(horizontal = 8.dp)
        )

        // Si la pantalla es tan estrecha que las cinco no caben, la fila se desplaza
        // en vez de cortar la última; con sitio de sobra, se reparten por el ancho.
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .horizontalScroll(rememberScrollState()),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            // Relleno reducido: con el relleno por defecto de TextButton las cinco
            // acciones no caben en la línea ni en un teléfono de 390 dp.
            val relleno = PaddingValues(horizontal = 6.dp, vertical = 8.dp)

            TextButton(onClick = { modelo.irACrearReceta() }, contentPadding = relleno) { Text("Nueva") }
            TextButton(onClick = { modelo.irABuscar() }, contentPadding = relleno) { Text("Buscar") }
            TextButton(onClick = { modelo.irAFavoritas() }, contentPadding = relleno) { Text("Favoritas") }

            // Cerrar sesión se movió a Ajustes para hacer sitio a las opciones de
            // privacidad, que Google exige que sean accesibles desde la aplicación.
            TextButton(onClick = { modelo.irAAjustes() }, contentPadding = relleno) { Text("Ajustes") }

            TextButton(onClick = { ayudaAbierta = true }, contentPadding = relleno) { Text("Ayuda") }
        }
    }
}

@Composable
private fun Aviso(mensaje: String, esError: Boolean) {
    val colorFondo = if (esError) {
        MaterialTheme.colorScheme.errorContainer
    } else {
        MaterialTheme.colorScheme.secondaryContainer
    }

    Text(
        text = mensaje,
        modifier = Modifier
            .fillMaxWidth()
            .padding(horizontal = 16.dp, vertical = 8.dp)
            .background(colorFondo, RoundedCornerShape(8.dp))
            .padding(12.dp),
        style = MaterialTheme.typography.bodyMedium
    )
}

/**
 * "Sin conexión · visto el DD/MM" (031). Aparece cuando la pantalla enseña una
 * copia guardada porque la petición a la red ha fallado, nunca antes de
 * intentarla.
 */
@Composable
private fun AvisoDeSinConexion(guardadoEl: Long) {
    val fecha = remember(guardadoEl) {
        java.text.SimpleDateFormat("dd/MM", java.util.Locale.forLanguageTag("es")).format(java.util.Date(guardadoEl))
    }

    Text(
        text = "Sin conexión · visto el $fecha",
        modifier = Modifier
            .fillMaxWidth()
            .padding(horizontal = 16.dp, vertical = 8.dp)
            .background(MaterialTheme.colorScheme.secondaryContainer, RoundedCornerShape(8.dp))
            .padding(12.dp),
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSecondaryContainer
    )
}

@Composable
private fun Cargando() {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        CircularProgressIndicator()
    }
}

@Composable
private fun Vacio(titulo: String, ayuda: String) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .padding(32.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        Text(titulo, style = MaterialTheme.typography.titleMedium)
        Spacer(Modifier.height(8.dp))
        Text(
            ayuda,
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant
        )
    }
}
