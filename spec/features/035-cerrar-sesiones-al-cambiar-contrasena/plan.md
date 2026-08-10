# 035 · Cerrar sesiones al cambiar la contraseña — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Un contador (`VersionDeCredenciales`) en `Usuario`, metido en el JWT al
emitirlo y comprobado contra la base de datos en `JwtBearerEvents.OnTokenValidated`,
un único punto que cubre todos los endpoints protegidos sin tocarlos uno por
uno (todos usan `.RequireAuthorization()`). `Usuario.CambiarContrasena` —ya
compartido por 023 y 008— lo incrementa, así que ambos casos de uso quedan
cubiertos sin tocarlos. Un caso de uso nuevo, `CerrarTodasLasSesiones`, hace
lo mismo sin contraseña de por medio, para el botón manual.

## Implementación

1. **`src/Recetas.Dominio/Usuarios/Usuario.cs`** —
   - Nueva propiedad `VersionDeCredenciales` (`int`, `private set`).
   - `Crear(...)` la inicializa a `1` (nunca `0`: así un claim ausente o a
     `0` nunca coincide por accidente con una cuenta real).
   - `CambiarContrasena` pasa a incrementarla. Se reescribe el comentario
     XML que hoy dice lo contrario ("cambiarla no invalida las sesiones
     abiertas... consecuencia de la 002"): queda al revés.
   - Nuevo método `InvalidarSesiones()` — incrementa
     `VersionDeCredenciales` sin tocar la contraseña. Reutiliza el mismo
     campo para no mantener dos contadores con el mismo propósito. Sin
     parámetro de fecha: nada en esta feature necesita guardar cuándo se
     pulsó, y añadirlo sin uso sería un parámetro especulativo.
2. **`src/Recetas.Infraestructura/Persistencia/Configuraciones/ConfiguracionDeUsuario.cs`**
   — mapea `version_de_credenciales`, `IsRequired()`.
3. **Migración EF** — `dotnet ef migrations add VersionDeCredenciales
   --project src/Recetas.Infraestructura --startup-project src/Recetas.Api`.
   La columna nueva necesita un valor por defecto (`1`) para las filas ya
   existentes: sin eso, el primer JWT que alguien ya tuviera emitido
   compararía contra `0` y fallaría igual que si hubiera cerrado sesión —
   que es exactamente el efecto ya descrito en `spec.md` ("cierra las
   sesiones existentes una vez"), así que es **coherente y no un accidente**,
   pero conviene que la migración lo declare explícitamente
   (`HasDefaultValue(1)` más un `UPDATE` para las filas existentes) en vez
   de dejarlo al valor por defecto de `int` en PostgreSQL.
4. **`src/Recetas.Infraestructura/Seguridad/EmisorDeAccesoJwt.cs`** — nuevo
   claim con `usuario.VersionDeCredenciales.ToString()`. Nombre del claim en
   una constante compartida (`ClaimsPropios.VersionDeCredenciales`, nueva
   clase pequeña en `Recetas.Infraestructura/Seguridad/`) para que
   `Program.cs` la use sin repetir el texto literal.
5. **`src/Recetas.Dominio/Puertos/IRepositorioDeUsuarios.cs`** — nuevo
   método `Task<int?> ObtenerVersionDeCredencialesAsync(Guid id, CancellationToken)`.
   `null` si el usuario no existe (cubre la baja). Deliberadamente **no**
   `BuscarPorIdAsync` seguido de leer la propiedad: eso traería el `Usuario`
   entero —correo, hash de contraseña— en cada petición autenticada de la
   API, para usar un único `int`. Implementación en
   `RepositorioDeUsuariosEf`: `.Where(...).Select(u => (int?)u.VersionDeCredenciales).FirstOrDefaultAsync()`,
   una consulta que solo toca esa columna.
6. **`src/Recetas.Api/Program.cs`** — dentro de `AddJwtBearer`, un
   `Events = new JwtBearerEvents { OnTokenValidated = ... }`:
   - Lee el `Sub` (id) y el claim nuevo del `ClaimsPrincipal` ya validado
     por firma/caducidad.
   - Si falta cualquiera de los dos, o no analiza, `context.Fail(...)` —
     cubre los JWT emitidos antes del despliegue (`spec.md`).
   - Si están, resuelve `IRepositorioDeUsuarios` desde
     `context.HttpContext.RequestServices` (`AddJwtBearer` se configura
     antes de que exista el contenedor de peticiones, así que no se puede
     inyectar por constructor) y compara. Si no coincide, `context.Fail(...)`.
7. **`src/Recetas.Aplicacion/Contrasenas/CerrarTodasLasSesiones.cs`** (nuevo)
   — mismo patrón que `CambiarContrasena.cs` sin la parte de contraseña:
   `BuscarPorIdAsync` → `usuario.InvalidarSesiones()` →
   `usuarios.ActualizarAsync(usuario, cancelacion)`. Sin aviso por correo
   (`spec.md`, fuera de alcance).
8. **`src/Recetas.Api/Endpoints/SesionesEndpoints.cs`** — `POST
   /yo/sesiones/cerrar`, `RequireAuthorization()`. Sin límite de frecuencia
   propio: no hay contraseña que adivinar ni correo que mandar, y llamarlo
   dos veces seguidas no hace más daño que llamarlo una — el propio JWT
   usado para pedirlo deja de valer con la primera.
9. **`src/Recetas.Web/Servicios/ClienteDeApi.cs`** —
   `CerrarTodasLasSesionesAsync()`, `EnviarAsync(HttpMethod.Post, "yo/sesiones/cerrar")`
   (la sobrecarga sin cuerpo que ya existe).
10. **`src/Recetas.Web/Pages/MiCuenta.razor`** — sección nueva "Cerrar
    todas las sesiones", entre "Cambiar mi contraseña" y "Enviar una
    sugerencia". Botón simple (`boton-secundario`, sin `<Confirmacion>`:
    no borra nada, el peor caso es tener que volver a iniciar sesión). Al
    responder bien, igual que `BorrarAsync` ya hace: `Sesion.CerrarAsync()`
    + `Navegacion.NavigateTo(...)` — si no, la pestaña actual seguiría
    pareciendo con sesión hasta la siguiente petición.
11. **Android** —
    - `ClienteDeApi.kt`: `cerrarTodasLasSesiones(): Resultado<Unit>`, mismo
      patrón que `enviarSugerencia`.
    - `AppViewModel.kt`: `cerrarTodasLasSesiones()`, mismo patrón que
      `borrarMiCuenta` en el camino de éxito (`api.cerrarSesion()` +
      `cache.limpiar()` + volver a `Pantalla.Sesion` con aviso).
    - `PantallaDeAjustes.kt`: composable `CerrarTodasLasSesiones`, entre
      `CambiarContrasena` y `EnviarSugerencia`. Botón simple
      (`OutlinedButton`), sin `ConfirmarAccion`: mismo razonamiento que en
      la web.
12. **Documentación** — reescribir los comentarios/specs que hoy describen
    la limitación como no resuelta:
    - `spec/constitution/tech-stack.md`, la línea "Cambiar la contraseña no
      invalida los JWT ya emitidos...".
    - `spec/features/008-recuperar-contrasena/spec.md`, sección "⚠
      Limitación conocida".
    - `spec/features/023-cambiar-contrasena-desde-dentro/spec.md`, "Fuera
      de alcance".
    - `CLAUDE.md` — añadir `POST /yo/sesiones/cerrar` a la lista de
      endpoints, y una nota sobre la versión de credenciales junto a la que
      ya existe sobre JWT sin estado.

## Decisiones

- **Versión de credenciales, no lista de revocación** — ver `spec.md`.
- **Consulta ligera (`ObtenerVersionDeCredencialesAsync`), no
  `BuscarPorIdAsync`** — la comprobación corre en *cada* petición
  autenticada de la API; traer el `Usuario` entero (correo, hash de
  contraseña) para leer un `int` sería trabajo de más multiplicado por
  cada petición del producto entero.
- **Enganchado en `OnTokenValidated`, no en un filtro por endpoint** — hay
  un único punto (`AddJwtBearer`) que ya cubre absolutamente todos los
  endpoints con `.RequireAuthorization()`, así que no hay riesgo de que un
  endpoint nuevo se olvide de la comprobación, al contrario que si viviera
  en un filtro que hubiera que añadir uno por uno.
- **`InvalidarSesiones` como método de dominio propio, no un parámetro de
  `CambiarContrasena`** — mismo criterio que ya sigue el proyecto con
  `RetirarPorModeracion` (020) y `Receta.EscalarA` (026): una operación con
  significado propio no se cuela como una bandera dentro de otra. Aquí
  además `CambiarContrasena` sigue haciendo lo mismo de siempre
  —simplemente ahora ese "siempre" incluye subir el contador—, sin ninguna
  bandera nueva en su firma.
- **Sin límite de frecuencia en `POST /yo/sesiones/cerrar`** — a diferencia
  de cambiar la contraseña (misma superficie que adivinar una contraseña)
  o denunciar (dispara un correo), este endpoint no tiene ningún recurso
  de terceros que proteger ni ninguna credencial que comprobar: el único
  efecto de llamarlo muchas veces seguidas es seguir sin sesión, que ya es
  el efecto de llamarlo una vez.
- **Sin `<Confirmacion>`/`ConfirmarAccion` en el botón manual** — no es una
  acción destructiva de datos (a diferencia de borrar la cuenta): el peor
  caso es volver a escribir la contraseña. Mismo nivel que "Cambiar mi
  contraseña", que tampoco pide confirmación aparte.

## Riesgos

- **Coste de una consulta extra por petición autenticada.** Aceptado y
  razonado en `spec.md`: es una fila por clave primaria, indexada, y el
  coste de no poder cerrar una sesión robada es mayor. Si algún día importa
  medirlo, el punto de partida es este mismo `OnTokenValidated`.
- **Reescribir comentarios que citan esta limitación en varios sitios** —
  si se olvida alguno, queda documentación que se contradice con el
  código. Se listan explícitamente en el paso 12 de la implementación para
  no depender de acordarse.
- **El despliegue cierra todas las sesiones existentes de golpe** — descrito
  y aceptado en `spec.md`. Vale la pena avisar antes de desplegar en
  producción, no porque sea un fallo, sino porque quien lo despliegue no se
  sorprenda si alguien escribe diciendo que "la aplicación le ha cerrado la
  sesión sin motivo" ese mismo día.
