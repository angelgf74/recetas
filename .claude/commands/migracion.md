---
description: Genera una migracion de EF Core con el entorno y proyectos correctos
argument-hint: <NombreDeLaMigracion>
---

Vas a crear una migración de EF Core para este proyecto.

Nombre pedido: $ARGUMENTS

Ejecuta (PowerShell, en la raíz del repo):

```
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef migrations add $ARGUMENTS --project src/Recetas.Infraestructura --startup-project src/Recetas.Api
```

Antes de ejecutar, comprueba que Docker/PostgreSQL local está arriba (`docker compose up -d`, puerto 5433) — sin eso `dotnet ef` no resuelve la cadena de conexión y falla con un error que no lo dice claramente.

Tras generarla:

1. Abre el fichero de migración generado en `src/Recetas.Infraestructura/Migraciones/` y revisa que el `Up`/`Down` hace lo esperado — EF puede generar de más o de menos si el cambio de modelo es ambiguo.
2. Recuerda la convención snake_case de columnas del proyecto (036): si la migración toca una columna de clave primaria simple, su nombre en base de datos debe ir en snake_case, no `"Id"`.
3. No apliques la migración tú solo sin que el usuario lo pida explícitamente (`dotnet ef database update` toca una base de datos real, aunque sea local).
