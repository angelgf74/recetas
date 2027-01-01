package com.angelgf.recetas.ui

import com.angelgf.recetas.datos.FotoRespuesta
import com.angelgf.recetas.datos.RespuestaDeReceta
import com.angelgf.recetas.datos.ResumenDeReceta
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

/** Lo que los listados y la ficha deciden sin pintar nada (052). */
class ListadosTests {

    private fun receta(
        id: String,
        tipo: String,
        visibilidad: String = "Privada",
        esMia: Boolean = true
    ) = ResumenDeReceta(id = id, nombre = "Receta $id", tipoDePlato = tipo, visibilidad = visibilidad, esMia = esMia)

    private fun ficha(vararg fotos: FotoRespuesta) = RespuestaDeReceta(
        id = "r1",
        nombre = "Tortilla",
        tipoDePlato = "PlatoPrincipal",
        elaboracion = "Cuajar.",
        visibilidad = "Privada",
        fotos = fotos.toList()
    )

    // ------------------------------------------------------- Tipos presentes

    @Test
    fun `los tipos presentes salen en el orden de la lista de tipos y sin repetir`() {
        val recetas = listOf(
            receta("1", "Postre"),
            receta("2", "Entrante"),
            receta("3", "Postre"),
            receta("4", "PlatoPrincipal")
        )

        assertEquals(listOf("Entrante", "PlatoPrincipal", "Postre"), tiposPresentes(recetas))
    }

    @Test
    fun `un recetario vacio no tiene tipos`() {
        assertEquals(emptyList<String>(), tiposPresentes(emptyList()))
    }

    /**
     * Si el servidor añade un tipo y esta versión de la aplicación aún no lo
     * conoce, la receta existe igual: su tipo va al final en vez de perderse.
     */
    @Test
    fun `un tipo que la aplicacion no conoce va al final`() {
        val recetas = listOf(receta("1", "Tapa"), receta("2", "Postre"))

        assertEquals(listOf("Postre", "Tapa"), tiposPresentes(recetas))
    }

    // ---------------------------------------------------------------- Filtro

    @Test
    fun `sin tipo elegido se ven todas`() {
        val recetas = listOf(receta("1", "Postre"), receta("2", "Entrante"))

        assertEquals(recetas, filtrarPorTipo(recetas, null))
    }

    @Test
    fun `con un tipo elegido solo se ven las de ese tipo`() {
        val recetas = listOf(receta("1", "Postre"), receta("2", "Entrante"), receta("3", "Postre"))

        assertEquals(listOf("1", "3"), filtrarPorTipo(recetas, "Postre").map { it.id })
    }

    /**
     * Borrar la última receta de un tipo con ese filtro puesto no puede dejar
     * la pantalla vacía y sin botón con el que salir de ahí.
     */
    @Test
    fun `un tipo que ya no tiene recetas las deja ver todas`() {
        val recetas = listOf(receta("1", "Postre"), receta("2", "Entrante"))

        assertEquals(recetas, filtrarPorTipo(recetas, "Bebida"))
    }

    // -------------------------------------------------------------- Columnas

    @Test
    fun `un telefono de 360 dp tiene dos columnas`() {
        // 360 menos 16 de margen a cada lado.
        assertEquals(2, columnasDeLaRejilla(ancho = 328, separacion = 12, minimo = 160))
    }

    @Test
    fun `nunca hay menos de dos columnas`() {
        assertEquals(2, columnasDeLaRejilla(ancho = 288, separacion = 12, minimo = 160))
        assertEquals(2, columnasDeLaRejilla(ancho = 0, separacion = 12, minimo = 160))
    }

    @Test
    fun `con mas ancho caben mas columnas`() {
        assertEquals(3, columnasDeLaRejilla(ancho = 568, separacion = 12, minimo = 160))
        assertEquals(4, columnasDeLaRejilla(ancho = 808, separacion = 12, minimo = 160))
    }

    // ----------------------------------------------------------------- Marca

    @Test
    fun `una receta propia y privada no lleva marca`() {
        assertNull(marcaDe(receta("1", "Postre")))
    }

    @Test
    fun `una receta propia y publicada lleva Publicada`() {
        assertEquals("Publicada", marcaDe(receta("1", "Postre", visibilidad = "Publica")))
    }

    /** Una ajena siempre es pública; lo que importa decir es que no es tuya. */
    @Test
    fun `una receta ajena lleva De otra persona`() {
        assertEquals("De otra persona", marcaDe(receta("1", "Postre", visibilidad = "Publica", esMia = false)))
    }

    // --------------------------------------------------------------- Portada

    @Test
    fun `sin fotos no hay portada`() {
        assertNull(indiceDeLaPortada(ficha()))
    }

    @Test
    fun `la portada es la foto que el servidor marca`() {
        val receta = ficha(
            FotoRespuesta(id = "a", tipo = "image/jpeg"),
            FotoRespuesta(id = "b", tipo = "image/jpeg", esPortada = true)
        )

        assertEquals(1, indiceDeLaPortada(receta))
    }

    @Test
    fun `si ninguna viene marcada la portada es la primera`() {
        val receta = ficha(FotoRespuesta(id = "a", tipo = "image/jpeg"), FotoRespuesta(id = "b", tipo = "image/jpeg"))

        assertEquals(0, indiceDeLaPortada(receta))
    }
}
