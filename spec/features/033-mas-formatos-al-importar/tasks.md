# 033 · Más formatos al importar — Tareas

## Dependencias

- [x] `AngleSharp` 1.5.0 en `Recetas.Aplicacion.csproj`, con el comentario
      de CVE-2026-54570.

## Aplicación

- [x] `LectorDeRecetaEnMicrodatos`.
- [x] `LectorDeRecetaEnRdfa`.
- [x] `ImportarReceta` encadena los tres lectores.

## Pruebas

- [x] `LectorDeRecetaEnMicrodatosTests` — receta completa, ingredientes
      partidos, `HowToStep` anidado, `itemscope` ajeno no contamina, página
      sin receta. Sabotaje verificado en el filtro de alcance (`DuenoDe`).
- [x] `LectorDeRecetaEnRdfaTests` — mismos casos, más un tipo con prefijo
      (`schema:Recipe`). Mismo sabotaje verificado.
- [x] `ImportarRecetaTests` — reconoce microdatos, reconoce RDFa, prioridad
      JSON-LD sobre microdatos cuando coinciden en la misma página.

## Cierre

- [x] `dotnet test --filter "Categoria!=Integracion"` en verde (todos los
      proyectos: 209+213+81+17+28+2 pruebas).
- [x] `CLAUDE.md` — no hacía falta: no cambia ningún endpoint ni
      comportamiento observable desde fuera de `ImportarReceta`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`, y
      dejar la parte de JavaScript (todavía pendiente) como entrada propia.
