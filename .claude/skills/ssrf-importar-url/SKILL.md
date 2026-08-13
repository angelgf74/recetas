---
name: ssrf-importar-url
description: Defensas SSRF de la importacion de recetas desde URL y desde foto. Usar siempre que se toque DescargadorDePaginasSeguro, ComprobadorDeDireccionesPublicas, ConnectCallback, DescargarImagenAsync/DescargarBytesAsync, o cualquier codigo donde el servidor haga una peticion HTTP saliente hacia una direccion que escribe un usuario.
---

# SSRF en Importar desde URL (011) e Importar la foto (027)

`POST /recetas/importaciones` es **el único sitio del proyecto donde el servidor hace una petición saliente a una dirección que escribe un usuario.** Eso es SSRF por definición, y `DescargadorDePaginasSeguro` es lo que lo contiene.

## Defensas, y por qué cada una existe

- **`ConnectCallback` valida la IP a la que se conecta realmente**, no el nombre resuelto. Validar solo al resolver el nombre deja abierto el DNS rebinding: el DNS puede responder una IP pública en la comprobación y una privada en la conexión real.
- **Redirecciones se siguen a mano, con tope**, porque cada salto de una redirección hay que volver a comprobarlo contra la misma validación — seguir redirecciones con el cliente HTTP por defecto se saltaría el control en el segundo salto.
- **Tope de bytes y de tiempo** en la descarga.
- **Solo se acepta HTML** para la página, y solo bytes de imagen reales (detectados por contenido, no por cabecera `Content-Type`) para la foto.
- **`ComprobadorDeDireccionesPublicas`** tiene la lista de rangos de IP privados/reservados. **Cualquier cambio en esos rangos va acompañado de test** — es la pieza que si se relaja mal, abre la puerta.
- **El error es el mismo** para "dirección interna", "no responde" y "no existe". Si distinguiera, el endpoint se convertiría en un escáner de la red interna del servidor: un atacante podría enumerar qué IPs internas responden probando URLs una a una.

## Importar la foto (027) reutiliza el mismo endurecimiento

`DescargarImagenAsync` no es un cliente HTTP nuevo: comparte `HttpClient` y `ConnectCallback` con `DescargarAsync` a través de un núcleo común (`DescargarBytesAsync`). Si se necesita tocar la descarga de imágenes, **no crear un cliente aparte** — reabriría el hueco que la 011 cerró. La imagen importada además pasa por `ILimpiadorDeImagenes` (limpieza EXIF), igual que las fotos que sube un usuario: una foto de un tercero puede llevar la ubicación de quien la hizo.

## Cómo probar esto de verdad

Un test contra `127.0.0.1` fijo o direcciones internas fijas **no distingue** un cliente protegido de uno sin protección si no hay nada escuchando en esa dirección en la máquina de desarrollo — "bloqueado" y "no hay nadie" dan el mismo resultado observable. El test que sí distingue **levanta un servidor real en bucle local, listo para responder**, y comprueba que el descargador nunca llega a hablarle. Comprobado saboteando el código a propósito: con protección quitada, ese test falla; los de direcciones fijas no se enteran de nada.

No quitar ninguna de estas defensas sin entender primero cuál tapa qué.
