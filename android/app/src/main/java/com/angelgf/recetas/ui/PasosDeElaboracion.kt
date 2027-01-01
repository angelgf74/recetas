package com.angelgf.recetas.ui

/**
 * La elaboración de una receta, partida en pasos para pintarla (052).
 *
 * La API guarda la elaboración como un solo texto. Partirla en párrafos y
 * numerarlos es decisión de presentación, y por eso cada superficie tiene la
 * suya: esta es la misma regla que `PasosDeElaboracion.cs` en la web (050), con
 * los mismos tests. Si cambia una, cambia la otra.
 *
 * @property pasos Un elemento por párrafo no vacío, sin espacios sobrantes.
 * @property seNumeran Si la interfaz debe ponerles número.
 */
data class PasosDeElaboracion(val pasos: List<String>, val seNumeran: Boolean) {
    companion object {
        /**
         * «1.», «2)», «3 -», «4:», «5º» o «Paso 6:» al principio del párrafo.
         *
         * Una cifra sola no basta: «200 g de harina» o «2 huevos» empiezan por un
         * número y no están numerados. Hace falta el separador, y que detrás no
         * venga otra cifra, para no tomar «1.5 litros» o «1-2 minutos» por un «1.».
         */
        private val numeracionPropia =
            Regex("""^(?:paso\s+)?\d{1,2}\s*[.)\-:ºª](?!\d)""", RegexOption.IGNORE_CASE)

        fun de(elaboracion: String): PasosDeElaboracion {
            val pasos = elaboracion.split('\n')
                .map { it.trim() }
                .filter { it.isNotEmpty() }

            // Un único párrafo no se numera: no hay otro paso del que distinguirlo.
            // Y si el autor ya numeró alguno a mano, no se numera ninguno: poner
            // el número encima daría «1. 1. Batir», y numerar solo los demás
            // dejaría una lista con saltos.
            val seNumeran = pasos.size > 1 && pasos.none { numeracionPropia.containsMatchIn(it) }

            return PasosDeElaboracion(pasos, seNumeran)
        }
    }
}
