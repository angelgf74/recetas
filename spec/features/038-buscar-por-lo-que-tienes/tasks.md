# 038 · Buscar por lo que tienes — Tareas

## Dominio

- [x] `CriteriosDeBusqueda.Tengo` + `Crear(..., tengo: ...)`.
- [x] `ResultadoDeBusqueda` (nuevo record).
- [x] `IRepositorioDeRecetas.BuscarAsync` devuelve `ResultadoDeBusqueda`.

## Infraestructura

- [x] `RepositorioDeRecetasEf.BuscarAsync` — orden condicional por
      faltantes, `Include` condicional, recuento tras materializar.
- [x] **Validado contra PostgreSQL real** que la subconsulta traduce.
      Resultado: **traduce sin problemas**, a la primera, en las 6 pruebas
      de integración nuevas (`Tengo_*`). No hizo falta el plan B de dos
      consultas que anotaba `plan.md`.

## Aplicación

- [x] `GestionDeRecetas.BuscarAsync` — tipo de retorno actualizado.

## Contratos

- [x] `ResumenDeReceta` — `IngredientesQueFaltan`/`IngredientesTotales`.

## API

- [x] `RecetasEndpoints.BuscarAsync` — lee `tengo` repetible.
- [x] `AResumen` — parámetros nuevos, solo rellenos desde `BuscarAsync`.

## Web

- [x] `ClienteDeApi.BuscarAsync` — parámetro `tengo`.
- [x] `Buscar.razor` — campo nuevo, muestra "Te faltan N de M".

## Android

- [x] `Contratos.kt` — campos nuevos en `ResumenDeReceta`.
- [x] `ClienteDeApi.kt` — `buscar(tengo = ...)`.
- [x] `AppViewModel.kt` — `buscar(tengo: String, ...)`.
- [x] `Pantallas.kt` — campo nuevo en `PantallaDeBusqueda`, texto en
      `ListaDeRecetas`.

## Documentación

- [x] `spec/features/006-busqueda-multicriterio/spec.md` — apuntado que
      "ordenar por relevancia" ya no está sin resolver del todo: existe un
      orden concreto (038), aunque no es "relevancia" general.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.

## Pruebas

- [x] Sin test unitario aparte para `CriteriosDeBusqueda.Crear`: mismo
      precedente que `Ingredientes`/`Etiquetas`, que tampoco lo tienen —la
      normalización en sí (`TextoParaBusqueda.Normalizar`) ya está cubierta
      en `TextoParaBusquedaTests.cs`, y el `Crear` se ejercita de extremo a
      extremo en `BusquedaTests`.
- [x] `Recetas.Api.Tests` (`BusquedaTests`, integración) —
  - Sin "Lo que tienes", mismo orden y mismo `ResumenDeReceta` que hoy
    (los dos campos nuevos vienen `null`). Cubierto por
    `SinTengo_LosDosCamposNuevosVienenNulos` y por las 18 pruebas
    preexistentes, ninguna tocada, en verde.
  - Con ingredientes marcados, ordena por menos faltantes primero.
    Cubierto por `Tengo_OrdenaPorMenosFaltantesPrimero`.
  - El recuento (`IngredientesQueFaltan`/`Totales`) es correcto. Cubierto
    por `Tengo_DiceCuantosFaltanYElTotal`.
  - Una receta a la que le falta todo sigue apareciendo, la última.
    Cubierto en el mismo test de orden.
  - Coincide por subcadena ("tomate" encuentra "tomates"). Cubierto por
    `Tengo_PorSubcadena_TomateEncuentraTomates`.
  - Se combina con el filtro Y de "Ingredientes" sin romperlo. Cubierto
    por `Tengo_SeCombinaConElFiltroYDeIngredientes`.
  - La paginación con el orden nuevo no repite ni salta resultados.
    Cubierto por `Tengo_Paginacion_NoRepiteNiSalta`.
  - **Sabotaje verificado**: invertido el orden (`OrderBy` →
    `OrderByDescending`), `Tengo_OrdenaPorMenosFaltantesPrimero` cae;
    revertido, vuelve a pasar junto con las otras 23 pruebas de
    `BusquedaTests` (24/24 en verde).
- [x] `dotnet test` en verde (con Docker).
- [x] `gradlew test` en verde.

## Cierre

- [ ] Probado en pantalla — **no completado**: la cobertura de integración
      contra PostgreSQL real ejercita el mismo camino HTTP que los tres
      clientes, y los tres compilan/pasan sus pruebas. Ver la nota en
      `spec.md`.
