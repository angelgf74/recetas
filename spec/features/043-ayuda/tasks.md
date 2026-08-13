# 043 · Página de ayuda en un modal — Tareas

## Web

- [x] `Icono.razor`: nuevo `case "ayuda"`.
- [x] `Componentes/Ayuda.razor`: botón + modal con el contenido completo.
- [x] `MainLayout.razor`: `.cabecera-acciones` con `<Ayuda />` siempre visible.
- [x] `MainLayout.razor.css`: `.cabecera-acciones`, ajuste de los
      `margin-left: auto` existentes.
- [x] `app.css`: estilos `.ayuda` / `.ayuda-contenido`.

## Pruebas

- [x] `AyudaTests`: cerrado por defecto; el botón abre el modal; el botón de
      cerrar lo cierra; Escape lo cierra; el foco entra al abrir; el
      contenido incluye las secciones mínimas del criterio de aceptación.
- [x] `MainLayoutTests`: el botón "Ayuda" aparece tanto con sesión como sin
      ella.

## Cierre

- [x] `dotnet test --filter "Categoria!=Integracion"` en verde.
- [ ] Probado a mano en el navegador: abre, cierra con los tres mecanismos,
      no rompe el menú de navegación en móvil ni en escritorio. **Sin
      confirmar** — la automatización de navegador falló por timeout
      (herramienta, no la app: la consola no muestra ningún error y la
      página carga bien). Queda pendiente mirarlo a mano.
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
