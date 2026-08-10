# 035 · Cerrar sesiones al cambiar la contraseña — Tareas

## Dominio

- [x] `Usuario.VersionDeCredenciales`, inicializada a `1` en `Crear`.
- [x] `Usuario.CambiarContrasena` la incrementa.
- [x] `Usuario.InvalidarSesiones()` (nuevo método).
- [x] `IRepositorioDeUsuarios.ObtenerVersionDeCredencialesAsync`.

## Infraestructura

- [x] `ConfiguracionDeUsuario` — columna `version_de_credenciales`.
- [x] Migración EF (`VersionDeCredenciales`), con valor por defecto `1`
      para las filas existentes.
- [x] `RepositorioDeUsuariosEf.ObtenerVersionDeCredencialesAsync` — consulta
      ligera, no trae el `Usuario` entero.
- [x] `EmisorDeAccesoJwt` — claim nuevo con la versión.
- [x] `ClaimsPropios` (nombre del claim, compartido con `Program.cs`).

## Aplicación

- [x] `CerrarTodasLasSesiones` (nuevo caso de uso), registrado en
      `InyeccionDeDependencias.AnadirAplicacion`.

## API

- [x] `Program.cs` — `JwtBearerEvents.OnTokenValidated` compara la versión.
      Ojo: el claim `sub` puede llegar remapeado a `ClaimTypes.NameIdentifier`
      — hubo que añadir el mismo fallback que ya usa
      `UsuarioAutenticado.TryObtenerId`, o toda petición autenticada
      (incluidas las que no tenían nada que ver con esta feature) caía en
      `401`. Detectado porque `dotnet test` completo, no solo los tests
      nuevos, se puso en rojo.
- [x] `POST /yo/sesiones/cerrar` en `SesionesEndpoints`.

## Web

- [x] `ClienteDeApi.CerrarTodasLasSesionesAsync`.
- [x] Sección "Cerrar todas las sesiones" en `MiCuenta.razor`.

## Android

- [x] `ClienteDeApi.kt` — `cerrarTodasLasSesiones()`.
- [x] `AppViewModel.kt` — `cerrarTodasLasSesiones()`.
- [x] `PantallaDeAjustes.kt` — composable nuevo.

## Documentación

- [x] `tech-stack.md` — la línea sobre JWT que no invalidan al cambiar la
      contraseña.
- [x] `spec/features/008-recuperar-contrasena/spec.md` — sección de
      limitación conocida.
- [x] `spec/features/023-cambiar-contrasena-desde-dentro/spec.md` — fuera
      de alcance.
- [x] `CLAUDE.md` — endpoint nuevo y nota sobre la versión de credenciales.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.

## Pruebas

- [x] `Recetas.Dominio.Tests` — `Crear` empieza en versión `1`;
      `CambiarContrasena` la incrementa; `InvalidarSesiones` la incrementa
      sin tocar la contraseña; llamarlo dos veces sube dos veces.
- [x] `Recetas.Aplicacion.Tests` — `CerrarTodasLasSesiones` incrementa y
      persiste; usuario inexistente no revienta.
- [x] `Recetas.Api.Tests` (integración, `CerrarSesionesTests`, 7 pruebas) —
  - Cambiar la contraseña invalida un JWT anterior.
  - Restablecer la contraseña, igual.
  - El JWT nuevo (tras iniciar sesión otra vez) funciona.
  - `POST /yo/sesiones/cerrar` invalida el JWT usado para pedirlo.
  - Sin sesión, `401`.
  - Un usuario borrado no puede seguir usando su JWT.
  - Un JWT sin el claim de versión (construido a mano con la misma clave de
    firma de test, simulando uno emitido antes de la 035) no vale.
  - Sabotaje verificado en dos sitios: la comparación de versión (rompe 4
    tests) y el rechazo por claim ausente (rompe 1 test). Revertido ambas
    veces, vuelve a pasar.
- [x] `ClienteDeApiTests` (Android) — `cerrarTodasLasSesiones` manda la
      petición sin cuerpo a la ruta correcta.

## Cierre

- [x] `dotnet test` en verde — todos los proyectos (217+212+17+81+28+193 =
      748 pruebas), incluida integración con Docker.
- [x] `gradlew test` y `gradlew assembleDebug` en verde.
- [ ] Probado en pantalla — **no completado**, mismo precedente que otras
      secciones de `MiCuenta.razor`/`PantallaDeAjustes.kt` sin test de
      interfaz. Ver la nota en `spec.md`.

## Aviso antes de desplegar

- **Desplegar esto cierra todas las sesiones existentes, una vez.** No es
  un fallo (ver `spec.md`, "Efecto del despliegue").
