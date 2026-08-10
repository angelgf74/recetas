# 039 · Tiempo de preparación buscable — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Copiar el patrón exacto de `Receta.Raciones` (010) para el campo —opcional,
mismo estilo de validación con rango— y el patrón de `TipoDePlato` (006)
para el filtro de búsqueda —`if (criterios.X is { } valor) consulta.Where(...)`—,
con la diferencia de que el filtro es una comparación `<=`, no `==`.

## Implementación

1. **`src/Recetas.Dominio/Recetas/Receta.cs`** —
   - `TiempoDePreparacionMinimo = 1`, `TiempoDePreparacionMaximo = 600`
     (10 horas: alto pero finito, para cubrir guisos y marinados largos sin
     dejar el campo sin tope).
   - Propiedad `int? TiempoDePreparacion { get; private set; }`.
   - `Crear`/`Actualizar` ganan `int? tiempoDePreparacion = null` al final,
     validado con `ValidarTiempoDePreparacion` (mismo cuerpo que
     `ValidarRaciones`, con las constantes nuevas).
2. **`src/Recetas.Infraestructura/Persistencia/Configuraciones/ConfiguracionDeReceta.cs`**
   — `.Property(receta => receta.TiempoDePreparacion).HasColumnName("tiempo_de_preparacion")`,
   sin `.IsRequired()`.
3. **Migración** — `dotnet ef migrations add TiempoDePreparacion`.
4. **`src/Recetas.Dominio/Recetas/CriteriosDeBusqueda.cs`** — nuevo
   `TiempoMaximo` (`int?`), sin normalizar (es un número). `Crear` gana el
   parámetro.
5. **`src/Recetas.Infraestructura/Persistencia/RepositorioDeRecetasEf.cs`**
   — junto al filtro de `TipoDePlato`:
   ```csharp
   if (criterios.TiempoMaximo is { } tiempoMaximo)
   {
       consulta = consulta.Where(receta =>
           receta.TiempoDePreparacion != null && receta.TiempoDePreparacion <= tiempoMaximo);
   }
   ```
6. **`src/Recetas.Aplicacion/Recetas/GestionDeRecetas.cs`** —
   `DatosDeReceta` gana `int? TiempoDePreparacion = null`; se pasa a
   `Receta.Crear`/`receta.Actualizar`.
7. **`src/Recetas.Contratos/Recetas/ContratosDeRecetas.cs`** —
   - `PeticionDeReceta.TiempoDePreparacion` (`int?`, `[Range]`), más las
     constantes `TiempoDePreparacionMinimo`/`Maximo` duplicadas (mismo
     patrón que `RacionesMinimas`/`Maximas`, con el mismo test de
     coherencia que las vigila).
   - `RespuestaDeReceta.TiempoDePreparacion` (trailing, `int? = null`).
   - `ResumenDeReceta.TiempoDePreparacion` (trailing, `int? = null`) — a
     diferencia de `Raciones`, sí entra aquí; ver "Decisiones".
8. **`src/Recetas.Api/Endpoints/RecetasEndpoints.cs`** —
   - `TryTraducir`: mismo chequeo de rango que ya hace con `Raciones`
     (líneas 439-443), con las constantes nuevas.
   - `BuscarAsync`: parámetro `int? tiempoMaximo = null` (enlazado solo por
     minimal API, como `raciones` en `ObtenerAsync`: no es repetible, no
     hace falta leerlo de `HttpRequest.Query` a mano). Validado contra las
     constantes antes de construir `CriteriosDeBusqueda`, mismo patrón que
     la validación de `raciones` en `ObtenerAsync` (líneas 283-289).
   - `AResumen`/`ARespuesta`: añaden `receta.TiempoDePreparacion` a la
     construcción — siempre, no solo desde la búsqueda (es una propiedad
     de la receta, no un dato de la consulta como
     `IngredientesQueFaltan`).
9. **Web** —
   - `FormularioDeReceta.razor`: campo nuevo, mismo patrón que "Raciones"
     (`InputNumber`, `ValidationMessage`, texto de ayuda), justo debajo.
   - `FichaDeReceta.razor`: se añade a la línea `.meta` de la cabecera,
     junto al tipo de plato, con un texto tipo "30 min".
   - `Buscar.razor`: campo nuevo "Listo en máximo (minutos)"; cada
     resultado muestra el tiempo si lo tiene.
   - `ClienteDeApi.cs`: `CrearRecetaAsync`/`ActualizarRecetaAsync` ya
     mandan `PeticionDeReceta` entera, así que no cambian de firma; solo
     `BuscarAsync` gana `int? tiempoMaximo = null`.
10. **Android** — mismo patrón que `raciones` en cada archivo:
    `Contratos.kt` (`PeticionDeReceta`, `RespuestaDeReceta`,
    `ResumenDeReceta`), `ClienteDeApi.buscar` (`tiempoMaximo: Int? =
    null`), `PantallasDeEscritura.kt` (campo de texto numérico),
    `Pantallas.kt` (cabecera de ficha, campo de búsqueda, línea de cada
    resultado).

## Decisiones

- **Techo, no rango** — ver `spec.md`.
- **Sí entra en `ResumenDeReceta`, a diferencia de `Raciones`** — es una
  columna propia de `Receta`, ya en memoria en cuanto se lee la fila;
  incluirla no cuesta ninguna consulta ni relación de más, a diferencia de
  `Ingredientes` (que si entrara multiplicaría las filas) o de
  `IngredientesQueFaltan` (038, que exige un `Include` aparte). Y sin
  mostrarlo, un filtro por tiempo sería un botón que ordena algo invisible.
- **`TiempoDePreparacionMaximo = 600` (10 horas)** — igual que el tope de
  raciones (100), es "alto pero finito" para que el campo no sea un hueco
  sin fondo, sin que el motivo sea el mismo (ahí era evitar factores de
  escalado absurdos; aquí es, sencillamente, que una receta que tarda más
  de diez horas ya no es del tipo de cosa que este producto ayuda a
  encontrar con prisa).
- **La comparación excluye lo que no puede confirmar el criterio** — una
  receta sin tiempo declarado no aparece con el filtro puesto. Mismo
  criterio que el resto de la búsqueda: lo que no se puede confirmar, no
  cuenta como que sí.
- **Nada en la importación (011/027/033)** — ver "Fuera de alcance" en
  `spec.md`.

## Riesgos

- **Migrar `tests/Recetas.Aplicacion.Tests/Dobles/DoblesDeRecetas.cs`**
  (el repositorio en memoria) para que reproduzca también el filtro de
  tiempo, si acaba haciendo falta — la 038 dejó anotado que ese doble no
  reproduce `Tengo`, porque nada lo ejercita; se sigue el mismo criterio
  aquí: solo se añade si algún test de `Recetas.Aplicacion.Tests` lo
  necesita.
- **Otro cambio de forma en `ResumenDeReceta`/`RespuestaDeReceta`,
  tercera vez en pocas features (038 añadió dos campos, esta añade uno
  más)** — aceptado: son parámetros posicionales opcionales al final, así
  que ningún constructor existente se rompe.
