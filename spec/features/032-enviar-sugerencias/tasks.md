# 032 · Enviar sugerencias — Tareas

## Dominio

- [x] `IEnviadorDeSugerencias`.

## Contratos

- [x] `PeticionDeSugerencia`.

## Aplicación

- [x] `EnviarSugerencia`, `ResultadoDeSugerencia`. Registrado en
      `InyeccionDeDependencias.AnadirAplicacion` — sin esto, Minimal API
      no sabe resolver el caso de uso y el endpoint revienta al arrancar
      ("Failure to infer one or more parameters"), comprobado de primera
      mano al olvidarlo la primera vez.

## Infraestructura

- [x] `OpcionesDeSugerencias`.
- [x] `EnviadorDeSugerenciasHttp`.
- [x] `EnviadorDeSugerenciasDeConsola`.
- [x] Registro en `InyeccionDeDependencias` (mismo patrón que `AnadirCorreo`).

## API

- [x] `SugerenciasEndpoints` — `POST /sugerencias`. Valida el texto a
      mano en el endpoint: las anotaciones de `PeticionDeSugerencia` no
      se aplican solas en Minimal API sin una entidad de dominio detrás.
- [x] `LimitesDePeticiones.Sugerencia`.
- [x] Registro en `Program.cs`.

## Web

- [x] `ClienteDeApi.EnviarSugerenciaAsync`.
- [x] Sección en `MiCuenta.razor`.

## Android

- [x] `ClienteDeApi.enviarSugerencia`.
- [x] `AppViewModel.enviarSugerencia`.
- [x] Sección en `PantallaDeAjustes`.

## Pruebas

- [x] `EnviadorDeSugerenciasEspia` (test double, con fallo simulable).
- [x] `SugerenciasTests` (integración): éxito manda `aplicacion`/`email`/`texto`
      correctos; sin sesión, `401`; texto vacío o demasiado largo, `400`;
      fallo del enviador, `502` con mensaje, no `204`. Sabotaje
      verificado en el camino de fallo.
- [x] `ClienteDeApiTests` (Android): manda el texto y ningún correo;
      traduce el fallo del gestor a un mensaje.

## Cierre

- [x] `dotnet test` en verde (todos los proyectos).
- [x] `gradlew test` y `gradlew assembleDebug` en verde.
- [ ] Probado en pantalla — **no completado**: el automatismo de
      navegador no pudo capturar la página Blazor WASM tras varios
      intentos; no se insistió en bucle. Ver la nota en `spec.md`.
- [x] `CLAUDE.md` y `roadmap.md`.
- [x] `appsettings.Example.json` y `deploy/README.md` con la sección
      `Sugerencias` nueva.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.

## Pendiente para el usuario

- **Activar `Sugerencias:UsarServicioReal` en producción** cuando se
  quiera que las sugerencias lleguen de verdad al gestor externo. Por
  defecto queda en `false` (adaptador de consola), a propósito: no se ha
  tocado la configuración del servidor real desde aquí.
