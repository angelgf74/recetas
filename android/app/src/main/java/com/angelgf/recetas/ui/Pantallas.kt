package com.angelgf.recetas.ui

import androidx.activity.compose.BackHandler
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
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.foundation.layout.width
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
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
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.style.TextOverflow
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

        // weight(1f) para que la lista se quede con todo el alto sobrante y el
        // banner no la empuje fuera de la pantalla.
        Box(Modifier.weight(1f)) {
            when {
                estado.cargando && estado.recetas.isEmpty() -> Cargando()

                estado.recetas.isEmpty() -> Vacio(
                    "Todavía no has guardado ninguna receta.",
                    "Empieza por esa que haces de memoria: cuando la busques dentro de seis meses, lo agradecerás."
                )

                else -> ListaDeRecetas(estado.recetas, modelo)
            }
        }

        BannerDeAnuncios(BuildConfig.ANUNCIO_RECETARIO, anunciosListos)
    }
}

@Composable
private fun ListaDeRecetas(
    recetas: List<ResumenDeReceta>,
    modelo: AppViewModel,
    pie: (@Composable () -> Unit)? = null
) {
    LazyColumn(
        contentPadding = androidx.compose.foundation.layout.PaddingValues(16.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp)
    ) {
        items(recetas, key = { it.id }) { receta ->
            Card(
                shape = RoundedCornerShape(8.dp),
                modifier = Modifier
                    .fillMaxWidth()
                    .clickable { modelo.abrirReceta(receta.id) }
            ) {
                Row(
                    modifier = Modifier.padding(12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    val fotoId = receta.fotoDePortadaId

                    MiniaturaDeReceta(
                        cargar = { fotoId?.let { modelo.miniatura(receta.id, it) } },
                        clave = "${receta.id}:${fotoId ?: "sin-foto"}"
                    )

                    Column(Modifier.weight(1f)) {
                        Text(receta.nombre, fontWeight = FontWeight.SemiBold)
                        Text(
                            Etiquetas.deTipo(receta.tipoDePlato)
                                + (receta.tiempoDePreparacion?.let { " · $it min" } ?: "")
                                + if (receta.visibilidad == "Publica") " · Publicada" else "",
                            style = MaterialTheme.typography.bodySmall,
                            color = MaterialTheme.colorScheme.onSurfaceVariant
                        )
                        // "Lo que tienes" (038): null si esa búsqueda no se ha
                        // usado (recetario, favoritos), así que no aparece ahí.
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
        }

        if (pie != null) {
            item { pie() }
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

    Box(Modifier.fillMaxSize()) {
        Column(Modifier.fillMaxSize()) {
            Barra(titulo = receta?.nombre ?: "Receta", modelo = modelo, atras = { modelo.irAlRecetario() })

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
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Text(
                            Etiquetas.deTipo(receta.tipoDePlato)
                                + (receta.raciones?.let { " · $it ${if (it == 1) "ración" else "raciones"}" } ?: "")
                                + (receta.tiempoDePreparacion?.let { " · $it min" } ?: ""),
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

                    // Miniaturas, no las fotos enteras: la ganancia real del visor
                    // (022) es que la ficha deja de descargar cada archivo completo
                    // solo para enseñar la receta.
                    if (receta.fotos.isNotEmpty()) {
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

            receta.ingredientes.forEach { linea ->
                Row(Modifier.padding(vertical = 4.dp)) {
                    Text(
                        text = "${Etiquetas.deCantidad(linea.cantidad)} ${Etiquetas.deUnidad(linea.unidad, linea.cantidad)}".trim(),
                        modifier = Modifier.weight(0.4f),
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                    Text(linea.nombre, modifier = Modifier.weight(0.6f))
                }
            }

            Spacer(Modifier.height(20.dp))
            Text("Elaboración", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
            Spacer(Modifier.height(8.dp))

            // Un párrafo por línea: la API guarda la elaboración como texto y
            // partir en pasos es decisión de presentación, igual que en la web.
            receta.elaboracion.split('\n')
                .map { it.trim() }
                .filter { it.isNotEmpty() }
                .forEach { paso ->
                    Text(paso, modifier = Modifier.padding(bottom = 12.dp))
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

    BackHandler { modelo.cerrarFoto() }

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
    var nombre by rememberSaveable { mutableStateOf("") }
    var ingredientes by rememberSaveable { mutableStateOf("") }
    var etiquetas by rememberSaveable { mutableStateOf("") }
    var tengo by rememberSaveable { mutableStateOf("") }
    var tipo by rememberSaveable { mutableStateOf("") }
    var tiempoMaximo by rememberSaveable { mutableStateOf("") }

    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Buscar", modelo = modelo, atras = { modelo.irAlRecetario() })

        Column(Modifier.padding(16.dp)) {
            OutlinedTextField(
                value = nombre,
                onValueChange = { nombre = it },
                label = { Text("Nombre") },
                singleLine = true,
                modifier = Modifier.fillMaxWidth()
            )

            Spacer(Modifier.height(8.dp))

            OutlinedTextField(
                value = ingredientes,
                onValueChange = { ingredientes = it },
                label = { Text("Ingredientes, separados por comas") },
                singleLine = true,
                keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search),
                modifier = Modifier.fillMaxWidth()
            )

            Spacer(Modifier.height(8.dp))

            OutlinedTextField(
                value = etiquetas,
                onValueChange = { etiquetas = it },
                label = { Text("Etiquetas, separadas por comas") },
                singleLine = true,
                keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search),
                modifier = Modifier.fillMaxWidth()
            )

            Spacer(Modifier.height(8.dp))

            OutlinedTextField(
                value = tengo,
                onValueChange = { tengo = it },
                label = { Text("Lo que tienes, separado por comas") },
                supportingText = { Text("No filtra: ordena primero lo que menos falta.") },
                singleLine = true,
                keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search),
                modifier = Modifier.fillMaxWidth()
            )

            Spacer(Modifier.height(8.dp))

            OutlinedTextField(
                value = tiempoMaximo,
                onValueChange = { nuevo -> tiempoMaximo = nuevo.filter { it.isDigit() }.take(3) },
                label = { Text("Listo en máximo (minutos)") },
                supportingText = { Text("Descarta lo más lento, y lo que no dice cuánto tarda.") },
                singleLine = true,
                keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                modifier = Modifier.fillMaxWidth()
            )

            Spacer(Modifier.height(8.dp))

            Desplegable(
                "Tipo de plato",
                listOf("" to "Cualquiera") + TiposDePlato,
                tipo,
                Modifier.fillMaxWidth()
            ) { tipo = it }

            Spacer(Modifier.height(12.dp))

            Button(
                onClick = {
                    modelo.buscar(nombre, ingredientes, tipo.ifBlank { null }, etiquetas, tengo,
                        tiempoMaximo.toIntOrNull())
                },
                enabled = !estado.cargando,
                modifier = Modifier.fillMaxWidth()
            ) {
                Text(if (estado.cargando) "Buscando…" else "Buscar")
            }
        }

        estado.error?.let { Aviso(it, esError = true) }

        val resultados = estado.resultados

        Box(Modifier.weight(1f)) {
            when {
                resultados == null -> Unit
                resultados.isEmpty() -> Vacio(
                    "No hay ninguna receta que cumpla eso.",
                    "Prueba con menos criterios o con otro ingrediente."
                )
                else -> ListaDeRecetas(resultados, modelo) {
                    // Página siguiente (029): añade a la lista, no la sustituye.
                    // Nunca se ofrece si la búsqueda está en curso, para no pedir
                    // dos páginas a la vez.
                    if (estado.hayMasResultados) {
                        Button(
                            onClick = {
                                modelo.buscar(
                                    nombre, ingredientes, tipo.ifBlank { null }, etiquetas, tengo,
                                    tiempoMaximo.toIntOrNull(), cargarMas = true)
                            },
                            enabled = !estado.cargando,
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(if (estado.cargando) "Cargando…" else "Cargar más")
                        }
                    }
                }
            }
        }

        BannerDeAnuncios(BuildConfig.ANUNCIO_BUSQUEDA, anunciosListos)
    }
}

// ------------------------------------------------------------------ Favoritas

@Composable
fun PantallaDeFavoritas(estado: EstadoDeLaApp, modelo: AppViewModel) {
    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Mis favoritas", modelo = modelo, atras = { modelo.irAlRecetario() })

        estado.error?.let { Aviso(it, esError = true) }

        Box(Modifier.weight(1f)) {
            when {
                estado.cargando && estado.favoritas.isEmpty() -> Cargando()

                estado.favoritas.isEmpty() -> Vacio(
                    "Todavía no has marcado ninguna receta como favorita.",
                    "Ábrela y toca «Guardar en favoritos» para volver a encontrarla fácilmente."
                )

                else -> ListaDeRecetas(estado.favoritas, modelo)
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
