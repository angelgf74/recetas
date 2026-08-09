# 030 · Exportar los favoritos — Tareas

## Aplicación

- [x] `DatosDelUsuario.Favoritos`, relleno con `ListarFavoritasAsync`.

## Contratos

- [x] `FavoritoExportado(Nombre, TipoDePlato, EsMia)`.
- [x] `DatosExportados.Favoritos`.

## API

- [x] `SesionesEndpoints.ExportarAsync` construye la lista y la mete en
      `datos.json`.
- [x] `LEEME.txt` actualizado: qué hay en `favoritos`, y la precisión de
      "qué NO hay" (el contenido ajeno, no la referencia).

## Pruebas

- [x] `ExportarDatosTests`: una receta ajena publicada y marcada como
      favorita aparece en `favoritos` con nombre y tipo, sin
      ingredientes ni elaboración (el tipo no los tiene).
- [x] Una receta propia favorita aparece en `favoritos` con `esMia: true`
      y también completa en `recetas`.
- [x] Despublicar la receta ajena favorita la saca de `favoritos` en la
      siguiente exportación.
- [x] Sin favoritos, `favoritos` es una lista vacía, no falta el campo.

## Cierre

- [x] `dotnet test` en verde (671 pruebas, incluidas las 4 nuevas de esta
      feature; sabotaje de `EsMia` comprobado y revertido).
- [x] `CLAUDE.md` y `roadmap.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
