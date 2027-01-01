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
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * La portada de la ficha y el filtro del recetario (052), y «atrás» y la
 * búsqueda (053).
 *
 * Los de la 052 van sin sesión a propósito: así el modelo no pide el recetario
 * al crearse. Los de la 053 navegan, y navegar lanza en `viewModelScope`: por
 * eso ponen un hilo principal de pruebas.
 */
@OptIn(ExperimentalCoroutinesApi::class)
class AppViewModelTests {

    @After
    fun quitarHiloPrincipal() = Dispatchers.resetMain()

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

    // ------------------------------------------------------ Atrás y búsqueda

    private val deJson = headersOf(HttpHeaders.ContentType, "application/json")

    /** Nombre y `desde` de cada búsqueda que llega al servidor, en orden. */
    private val busquedas = mutableListOf<Pair<String?, String?>>()

    private val resumen =
        """{"id":"r1","nombre":"Tortilla","tipoDePlato":"PlatoPrincipal","visibilidad":"Publica"}"""

    private val receta =
        """{"id":"r1","nombre":"Tortilla","tipoDePlato":"PlatoPrincipal","elaboracion":"Batir.","visibilidad":"Publica"}"""

    /** Un modelo con sesión y un servidor que contesta a todo lo que la navegación pide. */
    private suspend fun conSesion(): AppViewModel {
        Dispatchers.setMain(UnconfinedTestDispatcher())

        val motor = MockEngine { peticion ->
            when (peticion.url.encodedPath) {
                "/recetas/busqueda" -> {
                    busquedas += peticion.url.parameters["nombre"] to peticion.url.parameters["desde"]
                    respond("""{"resultados":[$resumen],"hayMas":true}""", HttpStatusCode.OK, deJson)
                }
                "/recetas", "/recetas/favoritas" -> respond("[]", HttpStatusCode.OK, deJson)
                else -> respond(receta, HttpStatusCode.OK, deJson)
            }
        }

        return AppViewModel(ClienteDeApi("https://api.test/", SesionEnMemoria("token"), motor), CacheEnMemoria())
            .also { it.enReposo() }
    }

    private suspend fun AppViewModel.enReposo() = estado.first { !it.cargando }

    private suspend fun AppViewModel.buscarYEsperar(cuantos: Int, cargarMas: Boolean = false) {
        buscar(cargarMas)
        estado.first { it.resultados?.size == cuantos }
    }

    @Test
    fun `una receta abierta desde el recetario vuelve al recetario`() = runTest {
        val modelo = conSesion()

        modelo.abrirReceta("r1")
        modelo.atras()

        assertEquals(Pantalla.Recetario, modelo.estado.value.pantalla)
    }

    @Test
    fun `una receta abierta desde la busqueda vuelve a la busqueda como estaba`() = runTest {
        val modelo = conSesion()
        modelo.irABuscar()
        modelo.cambiarCriterios(CriteriosDeBusqueda(nombre = "tor", tipo = "PlatoPrincipal"))
        modelo.buscarYEsperar(1)

        modelo.abrirReceta("r1")
        modelo.enReposo()
        modelo.atras()

        val estado = modelo.estado.value
        assertEquals(Pantalla.Busqueda, estado.pantalla)
        assertEquals(CriteriosDeBusqueda(nombre = "tor", tipo = "PlatoPrincipal"), estado.criterios)
        assertEquals(listOf("r1"), estado.resultados?.map { it.id })
        assertTrue(estado.hayMasResultados)
        // Volver no busca otra vez: enseña lo que ya había.
        assertEquals(1, busquedas.size)
    }

    @Test
    fun `una receta abierta desde favoritas vuelve a favoritas`() = runTest {
        val modelo = conSesion()
        modelo.irAFavoritas()

        modelo.abrirReceta("r1")
        modelo.atras()

        assertEquals(Pantalla.Favoritas, modelo.estado.value.pantalla)
    }

    /** Cambiar raciones vuelve a abrir la receta desde la propia ficha. */
    @Test
    fun `cambiar las raciones no cambia adonde se vuelve`() = runTest {
        val modelo = conSesion()
        modelo.irAFavoritas()
        modelo.abrirReceta("r1")

        modelo.ajustarRaciones(6)
        modelo.atras()

        assertEquals(Pantalla.Favoritas, modelo.estado.value.pantalla)
    }

    @Test
    fun `con el visor abierto atras solo cierra el visor`() = runTest {
        val modelo = conSesion()
        modelo.abrirReceta("r1")
        modelo.abrirFoto(0)

        modelo.atras()

        assertEquals(Pantalla.Ficha("r1"), modelo.estado.value.pantalla)
        assertNull(modelo.estado.value.fotoAbierta)
    }

    @Test
    fun `dejar de editar vuelve a la ficha y de ahi a donde se abrio`() = runTest {
        val modelo = conSesion()
        modelo.irAFavoritas()
        modelo.abrirReceta("r1")
        modelo.irAEditarReceta(modelo.estado.first { it.receta != null }.receta!!)

        modelo.atras()
        assertEquals(Pantalla.Ficha("r1"), modelo.estado.value.pantalla)

        modelo.atras()
        assertEquals(Pantalla.Favoritas, modelo.estado.value.pantalla)
    }

    /** Guardar una receta nueva la abre desde el formulario, no desde un listado. */
    @Test
    fun `una receta nueva no hereda el origen de otra que se abrio antes`() = runTest {
        val modelo = conSesion()
        modelo.irAFavoritas()
        modelo.abrirReceta("r1")
        modelo.atras()
        modelo.atras()
        assertEquals(Pantalla.Recetario, modelo.estado.value.pantalla)

        modelo.irACrearReceta()
        modelo.abrirReceta("r1")
        modelo.atras()

        assertEquals(Pantalla.Recetario, modelo.estado.value.pantalla)
    }

    @Test
    fun `en el recetario atras no cambia nada`() = runTest {
        val modelo = conSesion()
        val antes = modelo.estado.value

        modelo.atras()

        assertEquals(antes, modelo.estado.value)
    }

    @Test
    fun `entrar a buscar desde el recetario empieza en limpio`() = runTest {
        val modelo = conSesion()
        modelo.irABuscar()
        modelo.cambiarCriterios(CriteriosDeBusqueda(nombre = "tor"))
        modelo.buscarYEsperar(1)
        modelo.atras()

        modelo.irABuscar()

        val estado = modelo.estado.value
        assertEquals(Pantalla.Busqueda, estado.pantalla)
        assertEquals(CriteriosDeBusqueda(), estado.criterios)
        assertNull(estado.resultados)
        assertEquals(false, estado.hayMasResultados)
    }

    /** Cambiar un campo sin volver a buscar no puede mezclar dos búsquedas en una lista. */
    @Test
    fun `cargar mas pide la pagina siguiente de la busqueda que se hizo`() = runTest {
        val modelo = conSesion()
        modelo.irABuscar()
        modelo.cambiarCriterios(CriteriosDeBusqueda(nombre = "tor"))
        modelo.buscarYEsperar(1)

        modelo.cambiarCriterios(CriteriosDeBusqueda(nombre = "otra cosa"))
        modelo.buscarYEsperar(2, cargarMas = true)

        // La primera página va sin `desde`; la segunda, desde el resultado que ya hay.
        assertEquals(listOf<Pair<String?, String?>>("tor" to null, "tor" to "1"), busquedas)
        // Lo escrito después sigue en el formulario: solo no se ha buscado.
        assertEquals("otra cosa", modelo.estado.value.criterios.nombre)
    }
}
