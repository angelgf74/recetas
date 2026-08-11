package com.angelgf.recetas.ui

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.net.Uri
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.core.content.FileProvider
import com.angelgf.recetas.datos.Anuncios
import java.io.File
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

private const val URL_DE_LA_POLITICA = "https://recetas.angelgf.com.es/privacidad.html"

/**
 * Ajustes de la aplicación.
 *
 * Existe sobre todo por una razón concreta: **Google exige que el usuario pueda
 * revocar el consentimiento publicitario desde dentro de la aplicación**, y sin
 * ese enlace no deja publicar en Play. Un consentimiento que no se puede retirar
 * tampoco valdría bajo el RGPD, que da el mismo peso a darlo y a quitarlo.
 *
 * De paso recoge el enlace a la política de privacidad y el cierre de sesión, que
 * antes vivía en la barra superior.
 */
@Composable
fun PantallaDeAjustes(estado: EstadoDeLaApp, modelo: AppViewModel) {
    val contexto = LocalContext.current
    val actividad = contexto as? Activity

    // Cuántas recetas y fotos hay dentro: la baja lo dice antes de pedir
    // confirmación, y con números concretos, no con un "esto es irreversible".
    LaunchedEffect(Unit) { modelo.cargarResumenDeLaCuenta() }

    // El .zip acaba de llegar (019): se escribe a disco y se ofrece
    // compartirlo, y se avisa al ViewModel de que ya se ha consumido para no
    // repetirlo si esta pantalla se vuelve a dibujar.
    LaunchedEffect(estado.datosDescargados) {
        estado.datosDescargados?.let { bytes ->
            compartirDatosExportados(contexto, bytes)
            modelo.datosDescargadosConsumidos()
        }
    }

    // Solo se ofrece si UMP dice que hace falta: fuera del Espacio Económico
    // Europeo no hay nada que revocar, y un botón que abre un formulario vacío
    // confunde más que ayuda.
    var hayOpciones by remember {
        mutableStateOf(actividad != null && Anuncios.hayQueOfrecerOpcionesDePrivacidad(actividad))
    }

    Column(Modifier.fillMaxSize()) {
        Barra(titulo = "Ajustes", modelo = modelo, atras = { modelo.irAlRecetario() })

        Column(
            Modifier
                .verticalScroll(rememberScrollState())
                .padding(16.dp)
        ) {
            Text("Privacidad", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
            Spacer(Modifier.height(8.dp))

            if (hayOpciones && actividad != null) {
                Text(
                    "Puedes cambiar o retirar el consentimiento que diste para la publicidad.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
                Spacer(Modifier.height(8.dp))

                OutlinedButton(
                    onClick = {
                        Anuncios.mostrarOpcionesDePrivacidad(actividad) {
                            hayOpciones = Anuncios.hayQueOfrecerOpcionesDePrivacidad(actividad)
                        }
                    },
                    modifier = Modifier.fillMaxWidth()
                ) { Text("Opciones de privacidad de los anuncios") }

                Spacer(Modifier.height(12.dp))
            }

            OutlinedButton(
                onClick = {
                    contexto.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(URL_DE_LA_POLITICA)))
                },
                modifier = Modifier.fillMaxWidth()
            ) { Text("Política de privacidad") }

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            Text("Cuenta", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
            Spacer(Modifier.height(8.dp))

            estado.identidad?.let {
                Text(
                    it.correo,
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
                Spacer(Modifier.height(8.dp))
            }

            TextButton(onClick = { modelo.cerrarSesion() }) { Text("Cerrar sesión") }

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            // Antes de la zona de baja y de cualquier otra cosa, no después:
            // quien vaya a irse debería encontrarse primero la forma de
            // llevarse sus datos (019), igual orden que en la web.
            DescargarMisDatos(estado, modelo)

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            CambiarContrasena(estado, modelo)

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            CerrarTodasLasSesiones(modelo)

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            EnviarSugerencia(estado, modelo)

            Spacer(Modifier.height(24.dp))
            HorizontalDivider()
            Spacer(Modifier.height(16.dp))

            BorrarMiCuenta(estado, modelo)
        }
    }
}

/**
 * Borrar la cuenta.
 *
 * Va al final y detras de un separador, lejos de "Cerrar sesion": son la accion
 * mas inocua y la mas destructiva del producto, y en una lista seguida se pulsan
 * por error. Ademas exige la contrasena, que es lo que de verdad las separa.
 *
 * **Google Play lo exige** para toda aplicacion que permita crear cuentas.
 */
@Composable
private fun BorrarMiCuenta(estado: EstadoDeLaApp, modelo: AppViewModel) {
    var abierto by rememberSaveable { mutableStateOf(false) }
    var contrasena by rememberSaveable { mutableStateOf("") }

    Text(
        "Borrar mi cuenta",
        style = MaterialTheme.typography.titleMedium,
        fontWeight = FontWeight.Bold,
        color = MaterialTheme.colorScheme.error
    )

    Spacer(Modifier.height(8.dp))

    val cuanto = estado.identidad?.let {
        "Se borrarán ${recuento(it.recetas, "receta", "recetas")} y " +
            "${recuento(it.fotos, "foto", "fotos")}. "
    } ?: ""

    Text(
        cuanto + "Las recetas que hayas compartido dejarán de verlas los demás. " +
            "No se puede deshacer y no hay periodo de gracia.",
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant
    )

    Spacer(Modifier.height(12.dp))

    if (!abierto) {
        OutlinedButton(
            onClick = { abierto = true },
            modifier = Modifier.fillMaxWidth()
        ) { Text("Borrar mi cuenta") }

        return
    }

    OutlinedTextField(
        value = contrasena,
        onValueChange = { contrasena = it },
        label = { Text("Tu contraseña") },
        singleLine = true,
        visualTransformation = PasswordVisualTransformation(),
        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
        modifier = Modifier.fillMaxWidth()
    )

    Spacer(Modifier.height(8.dp))

    Row(verticalAlignment = Alignment.CenterVertically) {
        ConfirmarAccion(
            texto = "Borrar mi cuenta",
            pregunta = "¿Seguro? Se borrarán tu cuenta, tus recetas y tus fotos.",
            alConfirmar = { modelo.borrarMiCuenta(contrasena) }
        )

        Spacer(Modifier.width(8.dp))

        TextButton(onClick = {
            abierto = false
            contrasena = ""
        }) { Text("Cancelar") }
    }
}

private fun recuento(cuantas: Int, singular: String, plural: String): String =
    if (cuantas == 1) "1 $singular" else "$cuantas $plural"

/**
 * Descargar mis datos (019). En la web es una descarga directa del
 * navegador; aquí no hay "carpeta de descargas" del mismo modo, así que se
 * ofrece compartir el `.zip` —guardar en Drive, mandarlo, abrirlo con
 * cualquier aplicación que entienda `.zip`— a través del selector del
 * sistema.
 */
@Composable
private fun DescargarMisDatos(estado: EstadoDeLaApp, modelo: AppViewModel) {
    Text("Descargar mis datos", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
    Spacer(Modifier.height(8.dp))
    Text(
        "Un archivo con todas tus recetas y tus fotos, tal como las subiste. " +
            "Lleva tu correo: guárdalo donde guardarías cualquier cosa personal.",
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant
    )

    Spacer(Modifier.height(12.dp))

    OutlinedButton(
        onClick = { modelo.descargarMisDatos() },
        enabled = !estado.descargandoDatos,
        modifier = Modifier.fillMaxWidth()
    ) { Text(if (estado.descargandoDatos) "Preparando el archivo…" else "Descargar mis datos") }
}

/**
 * Cambiar la contraseña con la sesión iniciada (023), sabiendo la actual.
 *
 * Inline, como en la web: es una sección más de Ajustes, no una pantalla
 * aparte. La 008 dejó este caso fuera del restablecimiento por correo a
 * propósito.
 */
@Composable
private fun CambiarContrasena(estado: EstadoDeLaApp, modelo: AppViewModel) {
    var actual by rememberSaveable { mutableStateOf("") }
    var nueva by rememberSaveable { mutableStateOf("") }

    Text("Cambiar mi contraseña", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
    Spacer(Modifier.height(8.dp))

    OutlinedTextField(
        value = actual,
        onValueChange = { actual = it },
        label = { Text("Contraseña actual") },
        singleLine = true,
        visualTransformation = PasswordVisualTransformation(),
        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
        modifier = Modifier.fillMaxWidth()
    )

    Spacer(Modifier.height(8.dp))

    OutlinedTextField(
        value = nueva,
        onValueChange = { nueva = it },
        label = { Text("Contraseña nueva") },
        singleLine = true,
        visualTransformation = PasswordVisualTransformation(),
        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
        modifier = Modifier.fillMaxWidth()
    )
    Text(
        "Al menos 12 caracteres.",
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant
    )

    Spacer(Modifier.height(8.dp))

    OutlinedButton(
        onClick = {
            modelo.cambiarContrasena(actual, nueva)
            actual = ""
            nueva = ""
        },
        enabled = !estado.cargando && actual.isNotBlank() && nueva.length >= 12,
        modifier = Modifier.fillMaxWidth()
    ) { Text(if (estado.cargando) "Cambiando…" else "Cambiar contraseña") }
}

/**
 * Cierra la sesión en todos los dispositivos, incluido este (035).
 *
 * Sin confirmación aparte, igual que "Cambiar mi contraseña": no borra nada,
 * el peor caso es tener que volver a iniciar sesión.
 */
@Composable
private fun CerrarTodasLasSesiones(modelo: AppViewModel) {
    Text("Cerrar todas las sesiones", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
    Spacer(Modifier.height(8.dp))
    Text(
        "Cierra la sesión en todos los dispositivos donde hayas iniciado sesión, " +
            "incluido este. Útil si crees que alguien más tiene acceso a tu cuenta.",
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant
    )

    Spacer(Modifier.height(12.dp))

    OutlinedButton(
        onClick = { modelo.cerrarTodasLasSesiones() },
        modifier = Modifier.fillMaxWidth()
    ) { Text("Cerrar todas las sesiones") }
}

/** Se envía con el correo de la cuenta, que pone el servidor, no este formulario (032). */
@Composable
private fun EnviarSugerencia(estado: EstadoDeLaApp, modelo: AppViewModel) {
    var texto by rememberSaveable { mutableStateOf("") }
    var tipo by rememberSaveable { mutableStateOf(TiposDeSugerencia.first().first) }

    Text("Enviar una sugerencia", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.Bold)
    Spacer(Modifier.height(8.dp))
    Text(
        "Se envía con tu correo, para poder responderte.",
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant
    )

    Spacer(Modifier.height(8.dp))

    Desplegable("Tipo", TiposDeSugerencia, tipo, Modifier.fillMaxWidth()) { tipo = it }

    Spacer(Modifier.height(8.dp))

    OutlinedTextField(
        value = texto,
        // 2000: debe coincidir con PeticionDeSugerencia.LongitudMaxima del servidor.
        onValueChange = { if (it.length <= 2000) texto = it },
        label = { Text("Tu sugerencia") },
        minLines = 3,
        modifier = Modifier.fillMaxWidth()
    )

    Spacer(Modifier.height(8.dp))

    OutlinedButton(
        onClick = {
            modelo.enviarSugerencia(texto, tipo)
            texto = ""
        },
        enabled = !estado.cargando && texto.isNotBlank(),
        modifier = Modifier.fillMaxWidth()
    ) { Text(if (estado.cargando) "Enviando…" else "Enviar sugerencia") }
}

/**
 * Los mismos valores que `TipoDeSugerencia` en el dominio del servidor. Salen del
 * formulario propio del gestor de sugerencias, no del contrato OpenAPI publicado
 * (ver la nota en `TipoDeSugerencia.cs`).
 */
private val TiposDeSugerencia = listOf(
    "Mejora" to "Mejora",
    "NuevaFuncionalidad" to "Nueva funcionalidad",
    "ReporteDeError" to "Reporte de error",
    "PreguntaDeSoporte" to "Pregunta de soporte",
    "OtraConsulta" to "Otra consulta"
)

/**
 * Escribe el `.zip` de "Descargar mis datos" (019) en un subdirectorio propio
 * del caché —el mismo que declara `file_paths.xml`, nada más— y abre el
 * selector de aplicaciones del sistema para compartirlo.
 *
 * No hay "carpeta de descargas" a la que apuntar como en un navegador de
 * escritorio: compartir es lo más parecido en Android a "aquí tienes tu
 * archivo, haz con él lo que quieras" —guardarlo en Drive, mandarlo, abrirlo
 * con un gestor de archivos—.
 */
private fun compartirDatosExportados(contexto: Context, bytes: ByteArray) {
    val directorio = File(contexto.cacheDir, "datos-exportados").apply { mkdirs() }
    val nombre = "recetas-${SimpleDateFormat("yyyy-MM-dd", Locale.getDefault()).format(Date())}.zip"
    val archivo = File(directorio, nombre)
    archivo.writeBytes(bytes)

    val uri = FileProvider.getUriForFile(contexto, "com.angelgf.recetas.fileprovider", archivo)

    val intent = Intent(Intent.ACTION_SEND).apply {
        type = "application/zip"
        putExtra(Intent.EXTRA_STREAM, uri)
        addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
    }

    contexto.startActivity(Intent.createChooser(intent, "Guardar o compartir tus datos"))
}
