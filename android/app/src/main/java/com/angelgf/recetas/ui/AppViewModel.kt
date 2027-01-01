package com.angelgf.recetas.ui

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.angelgf.recetas.datos.AlmacenLocal
import com.angelgf.recetas.datos.ClienteDeApi
import com.angelgf.recetas.datos.PeticionDeReceta
import com.angelgf.recetas.datos.RespuestaDeIdentidad
import com.angelgf.recetas.datos.RespuestaDeImportacion
import com.angelgf.recetas.datos.Resultado
import com.angelgf.recetas.datos.RespuestaDeReceta
import com.angelgf.recetas.datos.ResumenDeReceta
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

/**
 * Dónde está el usuario.
 *
 * Navegación con estado y no con `navigation-compose`: siguen siendo pocas
 * pantallas y es una dependencia menos.
 */
sealed interface Pantalla {
    data object Sesion : Pantalla
    data object Alta : Pantalla
    data object RecuperarContrasena : Pantalla

    /** Paso 2 del alta o del restablecimiento, al que se llega por el enlace del correo. */
    data class ElegirContrasena(val token: String, val esAlta: Boolean) : Pantalla

    data object Recetario : Pantalla
    data object Busqueda : Pantalla
    data object Ajustes : Pantalla
    data object Favoritas : Pantalla
    data class Ficha(val recetaId: String) : Pantalla

    /** Crear una receta, o editar una existente si trae identificador. */
    data class Formulario(val recetaId: String? = null) : Pantalla
}

/**
 * Lo escrito en el formulario de «Buscar», tal cual (053).
 *
 * Vive en el estado y no en la pantalla por lo mismo que el filtro del
 * recetario: al abrir un resultado la búsqueda sale de la composición, y al
 * volver tiene que estar como se dejó.
 */
data class CriteriosDeBusqueda(
    val nombre: String = "",
    val ingredientes: String = "",
    val etiquetas: String = "",
    val tengo: String = "",
    val tipo: String = "",
    val tiempoMaximo: String = ""
)

