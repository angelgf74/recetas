# 037 · Vista imprimible de una receta — Tareas

## Web

- [x] `Icono.razor` — caso `"imprimir"`.
- [x] `FichaDeReceta.razor` — botón, `ImprimirAsync`, `@inject IJSRuntime Js`.
- [x] `app.css` — bloque `@media print`.

## Pruebas

- [x] `FichaDeRecetaTests.SiempreOfreceImprimir` (propia y ajena).
- [x] `dotnet test` en verde (proyecto `Recetas.Web.Tests` completo).

## Cierre

- [x] Probado en local: creada una cuenta y una receta reales contra la API
      de desarrollo, abierta la ficha en Chrome con la sesión inyectada.
      Confirmado que el botón "Imprimir receta" existe en el DOM, que las
      reglas `@media print` están cargadas con los selectores exactos del
      plan, y que cada selector coincide con un elemento real de la página
      (`.cabecera`, `.favorito`, `.acciones`, `.ingredientes-lista li` ×3,
      `.paso` ×3, `.no-imprimir`). No se pulsó el botón en el navegador
      automatizado para no abrir el diálogo nativo de impresión.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`, y
      quitar "Vista imprimible de una receta" de "Ideas nuevas, sin
      decisión tomada".
