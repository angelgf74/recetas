# 049 · Paquetes con avisos de seguridad — Plan

## Enfoque

El cambio mínimo que deja cada paquete en su versión corregida, sin tocar los que no llevan aviso.

## Implementación

1. `src/Recetas.Infraestructura/Recetas.Infraestructura.csproj`: referencia directa a `Microsoft.Bcl.Cryptography` 10.0.16. Es dependencia transitiva de `Microsoft.IdentityModel.Tokens`, que llega por `Microsoft.IdentityModel.JsonWebTokens` (aquí) y por `JwtBearer` (en la API); NuGet resuelve la mínima que piden, la 10.0.2. La referencia directa en Infraestructura sube la versión también en la API y en los tests, que la referencian.
2. `src/Recetas.Web/Recetas.Web.csproj`: `Microsoft.AspNetCore.Components.WebAssembly` y su `DevServer`, de la 10.0.9 a la 10.0.16. `Microsoft.Extensions.Validation` es dependencia suya y sube con ellos.
3. Comprobar con `dotnet list package --vulnerable --include-transitive`, la suite completa y el recorrido con sesión sobre la web publicada en una carpeta.

## Decisiones

- **Referencia directa y no versiones centralizadas.** El repositorio declara las versiones en cada `.csproj`; pasar a `Directory.Packages.props` para fijar un solo paquete es un cambio mayor que el problema.
- **En Infraestructura y no en la API.** Infraestructura es quien referencia `Microsoft.IdentityModel.JsonWebTokens`, y la API depende de ella: un solo sitio.
- **Subir los paquetes de Blazor en vez de fijar `Microsoft.Extensions.Validation`.** Son referencias directas del proyecto, y la web ya se publica con el runtime 10.0.16 del SDK: así los paquetes y el runtime van a la par.

## Riesgos

- **Que la validación de tokens cambie de comportamiento.** La cubren los tests de integración de la API (inicio de sesión, `401` sin sesión, revocación) y el recorrido con sesión.
- **Que los paquetes nuevos de Blazor rompan algo de la web.** bUnit no ejecuta WebAssembly: por eso el recorrido se hace en un navegador, sobre la publicación.
- **El aviso real en la web es menor de lo que dice su gravedad**: esa validación corre en el navegador de quien la provoca. En el servidor va en el runtime, que ya es el 10.0.16.
