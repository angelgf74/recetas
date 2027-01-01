package com.angelgf.recetas.ui

/**
 * Adónde se vuelve desde un estado (053): lo que hacen el botón «atrás» del
 * sistema y «‹ Volver», que comparten esta regla.
 *
 * No hay pila de navegación. Bajo el recetario solo hay un nivel, y la única
 * pantalla a la que se llega desde varios sitios es la ficha: para ella basta
 * recordar desde qué listado se abrió ([EstadoDeLaApp.origenDeLaFicha]).
 *
 * @param haySesion Solo importa en «Elige tu contraseña», a la que se llega por
 *   un enlace de correo con o sin sesión abierta.
 * @return La pantalla anterior, o `null` si no hay ninguna: desde ahí, «atrás»
 *   sale de la aplicación.
 */
fun EstadoDeLaApp.pantallaAnterior(haySesion: Boolean): Pantalla? = when (val actual = pantalla) {
    Pantalla.Recetario, Pantalla.Sesion -> null

    Pantalla.Alta, Pantalla.RecuperarContrasena -> Pantalla.Sesion
    is Pantalla.ElegirContrasena -> if (haySesion) Pantalla.Recetario else Pantalla.Sesion

    Pantalla.Busqueda, Pantalla.Favoritas, Pantalla.Ajustes -> Pantalla.Recetario

    is Pantalla.Ficha -> origenDeLaFicha

    // Dejar de editar vuelve a la receta que se estaba editando, no al listado.
    is Pantalla.Formulario -> actual.recetaId?.let { Pantalla.Ficha(it) } ?: Pantalla.Recetario
}

/**
 * Si «atrás» tiene algo que deshacer aquí, contando el visor de fotos abierto.
 *
 * Es lo que activa el `BackHandler`: activo siempre, se comería el «atrás» que
 * cierra la aplicación desde el recetario.
 */
val EstadoDeLaApp.hayAdondeVolver: Boolean
    get() = fotoAbierta != null || pantallaAnterior(haySesion = false) != null
