package com.angelgf.recetas.ui

import android.content.Context
import android.print.PrintAttributes
import android.print.PrintManager
import android.text.TextUtils
import android.webkit.WebView
import android.webkit.WebViewClient
import com.angelgf.recetas.datos.RespuestaDeReceta

/**
 * Vista imprimible de una receta, vía el diálogo de impresión del propio
 * sistema (037 en la web, aquí con la API nativa de Android en vez de
 * `window.print()`).
 *
 * Mismo enfoque que la web: un HTML sencillo —sin fotos, sin navegación, sin
 * acciones de autor— y es el propio servicio de impresión quien decide papel
 * e impresora. Se usa un `WebView` sin adjuntar a ninguna pantalla solo para
 * generar el `PrintDocumentAdapter`; no llega a mostrarse en ningún sitio.
 */
fun imprimirReceta(contexto: Context, receta: RespuestaDeReceta) {
    val webView = WebView(contexto)

    webView.webViewClient = object : WebViewClient() {
        override fun onPageFinished(view: WebView?, url: String?) {
            val gestor = contexto.getSystemService(Context.PRINT_SERVICE) as PrintManager
            val adaptador = webView.createPrintDocumentAdapter(receta.nombre)

            gestor.print(receta.nombre, adaptador, PrintAttributes.Builder().build())
        }
    }

    webView.loadDataWithBaseURL(null, htmlDeLaReceta(receta), "text/html", "UTF-8", null)
}

private fun htmlDeLaReceta(receta: RespuestaDeReceta): String {
    val meta = buildString {
        append(Etiquetas.deTipo(receta.tipoDePlato))
        receta.raciones?.let { append(" · $it ${if (it == 1) "ración" else "raciones"}") }
        receta.tiempoDePreparacion?.let { append(" · $it min") }
    }

    val ingredientes = receta.ingredientes.joinToString("") { linea ->
        val cantidad = "${Etiquetas.deCantidad(linea.cantidad)} ${Etiquetas.deUnidad(linea.unidad, linea.cantidad)}"
            .trim()
        "<li><strong>${TextUtils.htmlEncode(cantidad)}</strong> ${TextUtils.htmlEncode(linea.nombre)}</li>"
    }

    // Un párrafo por línea: la API guarda la elaboración como texto, igual
    // que en la ficha y en la web. Y numerados con la misma regla que en la
    // ficha (052): en papel es donde más cuesta retomar el paso.
    val elaboracion = PasosDeElaboracion.de(receta.elaboracion)

    val pasos = if (elaboracion.seNumeran) {
        // Con el mismo aire entre pasos que tenían los párrafos.
        elaboracion.pasos.joinToString("", "<ol>", "</ol>") {
            "<li style=\"margin-bottom: 0.8em;\">${TextUtils.htmlEncode(it)}</li>"
        }
    } else {
        elaboracion.pasos.joinToString("") { "<p>${TextUtils.htmlEncode(it)}</p>" }
    }

    return """
        <html><head><meta charset="utf-8"></head>
        <body style="font-family: sans-serif; padding: 24px; color: #24201c;">
        <h1 style="margin-bottom: 4px;">${TextUtils.htmlEncode(receta.nombre)}</h1>
        <p style="color: #6b625a; margin-top: 0;">${TextUtils.htmlEncode(meta)}</p>
        <h2>Ingredientes</h2>
        <ul>$ingredientes</ul>
        <h2>Elaboración</h2>
        $pasos
        </body></html>
    """.trimIndent()
}