@Suppress("ArrayInDataClass")
data class EstadoDeLaApp(
    val pantalla: Pantalla = Pantalla.Sesion,
    val cargando: Boolean = false,
    val error: String? = null,
    val aviso: String? = null,
    val recetas: List<ResumenDeReceta> = emptyList(),

    /**
     * Tipo de plato por el que se filtra «Mi recetario» (052); `null` es «Todas».
     *
     * Vive aquí y no en la pantalla porque al abrir una receta el recetario sale
     * de la composición y perdería el filtro al volver. No se guarda en disco ni
     * viaja a la API: cerrar sesión lo borra con el resto del estado.
     */
    val tipoDelRecetario: String? = null,
    val receta: RespuestaDeReceta? = null,

    /**
     * Listado desde el que se abrió la receta que se está viendo (053): el
     * recetario, la búsqueda o favoritas. Es adonde vuelve «atrás» desde la ficha.
     */
    val origenDeLaFicha: Pantalla = Pantalla.Recetario,

    /** Lo escrito en «Buscar», se haya buscado ya o no. */
    val criterios: CriteriosDeBusqueda = CriteriosDeBusqueda(),

    /**
     * Los criterios con los que se pidieron [resultados]. Aparte de [criterios]
     * porque «Cargar más» tiene que pedir la página siguiente de **esa**
     * búsqueda, aunque después se haya cambiado un campo sin volver a buscar.
     */
    val criteriosBuscados: CriteriosDeBusqueda? = null,
    val resultados: List<ResumenDeReceta>? = null,
    val hayMasResultados: Boolean = false,

    /** Raciones que representan las cantidades en pantalla. Lo dice la respuesta. */
    val racionesMostradas: Int? = null,

    /** Borrador de una importación, para precargar el formulario. */
    val borrador: PeticionDeReceta? = null,
    val origenDelBorrador: String? = null,

    /**
     * La importación vino de una foto (041/044), no de una URL. Aparte de
     * `origenDelBorrador == null` porque esa condición también sería cierta
     * si algo hubiera fallado antes de rellenarlo — un campo explícito no
     * exige esa inferencia.
     */
    val importadoDeFoto: Boolean = false,

    /**
     * Foto de la receta importada (027), ya descargada y lista para subirse en
     * cuanto el usuario guarde el formulario. `null` si no había o no se pudo traer.
     */
    val imagenDelBorrador: ByteArray? = null,

    /** Recetas marcadas como favoritas (021), para `Pantalla.Favoritas`. */
    val favoritas: List<ResumenDeReceta> = emptyList(),

    /**
     * Índice de la foto abierta en el visor (022), sobre `receta.fotos`. `null`
     * significa que el visor está cerrado: es un overlay sobre la ficha, no una
     * pantalla a la que se navega.
     */
    val fotoAbierta: Int? = null,

    /** Receta que se está editando, ya cargada. */
    val recetaAEditar: RespuestaDeReceta? = null,

    /**
     * Recetas ya denunciadas en esta sesión, para no volver a ofrecerlo.
     *
     * Solo en memoria: el servidor ya impide la denuncia repetida, así que esto
     * es cortesía con el usuario, no una regla. Al reabrir la aplicación se
     * vuelve a ofrecer, y denunciar otra vez no hace daño.
     */
    val denunciadas: Set<String> = emptySet(),

    /** Quién ha iniciado sesión y cuánto tiene dentro. Lo usa la pantalla de Ajustes. */
    val identidad: RespuestaDeIdentidad? = null,

    /**
     * Cuándo se guardó el recetario que se está viendo (031), si es una copia sin
     * conexión y no lo que acaba de traer la red. `null` en el caso normal.
     */
    val cacheDelRecetario: Long? = null,

    /** Lo mismo que [cacheDelRecetario], pero para la receta abierta. */
    val cacheDeLaFicha: Long? = null,

    /**
     * El `.zip` de "Descargar mis datos" (019), recién llegado. Es un evento de
     * un solo uso: la pantalla lo consume —lo escribe a disco y ofrece
     * compartirlo— y lo limpia con [AppViewModel.datosDescargadosConsumidos],
     * para no repetir el guardado si la pantalla se vuelve a dibujar.
     */
    val datosDescargados: ByteArray? = null,
    val descargandoDatos: Boolean = false
)

class AppViewModel(private val api: ClienteDeApi, private val cache: AlmacenLocal) : ViewModel() {

    private val _estado = MutableStateFlow(
        EstadoDeLaApp(pantalla = if (api.haySesion()) Pantalla.Recetario else Pantalla.Sesion)
    )

    val estado: StateFlow<EstadoDeLaApp> = _estado.asStateFlow()

    init {
        if (api.haySesion()) cargarRecetario()
    }

    // ------------------------------------------------------------ Sesión

