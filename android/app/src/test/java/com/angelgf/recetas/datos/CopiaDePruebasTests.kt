package com.angelgf.recetas.datos

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * La decisión de `CopiaDePruebas`, sin `Context`: qué instalador delata una copia de
 * pruebas y qué bloque se pide en cada caso (046).
 */
class CopiaDePruebasTests {

    private val bloqueReal = "ca-app-pub-1111111111111111/2222222222"

    @Test
    fun `sin instalador es una copia de pruebas`() {
        assertTrue(CopiaDePruebas.esInstaladorDePruebas(null))
        assertTrue(CopiaDePruebas.esInstaladorDePruebas(""))
    }

    @Test
    fun `instalada con adb es una copia de pruebas`() {
        assertTrue(CopiaDePruebas.esInstaladorDePruebas("com.android.shell"))
    }

    @Test
    fun `instalada desde Play no es una copia de pruebas`() {
        assertFalse(CopiaDePruebas.esInstaladorDePruebas("com.android.vending"))
    }

    @Test
    fun `instalada desde otra tienda tampoco es una copia de pruebas`() {
        assertFalse(CopiaDePruebas.esInstaladorDePruebas("com.amazon.venezia"))
    }

    @Test
    fun `una copia de pruebas pide el bloque de prueba de Google`() {
        val bloque = CopiaDePruebas.bloqueQueSePide(bloqueReal, copiaDePruebas = true)

        assertEquals(CopiaDePruebas.BLOQUE_DE_PRUEBA, bloque)
        assertTrue(bloque.startsWith("ca-app-pub-3940256099942544/"))
    }

    @Test
    fun `una copia de tienda pide el bloque de la compilacion`() {
        assertEquals(bloqueReal, CopiaDePruebas.bloqueQueSePide(bloqueReal, copiaDePruebas = false))
    }
}
