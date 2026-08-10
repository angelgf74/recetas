# 036 · La columna de clave primaria pasa a snake_case — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Añadir `.Property(x => x.Id).HasColumnName("id")` en cada una de las ocho
`IEntityTypeConfiguration<T>` con clave simple, mismo patrón que ya usan sus
propias propiedades. Una única migración de EF renombra las ocho columnas.

## Implementación

1. **Ocho configuraciones**, cada una con una línea nueva justo después de
   `HasKey`:
   - `ConfiguracionDeUsuario.cs` (tabla `usuarios`)
   - `ConfiguracionDeSolicitudDeRegistro.cs` (`solicitudes_de_registro`)
   - `ConfiguracionDeSolicitudDeContrasena.cs` (`solicitudes_de_contrasena`)
   - `ConfiguracionDeFoto.cs` (`fotos`)
   - `ConfiguracionDeIngrediente.cs` (`ingredientes` — la clase
     `ConfiguracionDeIngredienteDeReceta`, en el mismo archivo, no se toca:
     su clave ya es compuesta y en snake_case)
   - `ConfiguracionDeDenuncia.cs` (`denuncias`)
   - `ConfiguracionDeEtiqueta.cs` (`etiquetas` — mismo caso que
     ingredientes: `ConfiguracionDeEtiquetaDeReceta` no se toca)
   - `ConfiguracionDeReceta.cs` (`recetas`)

   Patrón exacto (ejemplo con `ConfiguracionDeReceta.cs`):
   ```csharp
   constructor.HasKey(receta => receta.Id);

   constructor.Property(receta => receta.Id)
       .HasColumnName("id");
   ```
2. **Migración** — `dotnet ef migrations add RenombrarClaveASnakeCase
   --project src/Recetas.Infraestructura --startup-project src/Recetas.Api`.
   EF debe generar ocho `migrationBuilder.RenameColumn(name: "Id", table:
   "...", newName: "id")`. Revisar el archivo generado antes de aplicarlo:
   confirmar que son solo `RenameColumn` y que no toca ninguna restricción
   ni índice (los índices existentes ya usan `HasDatabaseName` explícito, así
   que no dependen del nombre de columna).
3. **`tech-stack.md`**, sección "Convenciones" — añadir una línea explícita:
   nombres de columna en snake_case, incluida la clave primaria, con un
   apunte de por qué importa (identificadores sin comillas en PostgreSQL).

## Decisiones

- **`HasColumnName` explícito por tabla, no un paquete de convención global
  (`EFCore.NamingConventions`)** — añadir una dependencia nueva para
  resolver ocho líneas repetidas sería más superficie que el problema que
  resuelve, y el proyecto ya sigue el patrón manual en el resto de columnas
  de estas mismas tablas: coherencia con lo que ya hay, no una forma nueva
  de conseguir lo mismo.
- **Una sola migración para las ocho tablas, no una por tabla** — es el
  mismo cambio mecánico repetido ocho veces; separarlo en ocho migraciones
  no aporta nada y hace más tedioso aplicarlas.
- **No tocar los nombres de las restricciones de clave primaria
  (`PK_usuarios`, etc.)** — EF los genera a partir del nombre de la tabla,
  no de la columna, así que no cambian solos, y tocarlos no está pedido ni
  aporta nada aquí.

## Riesgos

- **Una migración de renombrado en producción es una operación con nombre
  de tabla y columna reales: revisar el SQL generado antes de aplicarlo**,
  no solo confiar en que "son ocho `RenameColumn`". `RenameColumn` en
  PostgreSQL es una operación **online y rápida** —no reescribe la tabla,
  solo el catálogo—, así que el riesgo real es bajo, pero conviene
  comprobarlo con `dotnet ef migrations script` antes del despliegue, como
  con cualquier migración que toque tablas con datos reales.
- **Algún índice o restricción con el nombre de columna incrustado en su
  propio nombre por defecto** — mitigado: confirmado en la investigación
  previa que todos los índices de estas tablas usan `HasDatabaseName`
  explícito, así que ninguno depende del nombre de columna para su propio
  nombre.
