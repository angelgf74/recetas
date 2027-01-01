package com.angelgf.recetas.ui

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * Cuándo se numeran los pasos de la elaboración (050 en la web, 052 aquí).
 *
 * Son los mismos casos que `PasosDeElaboracionTests.cs`, uno por uno: la regla
 * está escrita dos veces —es presentación, y cada superficie pinta la suya— y
 * esto es lo que impide que las dos copias se separen. Un caso nuevo en un lado
 * va también al otro.
 */
class PasosDeElaboracionTests {

    @Test
    fun `varios parrafos son un paso cada uno y se numeran`() {
        val pasos = PasosDeElaboracion.de("Batir los huevos.\nFreír la patata.\nCuajar.")

        assertEquals(listOf("Batir los huevos.", "Freír la patata.", "Cuajar."), pasos.pasos)
        assertTrue(pasos.seNumeran)
    }

    @Test
    fun `lineas vacias y espacios de sobra no son pasos`() {
        val pasos = PasosDeElaboracion.de("  Batir los huevos.  \r\n\r\n   \nCuajar.\n")

        assertEquals(listOf("Batir los huevos.", "Cuajar."), pasos.pasos)
    }

    /** Un «1» solitario no ayuda a retomar nada: no hay otro paso del que distinguirlo. */
    @Test
    fun `un solo parrafo no se numera`() {
        val pasos = PasosDeElaboracion.de("Mezclar todo y servir frío.")

        assertEquals(1, pasos.pasos.size)
        assertFalse(pasos.seNumeran)
    }

    @Test
    fun `si el autor ya los numero no se numeran otra vez`() {
        val numeradasAMano = listOf(
            "1. Batir los huevos.\n2. Freír la patata.",
            "1) Batir los huevos.\n2) Freír la patata.",
            "1 - Batir los huevos.\n2 - Freír la patata.",
            "1: Batir los huevos.\n2: Freír la patata.",
            "1º Batir los huevos.\n2º Freír la patata.",
            "Paso 1: batir los huevos.\nPaso 2: freír la patata.",
            "paso 1. Batir los huevos.\npaso 2. Freír la patata."
        )

        numeradasAMano.forEach { elaboracion ->
            val pasos = PasosDeElaboracion.de(elaboracion)

            assertEquals(elaboracion, 2, pasos.pasos.size)
            assertFalse(elaboracion, pasos.seNumeran)
        }
    }

    /** Numerar unos sí y otros no dejaría una lista con saltos. */
    @Test
    fun `con un solo parrafo numerado por el autor no se numera ninguno`() {
        val pasos = PasosDeElaboracion.de("Precalentar el horno.\n1. Batir los huevos.\n2. Hornear.")

        assertFalse(pasos.seNumeran)
    }

    /** Empezar por una cifra no es numerar: son cantidades, tiempos o temperaturas. */
    @Test
    fun `empezar por una cantidad no cuenta como numeracion propia`() {
        val conCantidades = listOf(
            "200 g de harina se tamizan.\nSe añade la leche.",
            "2 huevos se baten aparte.\nSe mezclan con lo demás.",
            "1,5 litros de agua a hervir.\nSe echa la pasta.",
            "1.5 litros de agua a hervir.\nSe echa la pasta.",
            "1-2 minutos por cada lado.\nSe sirve caliente.",
            "180 °C durante media hora.\nSe deja enfriar.",
            "90 °C durante media hora.\nSe deja enfriar."
        )

        conCantidades.forEach { elaboracion ->
            assertTrue(elaboracion, PasosDeElaboracion.de(elaboracion).seNumeran)
        }
    }

    @Test
    fun `una elaboracion vacia no tiene pasos`() {
        val pasos = PasosDeElaboracion.de("   \n  ")

        assertTrue(pasos.pasos.isEmpty())
        assertFalse(pasos.seNumeran)
    }
}
