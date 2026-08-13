---
name: arquitectura-hexagonal-recetas
description: Reglas de dependencia hexagonal y trampas de EF Core de este proyecto. Usar siempre que se lea, escriba o revise código en src/Recetas.Dominio, src/Recetas.Aplicacion o src/Recetas.Infraestructura, o al añadir un proyecto nuevo a la solución.
---

# Arquitectura hexagonal en Recetas

## Regla de dependencias

Las dependencias apuntan siempre hacia dentro: `Api` → `Aplicacion` → `Dominio`; `Infraestructura` implementa puertos del dominio.

- **`Dominio` no puede tener `using` de EF Core, ASP.NET, ni de ningún otro proyecto del repo.** Si hace falta, el diseño está mal — el puerto va en el dominio como interfaz, la implementación en Infraestructura.
- **`Aplicacion` no puede depender de `Infraestructura` ni de `Api`.**
- **`Infraestructura` no puede depender de `Aplicacion` ni de `Api`.**
- `Recetas.Contratos` (los DTOs compartidos entre `Api` y `Web`) no depende de ninguna capa interna.

Esto está vigilado por `tests/Recetas.Arquitectura.Tests` con **dos mecanismos que hay que mantener sincronizados**:

- `ReglaDeDependenciasTests.cs` inspecciona el ensamblado compilado — punto ciego: un paquete NuGet declarado pero sin usar no aparece, porque el compilador no emite esa referencia.
- `ReferenciasDeProyectoTests.cs` lee los `.csproj` directamente, así que sí detecta esa referencia declarada pero no usada.
- `CoherenciaDeContratosTests.cs` vigila los DTOs compartidos.

Al añadir un proyecto nuevo a la solución, extender los tres, no solo uno.

## Dos trampas de EF Core que ya han mordido en este repo

1. **Nunca acceder a `.Valor` de un objeto valor convertido dentro de una consulta LINQ** (ej. `ingrediente.Nombre.Valor`). Compila sin avisar y revienta en tiempo de ejecución con "The LINQ expression could not be translated", que al cliente le llega como un `500` sin contexto. Hay que comparar el objeto valor completo — EF aplica el conversor a los parámetros por su cuenta.

2. **Las entidades con clave `Guid` generada por el dominio necesitan `ValueGeneratedNever()`** cuando cuelgan de un padre ya rastreado por el `DbContext`. Si no, EF ve la clave ya rellena, asume que la fila existe, y emite `UPDATE` en vez de `INSERT` — el síntoma es un `DbUpdateConcurrencyException` de "0 filas afectadas" que no menciona la causa real. Las entidades añadidas con `Add()` no lo sufren, porque EF marca el grafo entero como nuevo. Es la razón de que `IngredienteDeReceta` y `EtiquetaDeReceta` sean entidades de vínculo explícitas con clave compuesta, en vez de un many-to-many implícito de EF: reintroducir un many-to-many implícito reabre este mismo terreno para una relación que no lo necesitaba.

## Nomenclatura

Dominio y tipos en español (`Receta`, `TipoPlato`, `PublicarReceta`). Las piezas del framework se dejan como vienen (`Program`, `DbContext`). Columnas de base de datos en snake_case (incluida la clave primaria, desde la 036).
