package com.angelgf.recetas.ui

import com.angelgf.recetas.datos.RespuestaDeReceta
import com.angelgf.recetas.datos.ResumenDeReceta

/*
 * Lo que los listados y la ficha deciden sin pintar nada (052).
 *
 * Está aparte de los componibles para poder probarlo en JVM: el proyecto no
 * tiene tests de interfaz, así que lo que se queda dentro de un componible solo
 * se comprueba mirando la pantalla.
 */

/**
 * Tipos de plato que hay en el recetario, para el filtro.
 *
 * Solo los que hay: siete botones fijos dejarían la mayoría sin resultados en un
 * recetario pequeño. En el orden de [TiposDePlato], que es el del formulario. Un
 * tipo que esta versión no conozca —el servidor puede ganar uno antes de que la
 * aplicación se actualice— va al final en lugar de perderse.
 */
fun tiposPresentes(recetas: List<ResumenDeReceta>): List<String> {
    val presentes = recetas.map { it.tipoDePlato }.distinct()
    val conocidos = TiposDePlato.map { it.first }

    return conocidos.filter { it in presentes } + presentes.filterNot { it in conocidos }
}

/**
 * Las recetas que deja ver el filtro. `null` es «Todas».
 *
 * Un tipo sin recetas también las deja ver todas: si se borra la última receta
 * de un tipo con ese filtro puesto, su botón desaparece, y la pantalla no puede
 * quedarse vacía y sin forma de salir de ahí.
 */
fun filtrarPorTipo(recetas: List<ResumenDeReceta>, tipo: String?): List<ResumenDeReceta> {
    if (tipo == null || recetas.none { it.tipoDePlato == tipo }) return recetas

    return recetas.filter { it.tipoDePlato == tipo }
}

/**
 * Columnas de la rejilla: las que quepan con [minimo] de ancho, y nunca menos de
 * dos.
 *
 * El mínimo de dos es lo que `GridCells.Adaptive` no da: con 160 dp de mínimo
 * deja una sola columna en un teléfono de 360 dp, que es justo el caso normal.
 * Las tres medidas van en la misma unidad, la que sea.
 */
fun columnasDeLaRejilla(ancho: Int, separacion: Int, minimo: Int): Int =
    maxOf(2, (ancho + separacion) / (minimo + separacion))

/**
 * La marca que va sobre la foto de la tarjeta, o `null` si no lleva.
 *
 * Una regla para los tres listados. En «Mi recetario» todas son propias, así
 * que solo puede salir «Publicada».
 */
fun marcaDe(receta: ResumenDeReceta): String? = when {
    !receta.esMia -> "De otra persona"
    receta.visibilidad == "Publica" -> "Publicada"
    else -> null
}

/**
 * Posición, en `receta.fotos`, de la foto de portada; `null` si no hay fotos.
 *
 * Cuál es la portada lo decide el servidor (009 y 025). Si ninguna viniera
 * marcada, la primera: es la más antigua, que es lo que el dominio elige cuando
 * el autor no ha elegido nada.
 */
fun indiceDeLaPortada(receta: RespuestaDeReceta): Int? {
    if (receta.fotos.isEmpty()) return null

    return receta.fotos.indexOfFirst { it.esPortada }.takeIf { it >= 0 } ?: 0
}
