# 045 · No publicar la configuración local — Plan

## Enfoque

Excluir los dos ficheros en el `.csproj`, que es donde se decide qué publica `dotnet publish`, y no en `publish.ps1` borrándolos después. Así cualquier forma de publicar queda cubierta, no solo el script.

## Implementación

1. `src/Recetas.Api/Recetas.Api.csproj`: `<Content Update="appsettings.Development.json" CopyToPublishDirectory="Never" />` y lo mismo para `appsettings.Example.json`. Es el mismo cambio que en Jornal (009).
2. Comprobar con un `dotnet publish` a un directorio temporal. No hace falta el paquete completo, que pesa varios cientos de MB por el OCR.
3. Servidor: borrar `appsettings.Development.json` de `/apps/recetas/releases/*/api/`. Los ficheros son de `angel`, así que no hace falta `sudo`. La plantilla `Example` no tiene secretos y desaparece sola al rotar las releases.
4. `CLAUDE.md`: una línea en "Cosas que muerden".

## Decisiones

- **En el `.csproj`, no en el script**: la exclusión vale para cualquier `dotnet publish`.
- **Sin redesplegar**: no hace falta para retirar lo que ya está, y se evita un corte de servicio por un fichero que producción no lee.

## Riesgos

- **Borrar algo que producción necesita.** `appsettings.Development.json` solo se carga en `Development`. Se comprueba `/salud` después.
