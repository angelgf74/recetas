# 030 · Exportar los favoritos — Plan

## Enfoque

Reutilizar `IRepositorioDeRecetas.ListarFavoritasAsync`, que ya existe
para `GET /recetas/favoritas` (021) y ya aplica el filtro de visibilidad
dentro de la consulta. `ExportarMisDatos` no gana ninguna dependencia
nueva: `recetas` ya está inyectado.

## Implementación

1. **`ExportarMisDatos.DatosDelUsuario`** — campo `Favoritos`
   (`IReadOnlyList<Receta>`), relleno con
   `recetas.ListarFavoritasAsync(usuarioId, cancelacion)`.
2. **`Recetas.Contratos.Cuentas.DatosExportados`** — nuevo tipo
   `FavoritoExportado(string Nombre, string TipoDePlato, bool EsMia)` y
   campo `Favoritos` en `DatosExportados`. Tipo propio del paquete
   exportado, no reutiliza `ResumenDeReceta` de la API: mismo motivo que
   ya vale para `RecetaExportada`, este archivo no debe cambiar de forma
   porque un día cambie una respuesta de la API.
3. **`SesionesEndpoints.ExportarAsync`** — construye la lista de
   `FavoritoExportado` a partir de `datos.Favoritos`, con
   `receta.EsDe(usuarioId)` para `EsMia`. Va a `datos.json` junto a
   `Recetas`, dentro del mismo `DatosExportados`.
4. **`TextoDeAyuda`** (`LEEME.txt`) — añade una línea sobre `favoritos` en
   "Qué hay aquí dentro" y precisa la de "Qué NO hay": de "recetas de
   otras personas" a "el contenido de las recetas de otras personas
   —ingredientes, elaboración, fotos—", porque ahora sí hay una
   referencia a ellas, con matiz.

## Decisiones

- **Nombre y tipo de plato, nada más.** Documentado en la spec: no es ni
  "solo el identificador" (inútil) ni "la receta entera" (contenido
  ajeno). Es lo mismo que ya ve cualquiera con acceso a la receta.
- **Sin filtrar las propias.** Una receta propia marcada como favorita
  aparece en `favoritos` (resumida) y en `recetas` (completa) a la vez.
  Excluirla de una u otra lista complicaría el código para un caso que no
  hace daño: no hay nada que ocultarle a alguien sobre sus propios datos.
- **Reutilizar `ListarFavoritasAsync` tal cual**, no una consulta nueva:
  el filtro de visibilidad que ya prueba la 021 no se reimplementa.

## Riesgos

- **Ninguno nuevo.** La consulta ya existe y ya está probada; esto solo
  cambia qué campos se leen de cada `Receta` devuelta y cómo se
  serializan.
