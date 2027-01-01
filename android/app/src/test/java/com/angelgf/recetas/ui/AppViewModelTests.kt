package com.angelgf.recetas.ui

import com.angelgf.recetas.datos.AlmacenLocal
import com.angelgf.recetas.datos.CacheEnMemoria
import com.angelgf.recetas.datos.ClienteDeApi
import com.angelgf.recetas.datos.SesionEnMemoria
import io.ktor.client.engine.mock.MockEngine
import io.ktor.client.engine.mock.respond
import io.ktor.http.HttpHeaders
import io.ktor.http.HttpStatusCode
import io.ktor.http.headersOf
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * La portada de la ficha y el filtro del recetario (052).
 *
 * Sin sesión a propósito: así el modelo no pide el recetario al crearse y el
 * test no necesita un hilo principal de Android.
 */
class AppViewModelTests {

    private val deImagen = headersOf(HttpHeaders.ContentType, "image/jpeg")

    private fun modelo(motor: MockEngine, cache: AlmacenLocal = CacheEnMemoria()) =
        AppViewModel(ClienteDeApi("https://api.test/", SesionEnMemoria(null), motor), cache)

    // --------------------------------------------------------------- Portada

    @Test
    fun `la portada es la foto mediana cuando llega`() = runTest {
        val pedidas = mutableListOf<String>()

        val motor = MockEngine { peticion ->
            pedidas += peticion.url.encodedPath
            respond(byteArrayOf(1, 2, 3), HttpStatusCode.OK, deImagen)
        }

        val bytes = modelo(motor).portada("r1", "f1")

        assertTrue(byteArrayOf(1, 2, 3).contentEquals(bytes))
        assertEquals(listOf("/recetas/r1/fotos/f1/mediana"), pedidas)
    }

    /** Un servidor anterior a la 050, o una mediana que no se ha podido generar. */
    @Test
    fun `si la mediana no llega la portada es la miniatura`() = runTest {
        val motor = MockEngine { peticion ->
            if (peticion.url.encodedPath.endsWith("/mediana")) {
                respond("", HttpStatusCode.NotFound)
            } else {
                respond(byteArrayOf(9), HttpStatusCode.OK, deImagen)
            }
        }

        val bytes = modelo(motor).portada("r1", "f1")

        assertTrue(byteArrayOf(9).contentEquals(bytes))
    }

    /** La 031 guarda miniaturas, no medianas: sin red, la portada sale de ahí. */
    @Test
    fun `sin red la portada sale de la miniatura guardada`() = runTest {
        val motor = MockEngine { throw java.io.IOException("sin red") }
        val cache = CacheEnMemoria().apply { guardarMiniatura("r1", "f1", byteArrayOf(7)) }

        val bytes = modelo(motor, cache).portada("r1", "f1")

        assertTrue(byteArrayOf(7).contentEquals(bytes))
    }

    @Test
    fun `sin red y sin nada guardado no hay portada`() = runTest {
        val motor = MockEngine { throw java.io.IOException("sin red") }

        assertNull(modelo(motor).portada("r1", "f1"))
    }

    /**
     * Si la mediana se guardara en el sitio de la miniatura, los listados sin
     * conexión cargarían un archivo tres veces más ancho del que necesitan, y la
     * copia en disco crecería sin que la 031 lo hubiera decidido.
     */
    @Test
    fun `la mediana no se guarda en la copia sin conexion`() = runTest {
        val motor = MockEngine { respond(byteArrayOf(1, 2, 3), HttpStatusCode.OK, deImagen) }
        val cache = CacheEnMemoria()

        modelo(motor, cache).portada("r1", "f1")

        assertNull(cache.leerMiniatura("r1", "f1"))
    }

    // ---------------------------------------------------------------- Filtro

    @Test
    fun `el recetario empieza sin filtro`() {
        val motor = MockEngine { respond("[]", HttpStatusCode.OK) }

        assertNull(modelo(motor).estado.value.tipoDelRecetario)
    }

    @Test
    fun `filtrar el recetario recuerda el tipo y Todas lo quita`() {
        val motor = MockEngine { respond("[]", HttpStatusCode.OK) }
        val modelo = modelo(motor)

        modelo.filtrarRecetario("Postre")
        assertEquals("Postre", modelo.estado.value.tipoDelRecetario)

        modelo.filtrarRecetario(null)
        assertNull(modelo.estado.value.tipoDelRecetario)
    }
}
