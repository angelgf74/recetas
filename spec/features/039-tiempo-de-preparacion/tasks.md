# 039 · Tiempo de preparación buscable — Tareas

## Dominio

- [x] `Receta.TiempoDePreparacionMinimo`/`Maximo`, propiedad, validación en
      `Crear`/`Actualizar`.
- [x] `CriteriosDeBusqueda.TiempoMaximo` + `Crear(..., tiempoMaximo: ...)`.

## Infraestructura

- [x] `ConfiguracionDeReceta` — columna `tiempo_de_preparacion`.
- [x] Migración EF (`20260810191044_TiempoDePreparacion`).
- [x] `RepositorioDeRecetasEf.BuscarAsync` — filtro `<=`, excluye `null`.
      Sabotaje verificado (invertido a `>=`, cae `TiempoMaximo_DescartaLoMasLento`).

## Aplicación

- [x] `DatosDeReceta.TiempoDePreparacion`, pasado a `Crear`/`Actualizar`.

## Contratos

- [x] `PeticionDeReceta` — campo + constantes + `[Range]`.
- [x] `RespuestaDeReceta`/`ResumenDeReceta` — campo trailing.

## API

- [x] `TryTraducir` — valida el rango.
- [x] `BuscarAsync` — parámetro `tiempoMaximo`, validado.
- [x] `AResumen`/`ARespuesta` — incluyen el campo siempre.

## Web

- [x] `FormularioDeReceta.razor` — campo nuevo (crear/editar/borrador de
      importación, este último siempre en blanco a propósito).
- [x] `FichaDeReceta.razor` — se muestra en la cabecera.
- [x] `Buscar.razor` — campo de filtro + se muestra por resultado.

## Android

- [x] `Contratos.kt` — los tres DTOs (`ResumenDeReceta`, `RespuestaDeReceta`,
      `PeticionDeReceta`).
- [x] `ClienteDeApi.kt` — `buscar(tiempoMaximo = ...)`.
- [x] `PantallasDeEscritura.kt` — campo nuevo.
- [x] `Pantallas.kt` — ficha, búsqueda, listado.

## Documentación

- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`, y
      quitarla de "Ideas nuevas, sin decisión tomada".

## Pruebas

- [x] `CoherenciaDeContratosTests` — mínimo y máximo coinciden entre
      dominio y contratos.
- [x] `Recetas.Dominio.Tests` — `TiempoDePreparacionDeRecetaTests`:
      `Crear`/`Actualizar` validan el rango, admiten `null`, `Actualizar`
      admite volver a `null` y revertir un intento fuera de rango.
- [x] `Recetas.Api.Tests` — `TiempoDePreparacionTests.cs` (7 pruebas:
      crear/editar/rango/ficha/recetario) y ampliación de `BusquedaTests.cs`
      (7 pruebas: filtro, exclusión de lo sin tiempo, recuento en el
      resultado, sin filtro no cambia nada, combinación con
      ingrediente+tengo, `400` con tope inválido).
  - Sabotaje verificado en el filtro (`<=` → `>=`): cae
    `TiempoMaximo_DescartaLoMasLento`; revertido, las 37 pruebas de
    `BusquedaTests` vuelven a pasar.
- [x] `dotnet test` en verde: 780 pruebas .NET
      (226+212+81+19+30+212, dominio/aplicación/infraestructura/
      arquitectura/web/api).
- [x] `gradlew test`/`assembleDebug` en verde.

## Cierre

- [ ] Probado en pantalla — **no completado**: cobertura de integración
      exhaustiva contra PostgreSQL real por el mismo camino HTTP que los
      tres clientes; los tres compilan y pasan sus pruebas. Ver la nota en
      `spec.md`.
