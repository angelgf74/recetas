package com.angelgf.recetas.datos

import io.ktor.client.engine.mock.MockEngine
import io.ktor.client.engine.mock.respond
import io.ktor.client.engine.mock.toByteArray
import io.ktor.http.HttpHeaders
import io.ktor.http.HttpStatusCode
import io.ktor.http.headersOf
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * Tests de las dos cosas que el cliente hace y ninguna pantalla debe repetir: la
 * cabecera de autorización y el trato del 401.
 */
class ClienteDeApiTests {

    private val jsonHeaders = headersOf(HttpHeaders.ContentType, "application/json")

    private fun cliente(
        sesion: AlmacenDeSesion,
        responder: (io.ktor.client.request.HttpRequestData) -> io.ktor.client.engine.mock.MockRequestHandleScope.() -> Unit = { {} },
        motor: MockEngine
    ) = ClienteDeApi("https://api.test/", sesion, motor)

    // ------------------------------------------------------------- Cabecera

    @Test
    fun `pone la cabecera de autorizacion cuando hay sesion`() = runTest {
        var cabecera: String? = null

        val motor = MockEngine { peticion ->
            cabecera = peticion.headers[HttpHeaders.Authorization]
            respond("[]", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("un-token"), motor)
        api.misRecetas()

        assertEquals("Bearer un-token", cabecera)
    }

    @Test
    fun `no pone cabecera cuando no hay sesion`() = runTest {
        var cabecera: String? = "sin tocar"

        val motor = MockEngine { peticion ->
            cabecera = peticion.headers[HttpHeaders.Authorization]
            respond("[]", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria(null), motor)
        api.misRecetas()

        assertNull(cabecera)
    }

    // ------------------------------------------------------------------ 401

    @Test
    fun `un 401 devuelve sesion caducada y borra el token`() = runTest {
        val sesion = SesionEnMemoria("un-token")
        val motor = MockEngine { respond("", HttpStatusCode.Unauthorized) }

        val api = ClienteDeApi("https://api.test/", sesion, motor)
        val resultado = api.misRecetas()

        assertTrue(resultado is Resultado.SesionCaducada)

        // Se borra aquí mismo: dejar una sesión muerta en el dispositivo solo
        // sirve para volver a fallar en la siguiente pantalla.
        assertNull(sesion.leer())
    }

    /**
     * El inicio de sesión es el único sitio donde un 401 no es "sesión caducada":
     * es "esas credenciales no valen". Confundirlos daría un mensaje absurdo a
     * quien acaba de teclear mal la contraseña.
     */
    @Test
    fun `un 401 al iniciar sesion habla de credenciales`() = runTest {
        val motor = MockEngine { respond("", HttpStatusCode.Unauthorized) }
        val api = ClienteDeApi("https://api.test/", SesionEnMemoria(null), motor)

        val resultado = api.iniciarSesion("alguien@ejemplo.com", "mal")

        assertTrue(resultado is Resultado.Fallo)
        assertEquals("Correo o contraseña incorrectos.", (resultado as Resultado.Fallo).mensaje)
    }

    // --------------------------------------------------------------- Sesión

    @Test
    fun `iniciar sesion guarda el token`() = runTest {
        val sesion = SesionEnMemoria(null)
        val motor = MockEngine {
            respond("""{"token":"nuevo-token"}""", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", sesion, motor)
        api.iniciarSesion("alguien@ejemplo.com", "una-contrasena-larga")

        assertEquals("nuevo-token", sesion.leer())
        assertTrue(api.haySesion())
    }

    @Test
    fun `cerrar sesion borra el token`() {
        val sesion = SesionEnMemoria("un-token")
        val api = ClienteDeApi("https://api.test/", sesion, MockEngine { respond("") })

        api.cerrarSesion()

        assertNull(sesion.leer())
        assertFalse(api.haySesion())
    }

    // --------------------------------------------------------------- Errores

    @Test
    fun `se prefiere el mensaje que manda la API`() = runTest {
        val motor = MockEngine {
            respond(
                """{"mensaje":"No se ha encontrado esa receta."}""",
                HttpStatusCode.NotFound,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.receta("cualquiera")

        assertEquals("No se ha encontrado esa receta.", (resultado as Resultado.Fallo).mensaje)
    }

    @Test
    fun `sin mensaje del servidor se cae a un texto por codigo`() = runTest {
        val motor = MockEngine { respond("", HttpStatusCode.TooManyRequests) }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.receta("cualquiera")

        assertEquals("Demasiados intentos. Espera unos minutos.", (resultado as Resultado.Fallo).mensaje)
    }

    /** Sin red no puede quedarse la pantalla en blanco. */
    @Test
    fun `un fallo de red se traduce a un mensaje entendible`() = runTest {
        val motor = MockEngine { throw java.io.IOException("sin red") }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.misRecetas()

        assertTrue(resultado is Resultado.Fallo)
        assertTrue((resultado as Resultado.Fallo).mensaje.contains("conexión"))
    }

    // -------------------------------------------------------------- Contrato

    /**
     * La API puede añadir campos en una versión nueva, y una aplicación ya
     * instalada tiene que seguir funcionando. Es el problema que no tiene la web,
     * que se descarga entera en cada visita.
     */
    @Test
    fun `un campo desconocido en la respuesta no rompe nada`() = runTest {
        val motor = MockEngine {
            respond(
                """[{"id":"1","nombre":"Tortilla","tipoDePlato":"PlatoPrincipal",
                    "visibilidad":"Privada","esMia":true,"campoDelFuturo":42}]""",
                HttpStatusCode.OK,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.misRecetas()

        assertTrue(resultado is Resultado.Correcto)
        assertEquals("Tortilla", (resultado as Resultado.Correcto).valor.single().nombre)
    }

    @Test
    fun `la busqueda repite el parametro de ingrediente`() = runTest {
        var consulta = ""

        val motor = MockEngine { peticion ->
            consulta = peticion.url.encodedQuery
            respond("""{"resultados":[],"hayMas":false}""", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        api.buscar("tortilla", listOf("patata", "huevo"))

        // Repetido, no separado por comas: es como lo espera la API (feature 006).
        assertTrue(consulta, consulta.contains("ingrediente=patata"))
        assertTrue(consulta, consulta.contains("ingrediente=huevo"))
    }

    @Test
    fun `la busqueda manda el tipo y repite la etiqueta`() = runTest {
        var consulta = ""

        val motor = MockEngine { peticion ->
            consulta = peticion.url.encodedQuery
            respond("""{"resultados":[],"hayMas":false}""", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        api.buscar("", emptyList(), "Postre", listOf("rapido", "sin-gluten"))

        assertTrue(consulta, consulta.contains("tipo=Postre"))
        assertTrue(consulta, consulta.contains("etiqueta=rapido"))
        assertTrue(consulta, consulta.contains("etiqueta=sin-gluten"))
    }

    // ------------------------------------------------------------ Favoritos

    @Test
    fun `marcar favorita llama al PUT del favorito`() = runTest {
        var metodo = ""
        var ruta = ""

        val motor = MockEngine { peticion ->
            metodo = peticion.method.value
            ruta = peticion.url.encodedPath
            respond("", HttpStatusCode.NoContent)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.marcarFavorita("abc")

        assertTrue(resultado is Resultado.Correcto)
        assertEquals("PUT", metodo)
        assertTrue(ruta, ruta.endsWith("/recetas/abc/favorito"))
    }

    @Test
    fun `desmarcar favorita llama al DELETE del favorito`() = runTest {
        var metodo = ""

        val motor = MockEngine { peticion ->
            metodo = peticion.method.value
            respond("", HttpStatusCode.NoContent)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        api.desmarcarFavorita("abc")

        assertEquals("DELETE", metodo)
    }

    @Test
    fun `misFavoritas pide el listado de favoritas`() = runTest {
        var ruta = ""

        val motor = MockEngine { peticion ->
            ruta = peticion.url.encodedPath
            respond("[]", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.misFavoritas()

        assertTrue(resultado is Resultado.Correcto)
        assertTrue(ruta, ruta.endsWith("/recetas/favoritas"))
    }

    // --------------------------------------------------------------- Portada

    @Test
    fun `elegir portada llama al PUT de la foto`() = runTest {
        var metodo = ""
        var ruta = ""

        val motor = MockEngine { peticion ->
            metodo = peticion.method.value
            ruta = peticion.url.encodedPath
            respond("", HttpStatusCode.NoContent)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.elegirPortada("receta1", "foto1")

        assertTrue(resultado is Resultado.Correcto)
        assertEquals("PUT", metodo)
        assertTrue(ruta, ruta.endsWith("/recetas/receta1/fotos/foto1/portada"))
    }

    // ---------------------------------------------------------- Contraseña

    @Test
    fun `cambiar contrasena manda las dos contrasenas`() = runTest {
        var cuerpo = ""

        val motor = MockEngine { peticion ->
            cuerpo = String(peticion.body.toByteArray())
            respond("""{"mensaje":"Contraseña cambiada."}""", HttpStatusCode.OK, jsonHeaders)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.cambiarContrasena("actual12345678", "nueva123456789")

        assertTrue(resultado is Resultado.Correcto)
        assertTrue(cuerpo, cuerpo.contains("actual12345678"))
        assertTrue(cuerpo, cuerpo.contains("nueva123456789"))
    }

    /**
     * Un 401 aquí significa "la contraseña actual no es correcta", no "sesión
     * caducada": a diferencia de cualquier otro endpoint, quien pregunta ya tiene
     * un token válido. Confundirlos borraría la sesión de quien solo se equivocó
     * al escribir su contraseña.
     */
    @Test
    fun `un 401 al cambiar la contrasena no cierra la sesion`() = runTest {
        val sesion = SesionEnMemoria("un-token")
        val motor = MockEngine {
            respond(
                """{"mensaje":"La contraseña no es correcta."}""",
                HttpStatusCode.Unauthorized,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", sesion, motor)
        val resultado = api.cambiarContrasena("mal", "nueva123456789")

        assertTrue(resultado is Resultado.Fallo)
        assertEquals("La contraseña no es correcta.", (resultado as Resultado.Fallo).mensaje)
        assertEquals("un-token", sesion.leer())
    }

    // ------------------------------------------------------- Sugerencias

    @Test
    fun `enviar sugerencia manda el texto y ninguna otra cosa`() = runTest {
        var cuerpo = ""
        var ruta = ""

        val motor = MockEngine { peticion ->
            ruta = peticion.url.encodedPath
            cuerpo = String(peticion.body.toByteArray())
            respond("", HttpStatusCode.NoContent)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.enviarSugerencia("Sería genial poder ordenar el recetario.")

        assertTrue(resultado is Resultado.Correcto)
        assertTrue(ruta, ruta.endsWith("/sugerencias"))
        assertTrue(cuerpo, cuerpo.contains("Sería genial poder ordenar el recetario."))

        // El cliente no manda ningún correo: lo pone el servidor a partir de la
        // sesión, nunca del cuerpo de la petición.
        assertFalse(cuerpo, cuerpo.contains("email") || cuerpo.contains("correo"))
    }

    @Test
    fun `un fallo del gestor de sugerencias se traduce en un mensaje`() = runTest {
        val motor = MockEngine {
            respond(
                """{"mensaje":"No se ha podido enviar la sugerencia. Inténtalo de nuevo en unos minutos."}""",
                HttpStatusCode.BadGateway,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.enviarSugerencia("Otra idea.")

        assertTrue(resultado is Resultado.Fallo)
        assertEquals(
            "No se ha podido enviar la sugerencia. Inténtalo de nuevo en unos minutos.",
            (resultado as Resultado.Fallo).mensaje
        )
    }

    // ------------------------------------------------- Cerrar sesiones (035)

    @Test
    fun `cerrar todas las sesiones manda una peticion sin cuerpo a la ruta correcta`() = runTest {
        var ruta = ""
        var metodo = ""

        val motor = MockEngine { peticion ->
            ruta = peticion.url.encodedPath
            metodo = peticion.method.value
            respond("", HttpStatusCode.NoContent)
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.cerrarTodasLasSesiones()

        assertTrue(resultado is Resultado.Correcto)
        assertTrue(ruta, ruta.endsWith("/yo/sesiones/cerrar"))
        assertEquals("POST", metodo)
    }

    // ------------------------------------------- Importar desde foto (041/044)

    @Test
    fun `importar desde foto manda los bytes a la ruta correcta`() = runTest {
        var ruta = ""
        var cuerpo = ByteArray(0)

        val motor = MockEngine { peticion ->
            ruta = peticion.url.encodedPath
            cuerpo = peticion.body.toByteArray()
            respond(
                """{"nombre":"Fabada","elaboracion":"Cocer.","ingredientes":[]}""",
                HttpStatusCode.OK,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val enviados = byteArrayOf(1, 2, 3)
        val resultado = api.importarDesdeFoto(enviados)

        assertTrue(resultado is Resultado.Correcto)
        assertTrue(ruta, ruta.endsWith("/recetas/importaciones/foto"))
        assertTrue(cuerpo.contentEquals(enviados))
    }

    /**
     * El servidor no manda `origen` cuando la importación viene de una foto:
     * no hay ninguna URL de la que salga. Si el campo dejara de ser nulable
     * en el contrato, esto revienta con una excepción de deserialización en
     * vez de devolver un resultado.
     */
    @Test
    fun `importar desde foto sin origen en la respuesta no revienta`() = runTest {
        val motor = MockEngine {
            respond(
                """{"nombre":"Fabada","elaboracion":"Cocer.","ingredientes":[]}""",
                HttpStatusCode.OK,
                jsonHeaders
            )
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val resultado = api.importarDesdeFoto(byteArrayOf(1))

        assertTrue(resultado is Resultado.Correcto)
        assertNull((resultado as Resultado.Correcto).valor.origen)
    }

    // ----------------------------------------------------------- Foto mediana

    /** El tamaño de la portada de la ficha (050 en la API, 052 aquí). */
    @Test
    fun `la foto mediana se pide a su ruta y llega en bytes`() = runTest {
        var ruta: String? = null

        val motor = MockEngine { peticion ->
            ruta = peticion.url.encodedPath
            respond(byteArrayOf(1, 2, 3), HttpStatusCode.OK, headersOf(HttpHeaders.ContentType, "image/jpeg"))
        }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)
        val bytes = api.mediana("r1", "f1")

        assertEquals("/recetas/r1/fotos/f1/mediana", ruta)
        assertTrue(byteArrayOf(1, 2, 3).contentEquals(bytes))
    }

    /** Una foto que no llega deja un hueco; no debe tumbar la ficha. */
    @Test
    fun `una foto mediana que no existe devuelve null`() = runTest {
        val motor = MockEngine { respond("", HttpStatusCode.NotFound) }

        val api = ClienteDeApi("https://api.test/", SesionEnMemoria("t"), motor)

        assertNull(api.mediana("r1", "f1"))
    }
}
