package com.angelgf.recetas.datos

import android.content.Context
import android.os.Build
import android.util.Log

/**
 * Si esta copia de la aplicación es de pruebas y, por tanto, qué bloque de anuncios pide.
 *
 * La compilación de depuración ya lleva bloques de prueba en `BuildConfig`. La de
 * publicación lleva los reales, y también se instala a mano en un teléfono antes de
 * subirla, para ver lo que R8 deja (`gplay compilar --apk --instalar`). Esa copia
 * serviría anuncios reales a quien desarrolla, que es justo el tráfico inválido por el
 * que AdMob suspende cuentas (046).
 *
 * Lo que distingue a esa copia de la de Play es **quién la instaló**: Android lo guarda,
 * y una instalada con `adb` no tiene instalador o tiene el de `adb`.
 */
object CopiaDePruebas {

    private const val ETIQUETA = "Anuncios"

    /** Instalador que Android anota en lo que entra por `adb install`. */
    private const val INSTALADOR_DE_ADB = "com.android.shell"

    /**
     * Bloque de prueba de Google: el mismo que usa la compilación de depuración
     * (`build.gradle.kts`). Es público y está hecho para esto.
     */
    const val BLOQUE_DE_PRUEBA = "ca-app-pub-3940256099942544/6300978111"

    /** La lectura del instalador se hace una vez por proceso: no cambia mientras corre. */
    @Volatile
    private var instaladaSinTienda: Boolean? = null

    /**
     * Si ese instalador es el de una copia de pruebas: ninguno, o el de `adb`.
     *
     * Cualquier otro —Play u otra tienda— es una copia de verdad.
     */
    fun esInstaladorDePruebas(instalador: String?): Boolean =
        instalador.isNullOrEmpty() || instalador == INSTALADOR_DE_ADB

    /** El bloque que se pide: el de prueba en una copia de pruebas, y si no el de la compilación. */
    fun bloqueQueSePide(bloqueDeLaCompilacion: String, copiaDePruebas: Boolean): String =
        if (copiaDePruebas) BLOQUE_DE_PRUEBA else bloqueDeLaCompilacion

    /** El bloque que tiene que pedir esta copia en lugar de [bloqueDeLaCompilacion]. */
    fun bloqueQueSePide(contexto: Context, bloqueDeLaCompilacion: String): String =
        bloqueQueSePide(bloqueDeLaCompilacion, esCopiaDePruebas(contexto))

    private fun esCopiaDePruebas(contexto: Context): Boolean =
        instaladaSinTienda ?: leerInstalador(contexto).also { instaladaSinTienda = it }

    private fun leerInstalador(contexto: Context): Boolean {
        val instalador = try {
            val paquetes = contexto.packageManager

            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
                paquetes.getInstallSourceInfo(contexto.packageName).installingPackageName
            } else {
                @Suppress("DEPRECATION")
                paquetes.getInstallerPackageName(contexto.packageName)
            }
        } catch (error: Exception) {
            // Ante la duda, anuncios reales. Si esto fallara en la copia de Play y se
            // respondiera «de pruebas», los usuarios verían anuncios que no pagan; el
            // error contrario solo afecta a una prueba a mano.
            Log.w(ETIQUETA, "Instalador: no se pudo leer", error)
            return false
        }

        val dePruebas = esInstaladorDePruebas(instalador)
        Log.i(ETIQUETA, "Instalador: $instalador" + if (dePruebas) " (anuncios de prueba)" else "")
        return dePruebas
    }
}
