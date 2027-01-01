# 051 · Limpieza tras el rediseño — Tareas

- [x] Test en rojo: la tarjeta con la foto rota pinta lo mismo que la de una receta sin foto.
- [x] Test de lo que no debe cambiar: `FotoDeReceta` sin alternativa sigue avisando del fallo.
- [x] `FotoDeReceta`: parámetro `SiFalla`. `PortadaDeReceta`: el mismo hueco para los dos casos.
- [x] Cabecera: la clase `marca` pasa a `marca-de-la-aplicacion` en `MainLayout.razor` y su CSS.
- [x] `.editorconfig`: las migraciones, código generado.
- [x] `dotnet format` sobre la solución; revisar que solo cambia lo previsto.
- [x] `Program.cs`: `PoliticaDeLaWeb` pasa a `politicaDeLaWeb` (no estaba previsto; ver el plan).
- [x] `dotnet format Recetas.slnx --verify-no-changes` limpio.
- [x] `dotnet test` completo.
- [x] Cabecera vista en un navegador, contra la publicada. La tarjeta con la foto rota queda en el test (ver el plan).
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
