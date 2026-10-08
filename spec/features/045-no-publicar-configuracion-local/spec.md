# 045 · No publicar la configuración local

**Estado:** implementado ✅

## Qué hace

El paquete de despliegue deja de llevar `appsettings.Development.json` y `appsettings.Example.json`, y se retiran del servidor las copias que ya había.

## Por qué

`dotnet publish` copia todos los `appsettings*.json` del proyecto. Así, el fichero de configuración local de quien despliega viajaba al servidor dentro de `api/` en cada release, con permisos `664` (legible por cualquier usuario de la máquina). Se detectó al portar el despliegue a Jornal, donde pasaba lo mismo.

El daño era limitado:

- producción no lo carga (`ASPNETCORE_ENVIRONMENT=Production`);
- solo contenía la clave JWT y la contraseña de la base de **desarrollo**, sin la clave de Brevo.

Aun así, un secreto, aunque sea local, no debe salir de la máquina. La plantilla `Example` tampoco pinta nada allí: la configuración real vive en `/etc/recetas`.

## Criterios de aceptación

- [x] `dotnet publish` de `Recetas.Api` no deja `appsettings.Development.json` ni `appsettings.Example.json` en la salida; sí `appsettings.json`.
- [x] Las releases del servidor ya no contienen `appsettings.Development.json`.
- [x] La API de producción sigue respondiendo `200` en `/salud`.

## Fuera de alcance

- **Rotar la clave JWT de desarrollo**: solo firma tokens locales y no da acceso a producción.
- **Un despliegue nuevo**: el cambio del `.csproj` se aplica en el próximo despliegue normal. Las copias ya publicadas se retiran a mano.
