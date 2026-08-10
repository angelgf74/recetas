# 036 · La columna de clave primaria pasa a snake_case

**Estado:** hecha

## Qué hace

Las ocho tablas con clave simple (`usuarios`, `solicitudes_de_registro`,
`solicitudes_de_contrasena`, `fotos`, `ingredientes`, `denuncias`,
`etiquetas`, `recetas`) tienen hoy su columna de clave primaria como `"Id"`
—con mayúscula, entrecomillada—, mientras el resto de columnas de esas
mismas tablas ya están en snake_case (`autor_id`, `fecha_de_alta`…). Pasa a
llamarse `id`, como todo lo demás.

Sin cambio observable desde fuera de la base de datos: ni la API, ni la web,
ni Android notan nada. Esto es limpieza de esquema, no una feature de
producto.

## Por qué

**PostgreSQL pliega a minúsculas los identificadores que no van entre
comillas.** `"Id"` y `id` son columnas distintas para PostgreSQL: una
consulta escrita a mano sin comillas —`SELECT id FROM usuarios`, como
escribiría cualquiera que entre por `psql`— falla con `column "id" does not
exist`, un error que no explica que el problema es una mayúscula. EF Core no
lo sufre porque entrecomilla siempre sus columnas, así que el problema es
invisible **hasta que alguien entra a mirar la base directamente** —para
depurar, para una consulta puntual, para el propio despliegue—.

La causa no es una limitación de EF ni del proveedor de PostgreSQL: cada
`ConfiguracionDeXxx.cs` ya llama `.HasColumnName("...")` en **todas** sus
propiedades salvo, sistemáticamente, en la que declara `HasKey`. Es una
omisión repetida ocho veces, no una decisión.

## Se explicita la convención, hasta ahora solo implícita

`tech-stack.md` no dice en ningún sitio "las columnas van en snake_case":
es un patrón que solo se puede leer en el código, mirando que cada
`Property(...).HasColumnName(...)` ya lo sigue. Esta feature, además de
corregir la clave, añade esa regla a las "Convenciones" de `tech-stack.md`,
para que la próxima tabla no vuelva a repetir la misma omisión.

## Alcance

**Ocho tablas.** Las otras tres (`ingredientes_de_receta`,
`etiquetas_de_receta`, `favoritos`) tienen clave **compuesta** y ya declaran
`HasColumnName` en snake_case en ambas columnas: no las toca esta feature.

## Criterios de aceptación

- [x] Las ocho tablas afectadas tienen su columna de clave primaria llamada
      `id`. Confirmado con `dotnet ef migrations script`: ocho
      `ALTER TABLE ... RENAME COLUMN "Id" TO id`, sin comillas en el nombre
      destino.
- [x] Una migración de EF nueva hace el cambio (`RenameColumn`); nada de
      `ALTER TABLE` a mano. `20260810163210_RenombrarClaveASnakeCase`.
- [x] La suite completa sigue en verde: 217+212+81+17+28+193 pruebas, sin
      tocar ningún test.
- [x] `tech-stack.md` explicita la convención snake_case para nombres de
      columna, incluida la clave primaria.

## Fuera de alcance

- **Cambiar el nombre de la restricción de clave primaria** (`PK_usuarios`,
  etc.) o de los índices. Los índices ya usan `HasDatabaseName` explícito y
  en snake_case; no dependen del nombre de columna, así que no hace falta
  tocarlos.
- **Las tres tablas de unión con clave compuesta.** Ya están en snake_case.
- **Cualquier otra limpieza de esquema** que no sea esta columna concreta.
