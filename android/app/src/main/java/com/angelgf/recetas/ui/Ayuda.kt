package com.angelgf.recetas.ui

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp

/**
 * Guía de uso de la aplicación entera (043/044), en un diálogo.
 *
 * Mismo contenido que `Ayuda.razor` de la web, traducido a Compose: es texto
 * de la aplicación, no un dato de usuario, así que vive aquí y no en un
 * recurso aparte ni se trae de la API.
 */
@Composable
fun AyudaDialog(alCerrar: () -> Unit) {
    AlertDialog(
        onDismissRequest = alCerrar,
        title = { Text("Ayuda") },
        text = {
            Column(Modifier.verticalScroll(rememberScrollState())) {
                Seccion(
                    "Tu cuenta",
                    "El acceso es solo con cuenta: no hay nada que ver sin iniciar sesión. " +
                        "Darse de alta es en dos pasos — indicas tu correo, te llega un enlace, " +
                        "y al abrirlo eliges contraseña. Solo entonces existe la cuenta. Si " +
                        "olvidas la contraseña, \"Recuperar contraseña\" funciona igual: correo, " +
                        "enlace, contraseña nueva.\n\n" +
                        "Desde Ajustes puedes cambiar la contraseña, cerrar todas las sesiones " +
                        "abiertas a la vez (útil si crees que alguien más tiene tu sesión), " +
                        "descargar tus datos y borrar la cuenta."
                )
                Seccion(
                    "Tu recetario",
                    "Cada receta que creas es privada por defecto: solo tú la ves. Puedes " +
                        "publicarla para que cualquier otro usuario registrado la vea, y " +
                        "despublicarla cuando quieras — sigue siendo tuya, solo deja de ser " +
                        "visible para los demás.\n\n" +
                        "Puedes añadir fotos a una receta y elegir cuál es la portada. Marca " +
                        "cualquier receta que puedas ver como favorita — tus favoritos son " +
                        "privados, nadie más los ve — aunque su autor la despublique después, " +
                        "seguirás pudiendo verla tú."
                )
                Seccion(
                    "Buscar",
                    "Busca por nombre, por ingredientes, por etiquetas libres que tú mismo " +
                        "pongas a tus recetas, por tiempo de preparación o por tipo de plato. " +
                        "\"Lo que tienes\" busca recetas que se puedan hacer con los ingredientes " +
                        "que escribas, aunque les falten algunos."
                )
                Seccion(
                    "Ajustar raciones",
                    "Si la receta tiene el número de raciones indicado, en la ficha puedes " +
                        "cambiar \"Para cuántas\" y las cantidades se recalculan al momento. Es " +
                        "solo para ver la receta ajustada: no cambia lo guardado, y siempre " +
                        "parte de las cantidades originales, nunca de una ya ajustada antes."
                )
                Seccion(
                    "Importar una receta",
                    "Dos formas de rellenar el formulario sin escribir a mano, ambas desde " +
                        "\"Nueva receta\". Ninguna crea la receta directamente: el resultado " +
                        "queda en el formulario para que lo revises y solo se guarda cuando " +
                        "pulsas \"Crear receta\".\n\n" +
                        "• Desde un enlace — pega la dirección de una página con una receta y " +
                        "se rellena con lo que esa página publique.\n" +
                        "• Desde una foto — una foto de un libro, de una receta escrita a mano " +
                        "o una captura; el texto se reconoce en el servidor y no se guarda la " +
                        "foto en sí. El reconocimiento no es perfecto: revisa siempre el " +
                        "resultado."
                )
                Seccion(
                    "Imprimir y exportar",
                    "Cada ficha tiene un botón de imprimir con una vista pensada para papel, " +
                        "sin fotos. Desde Ajustes, \"Descargar mis datos\" te da un archivo con " +
                        "todo lo tuyo, recetas y fotos incluidas."
                )
                Seccion(
                    "Denunciar",
                    "Si una receta pública de otro usuario incumple las normas, puedes " +
                        "denunciarla desde su ficha. La receta sigue siendo del autor: " +
                        "denunciar puede hacer que se despublique, nunca que se borre."
                )
            }
        },
        confirmButton = { TextButton(onClick = alCerrar) { Text("Cerrar") } }
    )
}

@Composable
private fun Seccion(titulo: String, texto: String) {
    Text(titulo, style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.Bold)
    Text(texto, style = MaterialTheme.typography.bodyMedium)
    Spacer(Modifier.height(16.dp))
}