    fun iniciarSesion(correo: String, contrasena: String) {
        lanzar {
            when (val resultado = api.iniciarSesion(correo.trim(), contrasena)) {
                is Resultado.Correcto -> {
                    _estado.update { it.copy(pantalla = Pantalla.Recetario, error = null, aviso = null) }
                    cargarRecetario()
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun cerrarSesion() {
        api.cerrarSesion()

        // Sin esto, otra cuenta que entrara después en el mismo dispositivo vería
        // sin red el recetario de quien lo usó antes (031).
        cache.limpiar()

        _estado.value = EstadoDeLaApp(pantalla = Pantalla.Sesion)
    }

    private fun volverAlInicioDeSesion(aviso: String?) {
        _estado.value = EstadoDeLaApp(
            pantalla = Pantalla.Sesion,
            aviso = aviso ?: "Tu sesión ha caducado. Vuelve a entrar."
        )
    }

    // ------------------------------------------------------------ Cuenta

    fun irAlAlta() = _estado.update { it.copy(pantalla = Pantalla.Alta, error = null, aviso = null) }

    fun irARecuperarContrasena() =
        _estado.update { it.copy(pantalla = Pantalla.RecuperarContrasena, error = null, aviso = null) }

    fun volverAlLogin() =
        _estado.update { it.copy(pantalla = Pantalla.Sesion, error = null, aviso = null) }

    /** Cuántas recetas y fotos hay dentro, para decir qué se pierde antes de borrar. */
    fun cargarResumenDeLaCuenta() {
        lanzar {
            when (val resultado = api.yo()) {
                is Resultado.Correcto -> _estado.update { it.copy(identidad = resultado.valor) }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /**
     * Descarga el `.zip` con todo lo que el producto guarda de la cuenta (019).
     * Guardarlo y ofrecer compartirlo es cosa de la pantalla, que tiene el
     * `Context` de Android que este `ViewModel` no debe tocar: aquí solo se
     * trae los bytes y se deja el evento en [EstadoDeLaApp.datosDescargados].
     */
    fun descargarMisDatos() {
        _estado.update { it.copy(descargandoDatos = true, error = null) }

        lanzar {
            when (val resultado = api.descargarMisDatos()) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(datosDescargados = resultado.valor, descargandoDatos = false)
                }
                is Resultado.Fallo -> _estado.update {
                    it.copy(error = resultado.mensaje, descargandoDatos = false)
                }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /** La pantalla ya ha escrito el archivo a disco: se limpia para no repetirlo. */
    fun datosDescargadosConsumidos() = _estado.update { it.copy(datosDescargados = null) }

    fun borrarMiCuenta(contrasena: String) {
        lanzar {
            when (val resultado = api.borrarMiCuenta(contrasena)) {
                is Resultado.Correcto -> {
                    // La cuenta ya no existe: el testigo que queda apunta a nada,
                    // y lo mismo la copia sin conexión (031).
                    api.cerrarSesion()
                    cache.limpiar()
                    _estado.value = EstadoDeLaApp(
                        pantalla = Pantalla.Sesion,
                        aviso = "Tu cuenta se ha borrado."
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun solicitarAlta(correo: String) = pedirYAvisar { api.solicitarAlta(correo.trim()) }

    fun solicitarContrasena(correo: String) = pedirYAvisar { api.solicitarContrasena(correo.trim()) }

    /**
     * Cambiar la contraseña con la sesión iniciada (023). Se queda en Ajustes,
     * igual que en la web: es una sección más de esa pantalla, no un sitio aparte.
     */
    fun cambiarContrasena(contrasenaActual: String, contrasenaNueva: String) {
        lanzar {
            when (val resultado = api.cambiarContrasena(contrasenaActual, contrasenaNueva)) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(aviso = resultado.valor.ifBlank { "Contraseña cambiada." }, error = null)
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /**
     * Cierra todas las sesiones abiertas, incluida esta (035). Al tener éxito se
     * limpia también la sesión local: el testigo que queda ya no vale en el
     * servidor, igual que tras borrar la cuenta.
     */
    fun cerrarTodasLasSesiones() {
        lanzar {
            when (val resultado = api.cerrarTodasLasSesiones()) {
                is Resultado.Correcto -> {
                    api.cerrarSesion()
                    cache.limpiar()
                    _estado.value = EstadoDeLaApp(
                        pantalla = Pantalla.Sesion,
                        aviso = "Sesión cerrada en todos los dispositivos."
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /** Se envía con el correo de la cuenta, que pone el servidor (032). */
    fun enviarSugerencia(texto: String, tipo: String? = null) {
        lanzar {
            when (val resultado = api.enviarSugerencia(texto, tipo)) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(aviso = "Gracias. La hemos recibido.", error = null)
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /**
     * Llega desde el enlace del correo. El token viaja en la dirección; la
     * contraseña se manda después, en el cuerpo de la petición.
     */
    fun abrirEnlaceDeCorreo(token: String, esAlta: Boolean) {
        _estado.value = EstadoDeLaApp(
            pantalla = Pantalla.ElegirContrasena(token, esAlta)
        )
    }

    fun elegirContrasena(token: String, contrasena: String, esAlta: Boolean) {
        lanzar {
            val resultado =
                if (esAlta) api.completarAlta(token, contrasena)
                else api.restablecerContrasena(token, contrasena)

            when (resultado) {
                is Resultado.Correcto -> _estado.value = EstadoDeLaApp(
                    pantalla = Pantalla.Sesion,
                    aviso = resultado.valor.ifBlank { "Listo. Ya puedes iniciar sesión." }
                )
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    private fun pedirYAvisar(bloque: suspend () -> Resultado<String>) {
        lanzar {
            when (val resultado = bloque()) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(aviso = resultado.valor, error = null)
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    // ----------------------------------------------------------- Navegar

    fun irAlRecetario() {
        _estado.update {
            it.copy(
                pantalla = Pantalla.Recetario,
                error = null,
                aviso = null,
                receta = null,
                // Una receta que se cree después se abre desde el formulario, no
                // desde un listado: sin esto heredaría el origen de la última.
                origenDeLaFicha = Pantalla.Recetario,
                borrador = null,
                origenDelBorrador = null,
                recetaAEditar = null
            )
        }
        cargarRecetario()
    }

    /**
     * Abre «Buscar» en limpio: sin nada escrito y sin resultados.
     *
     * Es la entrada desde la cabecera del recetario. Volver de una receta a la
     * búsqueda que la enseñó es [volverALaBusqueda], que lo conserva todo.
     */
    fun irABuscar() =
        _estado.update {
            it.copy(
                pantalla = Pantalla.Busqueda,
                error = null,
                receta = null,
                criterios = CriteriosDeBusqueda(),
                criteriosBuscados = null,
                resultados = null,
                hayMasResultados = false
            )
        }

    private fun volverALaBusqueda() =
        _estado.update { it.copy(pantalla = Pantalla.Busqueda, error = null, aviso = null, receta = null) }

    /**
     * Lo que hacen el botón «atrás» del sistema y «‹ Volver» (053).
     *
     * El visor de fotos es un overlay sobre la ficha: si está abierto, se cierra
     * y no se va a ningún sitio. Adónde se vuelve lo dice [pantallaAnterior].
     */
    fun atras() {
        val estado = _estado.value

        if (estado.fotoAbierta != null) {
            cerrarFoto()
            return
        }

        when (val anterior = estado.pantallaAnterior(api.haySesion())) {
            Pantalla.Recetario -> irAlRecetario()
            Pantalla.Busqueda -> volverALaBusqueda()
            Pantalla.Favoritas -> irAFavoritas()
            Pantalla.Sesion -> volverAlLogin()
            is Pantalla.Ficha -> abrirReceta(anterior.recetaId)

            // Sin pantalla anterior no hay nada que hacer: el `BackHandler` no
            // está activo y el sistema cierra la aplicación. El resto no son
            // destinos de «atrás».
            else -> Unit
        }
    }

    fun irAAjustes() =
        _estado.update { it.copy(pantalla = Pantalla.Ajustes, error = null, aviso = null) }

    fun irAFavoritas() {
        _estado.update { it.copy(pantalla = Pantalla.Favoritas, error = null) }
        cargarFavoritas()
    }

    private fun cargarFavoritas() {
        lanzar {
            when (val resultado = api.misFavoritas()) {
                is Resultado.Correcto -> _estado.update { it.copy(favoritas = resultado.valor) }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun irACrearReceta() =
        _estado.update {
            it.copy(
                pantalla = Pantalla.Formulario(),
                error = null,
                aviso = null,
                borrador = null,
                origenDelBorrador = null,
                imagenDelBorrador = null,
                importadoDeFoto = false,
                recetaAEditar = null
            )
        }

    fun irAEditarReceta(receta: RespuestaDeReceta) =
        _estado.update {
            it.copy(
                pantalla = Pantalla.Formulario(receta.id),
                error = null,
                aviso = null,
                recetaAEditar = receta,
                borrador = null,
                imagenDelBorrador = null,
                importadoDeFoto = false
            )
        }

    fun abrirReceta(id: String, raciones: Int? = null) {
        _estado.update {
            it.copy(
                pantalla = Pantalla.Ficha(id),
                // Solo un listado es un origen. Cambiar raciones o guardar una
                // edición vuelven a pasar por aquí desde la ficha o el
                // formulario, y ahí se conserva el que había.
                origenDeLaFicha = when (it.pantalla) {
                    Pantalla.Recetario, Pantalla.Busqueda, Pantalla.Favoritas -> it.pantalla
                    else -> it.origenDeLaFicha
                },
                receta = if (raciones == null) null else it.receta,
                error = null,
                aviso = null,
                fotoAbierta = if (raciones == null) null else it.fotoAbierta,
                cacheDeLaFicha = if (raciones == null) null else it.cacheDeLaFicha
            )
        }

        lanzar {
            when (val resultado = api.receta(id, raciones)) {
                is Resultado.Correcto -> {
                    // Solo se guarda la versión sin escalar: es la que tiene
                    // sentido volver a enseñar sin red (031). Un escalado no se
                    // guarda ni se sirve desde caché (ver spec, "qué NO se puede
                    // hacer sin conexión").
                    if (raciones == null) cache.guardarReceta(resultado.valor)

                    _estado.update {
                        it.copy(
                            receta = resultado.valor,
                            racionesMostradas = resultado.valor.racionesMostradas,
                            cacheDeLaFicha = null
                        )
                    }
                }
                is Resultado.Fallo -> {
                    val cacheada = if (raciones == null) cache.leerReceta(id) else null

                    if (cacheada != null) {
                        _estado.update {
                            it.copy(
                                receta = cacheada.receta,
                                racionesMostradas = cacheada.receta.racionesMostradas,
                                cacheDeLaFicha = cacheada.guardadoEl
                            )
                        }
                    } else {
                        _estado.update { it.copy(error = resultado.mensaje) }
                    }
                }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /**
     * Ajusta las cantidades a otro número de comensales.
     *
     * Se parte siempre de la receta guardada, nunca de lo ya escalado: encadenar
     * redondeos acumularía error (ver feature 010).
     */
    fun ajustarRaciones(raciones: Int) {
        val id = (_estado.value.pantalla as? Pantalla.Ficha)?.recetaId ?: return

        if (raciones in 1..100) abrirReceta(id, raciones)
    }

    // ------------------------------------------------------------ Datos

    /** Filtra «Mi recetario» por tipo de plato; `null` vuelve a enseñarlas todas. */
    fun filtrarRecetario(tipo: String?) = _estado.update { it.copy(tipoDelRecetario = tipo) }

    fun cargarRecetario() {
        lanzar {
            when (val resultado = api.misRecetas()) {
                is Resultado.Correcto -> {
                    cache.guardarRecetario(resultado.valor)
                    _estado.update { it.copy(recetas = resultado.valor, error = null, cacheDelRecetario = null) }
                }
                is Resultado.Fallo -> {
                    val cacheado = cache.leerRecetario()

                    if (cacheado != null) {
                        _estado.update {
                            it.copy(recetas = cacheado.recetas, error = null, cacheDelRecetario = cacheado.guardadoEl)
                        }
                    } else {
                        _estado.update { it.copy(error = resultado.mensaje) }
                    }
                }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /** Guarda lo escrito en el formulario de «Buscar». No busca. */
    fun cambiarCriterios(criterios: CriteriosDeBusqueda) = _estado.update { it.copy(criterios = criterios) }

    /**
     * Busca con lo escrito en el formulario ([EstadoDeLaApp.criterios]).
     *
     * @param cargarMas Si es la página siguiente (029) en vez de una búsqueda
     *   nueva: añade a `estado.resultados` en lugar de sustituirlo, y pide desde
     *   cuántos resultados ya hay **con los criterios de esa búsqueda**, no con
     *   lo que haya ahora en el formulario (053). Cambiar cualquier campo y
     *   volver a pulsar "Buscar" es una búsqueda nueva, nunca esto.
     */
    fun buscar(cargarMas: Boolean = false) {
        val estado = _estado.value
        val criterios = (if (cargarMas) estado.criteriosBuscados else null) ?: estado.criterios
        val desde = if (cargarMas) estado.resultados?.size ?: 0 else 0

        fun lista(texto: String) = texto.split(',').map { it.trim() }.filter { it.isNotEmpty() }

        if (!cargarMas) _estado.update { it.copy(criteriosBuscados = criterios) }

        lanzar {
            when (
                val resultado = api.buscar(
                    criterios.nombre,
                    lista(criterios.ingredientes),
                    criterios.tipo.ifBlank { null },
                    lista(criterios.etiquetas),
                    lista(criterios.tengo),
                    desde,
                    criterios.tiempoMaximo.toIntOrNull()
                )
            ) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(
                        resultados = if (cargarMas) {
                            (it.resultados ?: emptyList()) + resultado.valor.resultados
                        } else {
                            resultado.valor.resultados
                        },
                        hayMasResultados = resultado.valor.hayMas,
                        error = null
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    // -------------------------------------------------------- Escritura

    fun guardarReceta(peticion: PeticionDeReceta, recetaId: String?) {
        lanzar {
            val resultado =
                if (recetaId == null) {
                    when (val creada = api.crearReceta(peticion)) {
                        is Resultado.Correcto -> {
                            // La foto importada (027) no viaja con la receta: el
                            // servidor no la guarda hasta que la receta existe, así
                            // que se sube justo ahora, con el mismo endpoint que
                            // una foto elegida a mano.
                            _estado.value.imagenDelBorrador?.let { api.subirFoto(creada.valor.id, it) }

                            abrirReceta(creada.valor.id)
                            return@lanzar
                        }
                        is Resultado.Fallo -> Resultado.Fallo(creada.mensaje)
                        Resultado.SesionCaducada -> Resultado.SesionCaducada
                    }
                } else {
                    api.actualizarReceta(recetaId, peticion)
                }

            when (resultado) {
                is Resultado.Correcto -> abrirReceta(recetaId!!)
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun borrarReceta(id: String) {
        lanzar {
            when (val resultado = api.borrarReceta(id)) {
                is Resultado.Correcto -> irAlRecetario()
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun cambiarVisibilidad(id: String, publicar: Boolean) {
        lanzar {
            val resultado = if (publicar) api.publicar(id) else api.despublicar(id)

            when (resultado) {
                is Resultado.Correcto -> {
                    _estado.update {
                        it.copy(
                            aviso = if (publicar) "Receta compartida: ya pueden verla otros usuarios."
                            else "Receta retirada: vuelve a ser solo tuya."
                        )
                    }
                    recargarFicha(id)
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun denunciar(recetaId: String, motivo: String, comentario: String?) {
        lanzar {
            when (val resultado = api.denunciar(recetaId, motivo, comentario)) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(
                        aviso = "Gracias. Hemos recibido tu aviso y lo revisaremos.",
                        denunciadas = it.denunciadas + recetaId
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /** Marca o desmarca la receta abierta como favorita (021). */
    fun cambiarFavorita(recetaId: String, marcar: Boolean) {
        lanzar {
            val resultado = if (marcar) api.marcarFavorita(recetaId) else api.desmarcarFavorita(recetaId)

            when (resultado) {
                is Resultado.Correcto -> recargarFicha(recetaId)
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    // ------------------------------------------------------------- Visor

    /** Abre el visor (022) sobre la foto de ese índice en `receta.fotos`. */
    fun abrirFoto(indice: Int) = _estado.update { it.copy(fotoAbierta = indice) }

    fun cerrarFoto() = _estado.update { it.copy(fotoAbierta = null) }

    fun fotoAnterior() {
        val total = _estado.value.receta?.fotos?.size ?: return
        _estado.update { it.copy(fotoAbierta = it.fotoAbierta?.let { i -> (i - 1 + total) % total }) }
    }

    fun fotoSiguiente() {
        val total = _estado.value.receta?.fotos?.size ?: return
        _estado.update { it.copy(fotoAbierta = it.fotoAbierta?.let { i -> (i + 1) % total }) }
    }

    /** Elige la foto abierta como portada (025). El visor se queda abierto: tiene sentido seguir mirándola. */
    fun hacerPortada(recetaId: String, fotoId: String) {
        lanzar {
            when (val resultado = api.elegirPortada(recetaId, fotoId)) {
                is Resultado.Correcto -> recargarFicha(recetaId)
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun subirFoto(recetaId: String, contenido: ByteArray) {
        lanzar {
            when (val resultado = api.subirFoto(recetaId, contenido)) {
                is Resultado.Correcto -> {
                    _estado.update { it.copy(aviso = "Foto añadida.") }
                    recargarFicha(recetaId)
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    fun borrarFoto(recetaId: String, fotoId: String) {
        lanzar {
            when (val resultado = api.borrarFoto(recetaId, fotoId)) {
                is Resultado.Correcto -> recargarFicha(recetaId)
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    private suspend fun recargarFicha(id: String) {
        when (val resultado = api.receta(id)) {
            is Resultado.Correcto -> _estado.update {
                it.copy(receta = resultado.valor, racionesMostradas = resultado.valor.racionesMostradas)
            }
            is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
            Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
        }
    }

    // --------------------------------------------------------- Importar

    fun importar(direccion: String) {
        lanzar {
            when (val resultado = api.importar(direccion.trim())) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(
                        borrador = aBorrador(resultado.valor),
                        origenDelBorrador = resultado.valor.origen,
                        imagenDelBorrador = resultado.valor.imagen,
                        importadoDeFoto = false,
                        error = null
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    /** Mismo borrador que `importar`, pero desde una foto (041/044) en vez de una URL. */
    fun importarDesdeFoto(contenido: ByteArray) {
        lanzar {
            when (val resultado = api.importarDesdeFoto(contenido)) {
                is Resultado.Correcto -> _estado.update {
                    it.copy(
                        borrador = aBorrador(resultado.valor),
                        origenDelBorrador = resultado.valor.origen,
                        imagenDelBorrador = resultado.valor.imagen,
                        importadoDeFoto = true,
                        error = null
                    )
                }
                is Resultado.Fallo -> _estado.update { it.copy(error = resultado.mensaje) }
                Resultado.SesionCaducada -> volverAlInicioDeSesion(null)
            }
        }
    }

    private fun aBorrador(importada: RespuestaDeImportacion) = PeticionDeReceta(
        nombre = importada.nombre,

        // El tipo de plato no se adivina: lo elige el usuario en el formulario.
        tipoDePlato = "PlatoPrincipal",
        elaboracion = importada.elaboracion,
        ingredientes = importada.ingredientes,
        raciones = importada.raciones
    )

    // ------------------------------------------------------------ Fotos

    /**
     * Pide la miniatura a la API; si trae bytes, los guarda para poder repetirlos
     * sin red (031). Si falla, recurre a lo guardado antes de rendirse.
     *
     * Sin fotos a tamaño completo: el alcance de la 031 es solo texto y
     * miniaturas, así que [foto] no pasa por aquí.
     */
    suspend fun miniatura(recetaId: String, fotoId: String): ByteArray? {
        val bytes = api.miniatura(recetaId, fotoId)

        if (bytes != null) {
            cache.guardarMiniatura(recetaId, fotoId, bytes)
            return bytes
        }

        return cache.leerMiniatura(recetaId, fotoId)
    }

    /**
     * La foto grande de la ficha (052): la mediana y, si no llega, la miniatura.
     *
     * La mediana no se guarda en el dispositivo: la 031 acotó la copia sin
     * conexión a texto y miniaturas. Por eso el repliegue pasa por [miniatura],
     * que sí sabe recurrir a lo guardado: sin red, una receta ya vista enseña su
     * portada algo borrosa en vez de un hueco.
     */
    suspend fun portada(recetaId: String, fotoId: String): ByteArray? =
        api.mediana(recetaId, fotoId) ?: miniatura(recetaId, fotoId)

    suspend fun foto(recetaId: String, fotoId: String): ByteArray? = api.foto(recetaId, fotoId)

    fun limpiarAviso() = _estado.update { it.copy(aviso = null, error = null) }

    private fun lanzar(bloque: suspend () -> Unit) {
        viewModelScope.launch {
            _estado.update { it.copy(cargando = true) }
            try {
                bloque()
            } finally {
                _estado.update { it.copy(cargando = false) }
            }
        }
    }
}
