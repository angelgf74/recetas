# 049 · Paquetes con avisos de seguridad

**Estado:** implementado ✅

## Qué hace

Sube dos dependencias que NuGet marca con una vulnerabilidad de gravedad alta a la versión que la corrige. Para quien usa la aplicación no cambia nada.

## Por qué

El 2026-12-30, al publicar la 048, `dotnet list package --vulnerable --include-transitive` dio tres paquetes con aviso de gravedad alta. Los tres son denegaciones de servicio. En este repositorio salen como advertencia (`NU1903`), no como error, y por eso nadie los había visto: en RSSReader, donde las advertencias son errores, el primero de ellos impedía compilar.

| Paquete | Versión | Entra por | Aviso | Corregido en |
|---|---|---|---|---|
| `Microsoft.Bcl.Cryptography` | 10.0.2 | `JwtBearer` y `Microsoft.IdentityModel.JsonWebTokens` (API) | GHSA-jhxf-6qff-p2jg, CVE-2026-128145 | 10.0.16 |
| `Microsoft.Extensions.Validation` | 10.0.9 | `Microsoft.AspNetCore.Components.WebAssembly` (web) | GHSA-rqwp-67g9-2w53, CVE-2026-136568 | 10.0.16 |
| `YamlDotNet` | 16.3.0 | `Sdcb.PaddleOCR` (API, importar desde foto) | GHSA-r5w3-c3gf-w53h, CVE-2026-142212 | 18.1.2 |

Esta feature arregla los dos primeros, que tienen la corrección dentro de la misma versión mayor. El tercero queda fuera (ver abajo).

## Criterios de aceptación

- [x] `dotnet list package --vulnerable --include-transitive` ya no nombra `Microsoft.Bcl.Cryptography` ni `Microsoft.Extensions.Validation` en ningún proyecto.
- [x] La API resuelve `Microsoft.Bcl.Cryptography` 10.0.16 y la web `Microsoft.Extensions.Validation` 10.0.16.
- [x] `dotnet test` completo, con los de integración, en verde.
- [x] La web publicada con los paquetes nuevos hace el recorrido entero con sesión contra la API compilada con los suyos: alta, inicio de sesión, crear una receta, subir una foto, ajustar raciones, buscar y borrar la cuenta.

## Fuera de alcance

- **`YamlDotNet`.** No se sube: se deja como está, con una nota en `Recetas.Infraestructura.csproj`. Ver «`YamlDotNet`: por qué se queda», abajo.
- **Subir el resto de paquetes de Microsoft de la 10.0.10 a la 10.0.16.** No llevan aviso; es otra tarea.
- **Tratar `NU1903` como error**, para que el próximo aviso no pase desapercibido. Con el de `YamlDotNet` ya justificado, haría falta exceptuar ese aviso concreto (`NuGetAuditSuppress`); es otra tarea.

## `YamlDotNet`: por qué se queda

Mirado el 2026-12-31, después de publicar los otros dos.

- **No hay versión de la biblioteca que lo arregle.** `Sdcb.PaddleOCR` 3.3.2, del 2026-12-09, sigue pidiendo `YamlDotNet` 16.3.0.
- **La corrección está en la 18.1.2**, dos versiones mayores más allá. Forzarla pone bajo la biblioteca de OCR una versión contra la que no se compiló, y lo que se rompería es «importar desde foto», en ejecución.
- **La biblioteca sí usa la función vulnerable**, `YamlStream.Load`, en dos sitios: al cargar un modelo incrustado lee el `inference.yml` que va dentro del propio paquete, y al cargar un modelo desde una carpeta lee el de esa carpeta. Leído en el código de la rama principal de `sdcb/PaddleSharp`, no en la 3.3.1 descompilada.
- **Recetas solo usa el primero**: `LocalFullModels.LatinV5`, en `Ocr/ReconocedorDeTextoPaddleOcr.cs`. El YAML que se lee es siempre el mismo fichero del paquete NuGet; la foto que sube el usuario no pasa por ahí. Para explotarlo habría que cambiar un fichero del paquete instalado en el servidor, y quien puede hacer eso no necesita la vulnerabilidad.

Por eso el aviso sigue saliendo en `dotnet list package --vulnerable`, a sabiendas. Hay que volver a mirarlo si `Sdcb.PaddleOCR` sube su dependencia o si alguna vez se cargan modelos desde una carpeta.
