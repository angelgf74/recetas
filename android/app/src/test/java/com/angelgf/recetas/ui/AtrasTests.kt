package com.angelgf.recetas.ui

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

/** Adónde lleva «atrás» desde cada pantalla (053). */
class AtrasTests {

    private fun en(pantalla: Pantalla) = EstadoDeLaApp(pantalla = pantalla)

    @Test
    fun `desde el recetario no hay adonde volver`() {
        assertNull(en(Pantalla.Recetario).pantallaAnterior(haySesion = true))
        assertFalse(en(Pantalla.Recetario).hayAdondeVolver)
    }

    @Test
    fun `desde el inicio de sesion no hay adonde volver`() {
        assertNull(en(Pantalla.Sesion).pantallaAnterior(haySesion = false))
        assertFalse(en(Pantalla.Sesion).hayAdondeVolver)
    }

    @Test
    fun `desde la busqueda, favoritas y ajustes se vuelve al recetario`() {
        for (pantalla in listOf(Pantalla.Busqueda, Pantalla.Favoritas, Pantalla.Ajustes)) {
            assertEquals(Pantalla.Recetario, en(pantalla).pantallaAnterior(haySesion = true))
            assertTrue(en(pantalla).hayAdondeVolver)
        }
    }

    @Test
    fun `desde el alta y desde recuperar la contrasena se vuelve al inicio de sesion`() {
        for (pantalla in listOf(Pantalla.Alta, Pantalla.RecuperarContrasena)) {
            assertEquals(Pantalla.Sesion, en(pantalla).pantallaAnterior(haySesion = false))
            assertTrue(en(pantalla).hayAdondeVolver)
        }
    }

    /** A esa pantalla se llega por un enlace de correo, con o sin sesión abierta. */
    @Test
    fun `desde elegir contrasena se vuelve al recetario si hay sesion y al inicio si no`() {
        val estado = en(Pantalla.ElegirContrasena("token", esAlta = false))

        assertEquals(Pantalla.Recetario, estado.pantallaAnterior(haySesion = true))
        assertEquals(Pantalla.Sesion, estado.pantallaAnterior(haySesion = false))
        assertTrue(estado.hayAdondeVolver)
    }

    @Test
    fun `desde la ficha se vuelve al listado desde el que se abrio`() {
        for (origen in listOf(Pantalla.Recetario, Pantalla.Busqueda, Pantalla.Favoritas)) {
            val estado = en(Pantalla.Ficha("r1")).copy(origenDeLaFicha = origen)

            assertEquals(origen, estado.pantallaAnterior(haySesion = true))
            assertTrue(estado.hayAdondeVolver)
        }
    }

    @Test
    fun `desde el formulario de una receta nueva se vuelve al recetario`() {
        assertEquals(Pantalla.Recetario, en(Pantalla.Formulario()).pantallaAnterior(haySesion = true))
    }

    @Test
    fun `desde el formulario de edicion se vuelve a la ficha de esa receta`() {
        assertEquals(Pantalla.Ficha("r1"), en(Pantalla.Formulario("r1")).pantallaAnterior(haySesion = true))
    }

    /** El visor es un overlay sobre la ficha: «atrás» lo cierra antes de ir a ningún sitio. */
    @Test
    fun `con el visor abierto hay algo que deshacer`() {
        assertTrue(en(Pantalla.Ficha("r1")).copy(fotoAbierta = 0).hayAdondeVolver)
    }
}
