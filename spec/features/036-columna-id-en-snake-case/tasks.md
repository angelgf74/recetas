# 036 · La columna de clave primaria pasa a snake_case — Tareas

## Configuraciones EF

- [x] `ConfiguracionDeUsuario.cs` — `usuarios.id`.
- [x] `ConfiguracionDeSolicitudDeRegistro.cs` — `solicitudes_de_registro.id`.
- [x] `ConfiguracionDeSolicitudDeContrasena.cs` — `solicitudes_de_contrasena.id`.
- [x] `ConfiguracionDeFoto.cs` — `fotos.id`.
- [x] `ConfiguracionDeIngrediente.cs` — `ingredientes.id`.
- [x] `ConfiguracionDeDenuncia.cs` — `denuncias.id`.
- [x] `ConfiguracionDeEtiqueta.cs` — `etiquetas.id`.
- [x] `ConfiguracionDeReceta.cs` — `recetas.id`.

## Migración

- [x] `dotnet ef migrations add RenombrarClaveASnakeCase`.
- [x] Revisado el archivo generado: solo ocho `RenameColumn`, nada de
      índices ni restricciones.
- [x] `dotnet ef migrations script` — confirmado el SQL: ocho
      `ALTER TABLE ... RENAME COLUMN` dentro de una única transacción.

## Documentación

- [x] `tech-stack.md` — convención snake_case explícita en "Convenciones".
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.

## Pruebas

- [x] `dotnet test` completo en verde (748 pruebas .NET, incluida
      integración: las migraciones se aplican de cero contra
      Testcontainers en cada corrida).

## Cierre

- [ ] Desplegar y comprobar a mano: `psql` contra producción,
      `SELECT id FROM usuarios LIMIT 1;` sin comillas, debe funcionar.
