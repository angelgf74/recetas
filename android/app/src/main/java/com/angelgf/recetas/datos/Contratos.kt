package com.angelgf.recetas.datos

import kotlinx.serialization.Serializable

/**
 * Espejo de `Recetas.Contratos`, escrito a mano.
 *
 * No hay forma de compartir tipos entre C# y Kotlin sin generar código, y generar
 * código exigiría un paso más en la construcción para ahorrar cuatro clases de
 * datos. El precio es que estos tipos y los de la API pueden separarse.
 *
 * Si se separan, **se arregla esto**, no la API: `tech-stack.md` dice que el
 * contrato es uno solo para todas las superficies y que no hay endpoints a medida
 * de un cliente.
 *
 * Todo campo que la API pueda no mandar lleva valor por omisión: así una versión
 * nueva del servidor que añada campos no rompe una aplicación ya instalada, que es
 * el problema que no tiene la web —siempre se descarga entera— y sí tiene Android.
 */

@Serializable
data class PeticionDeInicioDeSesion(val correo: String, val contrasena: String)

@Serializable
data class RespuestaDeInicioDeSesion(val token: String, val caduca: String? = null)

@Serializable
data class RespuestaDeIdentidad(
    val id: String,
    val correo: String,

    /** Cuantas recetas y fotos tiene. La pantalla de baja dice con esto que se pierde. */
    val recetas: Int = 0,
    val fotos: Int = 0
)

@Serializable
data class ResumenDeReceta(
    val id: String,
    val nombre: String,
    val tipoDePlato: String,
    val visibilidad: String,
    val esMia: Boolean = true,
    val fotoDePortadaId: String? = null,
    // "Lo que tienes" (038): null si esa búsqueda no se ha usado, nunca cuando
    // la respuesta es 0 -"no falta nada" es un resultado válido y distinto de
    // "no se ha preguntado".
    val ingredientesQueFaltan: Int? = null,
    val ingredientesTotales: Int? = null,

    /** Minutos que lleva prepararla, o `null` si no lo dice (039). */
    val tiempoDePreparacion: Int? = null
)

@Serializable
data class LineaDeIngredienteRespuesta(
    val nombre: String,
    val cantidad: Double? = null,
    val unidad: String
)

@Serializable
data class FotoRespuesta(
    val id: String,
    val tipo: String,
    val tamanoEnBytes: Long = 0,

    /** Si es la que representa a la receta en el recetario, la búsqueda y los favoritos (025). */
    val esPortada: Boolean = false
)

@Serializable
data class RespuestaDeReceta(
    val id: String,
    val nombre: String,
    val tipoDePlato: String,
    val elaboracion: String,
    val visibilidad: String,
    val ingredientes: List<LineaDeIngredienteRespuesta> = emptyList(),
    val fotos: List<FotoRespuesta> = emptyList(),
    val esMia: Boolean = true,
    val raciones: Int? = null,
    val racionesMostradas: Int? = null,

    /** Minutos que lleva prepararla, o `null` si no lo dice (039). */
    val tiempoDePreparacion: Int? = null,

    /**
     * Si quien pregunta puede retirar esta receta de la parte publica sin ser su
     * autor: solo el responsable del servicio. Lo decide el servidor, porque
     * quien modera es configuracion suya y esta aplicacion no la conoce.
     */
    val puedoRetirarla: Boolean = false,

    /** Si quien pregunta tiene esta receta en sus favoritos (021). Dato de quien mira, no de la receta. */
    val esFavorita: Boolean = false,

    /** Palabras libres de la receta (024), ya normalizadas por el servidor. */
    val etiquetas: List<String> = emptyList()
)

@Serializable
data class RespuestaDeBusqueda(
    val resultados: List<ResumenDeReceta> = emptyList(),
    val hayMas: Boolean = false
)

@Serializable
data class RespuestaDeError(val mensaje: String? = null)

// ------------------------------------------------------------- Escritura

@Serializable
data class LineaDeIngredientePeticion(
    val nombre: String,
    val cantidad: Double? = null,
    val unidad: String
)

@Serializable
data class PeticionDeReceta(
    val nombre: String,
    val tipoDePlato: String,
    val elaboracion: String,
    val ingredientes: List<LineaDeIngredientePeticion>,
    val raciones: Int? = null,

    /** Palabras libres (024), complemento de `tipoDePlato`, no obligatorio. */
    val etiquetas: List<String> = emptyList(),

    /** Minutos que lleva prepararla, opcional (039). */
    val tiempoDePreparacion: Int? = null
)

@Serializable
data class PeticionDeImportacion(val direccion: String)

@Suppress("ArrayInDataClass")
@Serializable
data class RespuestaDeImportacion(
    val nombre: String,
    val elaboracion: String,
    val raciones: Int? = null,
    val ingredientes: List<LineaDeIngredientePeticion> = emptyList(),

    /**
     * `null` cuando la importación viene de una foto (041/044): no hay
     * ninguna URL de la que salga la receta.
     */
    val origen: String? = null,

    /**
     * La foto de la receta, ya descargada y sin metadatos por el servidor (027), o
     * `null` si la página no declaraba ninguna o no se pudo traer. Se sube con
     * `subirFoto` justo después de crear la receta desde este borrador.
     */
    val imagen: ByteArray? = null
)

@Serializable
data class PeticionDeSolicitudDeRegistro(val correo: String)

@Serializable
data class PeticionDeCompletarRegistro(val token: String, val contrasena: String)

@Serializable
data class PeticionDeSolicitudDeContrasena(val correo: String)

@Serializable
data class PeticionDeRestablecerContrasena(val token: String, val contrasena: String)

/**
 * Denuncia de una receta publica ajena.
 *
 * El motivo viaja como texto y no como numero, igual que el tipo de plato: asi
 * el contrato no depende del orden del enumerado del servidor.
 */
@Serializable
data class PeticionDeDenuncia(val motivo: String, val comentario: String? = null)

@Serializable
data class PeticionDeBaja(val contrasena: String)

/** Cambiar la contraseña con la sesión iniciada, sabiendo la actual (023). */
@Serializable
data class PeticionDeCambioDeContrasena(val contrasenaActual: String, val contrasenaNueva: String)

/** Enviar una sugerencia al gestor externo (032). El correo lo pone el servidor. */
@Serializable
data class PeticionDeSugerencia(val texto: String, val tipo: String? = null)
