package com.angelgf.recetas.datos

import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import java.io.File

/**
 * `CacheEnDisco` sobre un directorio temporal de verdad, sin `Context` ni
 * Robolectric: es justo la razón de que reciba un `File` (031).
 */
class CacheEnDiscoTests {

    private lateinit var directorio: File
    private lateinit var cache: CacheEnDisco

    @Before
    fun preparar() {
        directorio = kotlin.io.path.createTempDirectory("cache-de-pruebas").toFile()
        cache = CacheEnDisco(directorio)
    }

    @After
    fun limpiar() {
        directorio.deleteRecursively()
    }

    // ---------------------------------------------------------- Recetario

    @Test
    fun `sin nada guardado, leer el recetario devuelve null`() {
        assertNull(cache.leerRecetario())
    }

    @Test
    fun `guardar y leer el recetario hace ida y vuelta`() {
        val recetas = listOf(
            ResumenDeReceta("1", "Tortilla", "PlatoPrincipal", "Privada", esMia = true),
            ResumenDeReceta("2", "Gazpacho", "Entrante", "Publica", esMia = false)
        )

        cache.guardarRecetario(recetas)
        val leido = cache.leerRecetario()

        assertEquals(recetas, leido?.recetas)
        assertTrue("guardadoEl debe ser un instante real", leido!!.guardadoEl > 0)
    }

    @Test
    fun `un archivo de recetario corrupto no revienta, devuelve null`() {
        val archivo = File(directorio, "recetario.json")
        archivo.writeText("esto no es json")

        assertNull(cache.leerRecetario())
    }

    // -------------------------------------------------------------- Receta

    @Test
    fun `sin nada guardado, leer una receta devuelve null`() {
        assertNull(cache.leerReceta("no-existe"))
    }

    @Test
    fun `guardar y leer una receta hace ida y vuelta`() {
        val receta = RespuestaDeReceta(
            id = "abc",
            nombre = "Tortilla de patatas",
            tipoDePlato = "PlatoPrincipal",
            elaboracion = "Batir, freír, cuajar.",
            visibilidad = "Privada",
            esMia = true
        )

        cache.guardarReceta(receta)
        val leida = cache.leerReceta("abc")

        assertEquals(receta, leida?.receta)
    }

    @Test
    fun `dos recetas distintas no se pisan`() {
        cache.guardarReceta(recetaDePrueba("uno", "Tortilla"))
        cache.guardarReceta(recetaDePrueba("dos", "Gazpacho"))

        assertEquals("Tortilla", cache.leerReceta("uno")?.receta?.nombre)
        assertEquals("Gazpacho", cache.leerReceta("dos")?.receta?.nombre)
    }

    // ----------------------------------------------------------- Miniatura

    @Test
    fun `sin nada guardado, leer una miniatura devuelve null`() {
        assertNull(cache.leerMiniatura("receta", "foto"))
    }

    @Test
    fun `guardar y leer una miniatura hace ida y vuelta`() {
        val bytes = byteArrayOf(1, 2, 3, 4, 5)

        cache.guardarMiniatura("receta", "foto", bytes)

        assertTrue(bytes.contentEquals(cache.leerMiniatura("receta", "foto")))
    }

    // -------------------------------------------------------------- Limpiar

    @Test
    fun `limpiar borra recetario, recetas y miniaturas`() {
        cache.guardarRecetario(listOf(ResumenDeReceta("1", "Tortilla", "PlatoPrincipal", "Privada", esMia = true)))
        cache.guardarReceta(recetaDePrueba("uno", "Tortilla"))
        cache.guardarMiniatura("uno", "foto", byteArrayOf(9))

        cache.limpiar()

        assertNull(cache.leerRecetario())
        assertNull(cache.leerReceta("uno"))
        assertNull(cache.leerMiniatura("uno", "foto"))
    }

    private fun recetaDePrueba(id: String, nombre: String) = RespuestaDeReceta(
        id = id,
        nombre = nombre,
        tipoDePlato = "PlatoPrincipal",
        elaboracion = "Pasos.",
        visibilidad = "Privada",
        esMia = true
    )
}
