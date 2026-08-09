package com.angelgf.recetas.datos

import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import kotlinx.serialization.decodeFromString
import kotlinx.serialization.encodeToString
import java.io.File

/** El recetario guardado, con cuándo se guardó (031). */
@Serializable
data class CacheDeRecetario(val guardadoEl: Long, val recetas: List<ResumenDeReceta>)

/** Una receta guardada, con cuándo se guardó (031). */
@Serializable
data class CacheDeReceta(val guardadoEl: Long, val receta: RespuestaDeReceta)

/**
 * Lo último visto, guardado para poder enseñarlo sin red (031).
 *
 * Solo entra en juego como **repliegue tras un fallo** de `ClienteDeApi`: la
 * aplicación pide red siempre primero, y esto solo se lee si esa petición ya ha
 * fallado. No es un modo aparte ni una preferencia.
 */
interface AlmacenLocal {
    fun guardarRecetario(recetas: List<ResumenDeReceta>)
    fun leerRecetario(): CacheDeRecetario?

    fun guardarReceta(receta: RespuestaDeReceta)
    fun leerReceta(id: String): CacheDeReceta?

    fun guardarMiniatura(recetaId: String, fotoId: String, bytes: ByteArray)
    fun leerMiniatura(recetaId: String, fotoId: String): ByteArray?

    /** Cerrar sesión y borrar la cuenta pasan por aquí: sin esto, la caché de un
     * usuario se vería sin red al entrar otro en el mismo dispositivo. */
    fun limpiar()
}

/**
 * Guarda en disco, bajo el directorio que se le indique.
 *
 * Recibe un [File], no un `Context`: así se puede probar con un directorio
 * temporal normal de JVM, sin Robolectric, que este proyecto no tiene instalado.
 * `MainActivity` la construye sobre `filesDir`, privado de la aplicación.
 */
class CacheEnDisco(private val directorio: File) : AlmacenLocal {

    private val json = Json { ignoreUnknownKeys = true }

    override fun guardarRecetario(recetas: List<ResumenDeReceta>) {
        escribir(archivoDelRecetario(), CacheDeRecetario(System.currentTimeMillis(), recetas))
    }

    override fun leerRecetario(): CacheDeRecetario? = leer(archivoDelRecetario())

    override fun guardarReceta(receta: RespuestaDeReceta) {
        escribir(archivoDeLaReceta(receta.id), CacheDeReceta(System.currentTimeMillis(), receta))
    }

    override fun leerReceta(id: String): CacheDeReceta? = leer(archivoDeLaReceta(id))

    override fun guardarMiniatura(recetaId: String, fotoId: String, bytes: ByteArray) {
        runCatching {
            val archivo = archivoDeLaMiniatura(recetaId, fotoId)
            archivo.parentFile?.mkdirs()
            archivo.writeBytes(bytes)
        }
    }

    override fun leerMiniatura(recetaId: String, fotoId: String): ByteArray? =
        runCatching {
            archivoDeLaMiniatura(recetaId, fotoId).takeIf { it.exists() }?.readBytes()
        }.getOrNull()

    override fun limpiar() {
        runCatching { directorio.deleteRecursively() }
    }

    private inline fun <reified T> escribir(archivo: File, contenido: T) {
        // Un fallo al guardar (disco lleno, sin permiso…) no debe tumbar la
        // pantalla que sí ha conseguido traer los datos por red: solo significa
        // que esta vez no habrá repliegue si la próxima falla.
        runCatching {
            archivo.parentFile?.mkdirs()
            archivo.writeText(json.encodeToString(contenido), Charsets.UTF_8)
        }
    }

    private inline fun <reified T> leer(archivo: File): T? =
        runCatching {
            archivo.takeIf { it.exists() }?.readText(Charsets.UTF_8)?.let { json.decodeFromString<T>(it) }
        }.getOrNull()

    private fun archivoDelRecetario() = File(directorio, "recetario.json")

    private fun archivoDeLaReceta(id: String) = File(directorio, "recetas/$id.json")

    private fun archivoDeLaMiniatura(recetaId: String, fotoId: String) =
        File(directorio, "miniaturas/${recetaId}_$fotoId.bin")
}

/** Sin nada guardado nunca: para tests y para las vistas previas de Compose. */
class CacheEnMemoria : AlmacenLocal {
    private var recetario: CacheDeRecetario? = null
    private val recetas = mutableMapOf<String, CacheDeReceta>()
    private val miniaturas = mutableMapOf<String, ByteArray>()

    override fun guardarRecetario(recetas: List<ResumenDeReceta>) {
        recetario = CacheDeRecetario(System.currentTimeMillis(), recetas)
    }

    override fun leerRecetario(): CacheDeRecetario? = recetario

    override fun guardarReceta(receta: RespuestaDeReceta) {
        recetas[receta.id] = CacheDeReceta(System.currentTimeMillis(), receta)
    }

    override fun leerReceta(id: String): CacheDeReceta? = recetas[id]

    override fun guardarMiniatura(recetaId: String, fotoId: String, bytes: ByteArray) {
        miniaturas["$recetaId:$fotoId"] = bytes
    }

    override fun leerMiniatura(recetaId: String, fotoId: String): ByteArray? =
        miniaturas["$recetaId:$fotoId"]

    override fun limpiar() {
        recetario = null
        recetas.clear()
        miniaturas.clear()
    }
}
