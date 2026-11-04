---
name: deploy-recetas
description: Cadena de despliegue de Recetas con srv (Cloudflare, nginx, Kestrel) y sus trampas conocidas. Usar al tocar srv.json, deploy/nginx-recetas.conf, deploy/*.sh, la configuración de producción, o al diagnosticar por qué algo funciona en local y no en producción.
---

# Despliegue de Recetas

Se publica con `srv` (skill `servidor`), desde la raíz del repo: `srv subir` (ensayo) y `srv subir --publicar`. `srv.json` dice qué se publica; detalle en `deploy/README.md`. Publicar toca producción: no se lanza `--publicar` sin que el usuario lo pida para ese commit.

## Cadena

Cloudflare → cloudflared → nginx `:80` → Kestrel `127.0.0.1:54009`. Web en `https://recetas.angelgf.com.es`, API en `https://recetas-api.angelgf.com.es`. La unidad `recetas-api.service` la genera `srv configurar`; el sitio de nginx es `deploy/nginx-recetas.conf`, copiado tal cual.

## Cosas que muerden

- **La configuración de producción de la API son variables de entorno** en `/etc/recetas/app.env`, que pone Angel con `srv secreto <NOMBRE>`. Nunca se leen ni se muestran sus valores; para saber cuáles hay, `srv secreto --nombres`. Un valor que falta no siempre impide arrancar: sin `Correo__UsarBrevo` el correo se simula, sin `Cors__Origenes__0` la web no puede llamar a la API y sin `Fotos__Directorio` la API no arranca (intenta crear `fotos/` en su carpeta, que es de solo lectura).
- **El servicio corre como `webapps`**: PostgreSQL usa autenticación `peer` sobre el socket Unix, y con otro usuario del sistema la conexión se rechaza aunque la cadena sea correcta — el error parece de credenciales pero es de usuario del sistema operativo.
- **La web toma la URL de la API de `wwwroot/appsettings.Production.json`**: Blazor WASM es estático y no lee variables de entorno. Es la única excepción a la regla de `.gitignore` que deja fuera los `appsettings.Production.json`.
- **El nginx propio lleva el puerto 54009 escrito** y la política de seguridad de contenido. Si cambia `api.puerto` en `srv.json`, cambia también allí. La plantilla de srv no lleva la CSP: no quitar `nginx` de `srv.json`.
- **srv compila desde el disco** y solo exige que git no vea cambios: un fichero ignorado que el build recoja viajaría al servidor sin estar en git.
- **La compilación en Release necesita `sixlabors.lic`** (licencia Community de ImageSharp, en la raíz, apuntada desde `Directory.Build.props`). Si `srv subir` o el CI fallan con `No Six Labors license found`, ha caducado o falta: caduca el 2027-11-15 y se renueva en https://licensing.sixlabors.com/ desde el 2027-08-17.
- **Los `.sh` de `deploy/` van con LF**, nunca CRLF: con CRLF, Linux lee el shebang como `bash\r` y responde "no such file or directory".

## Antes de publicar

`/deploy-check` comprueba árbol limpio, finales de línea y el ensayo de `srv subir`, sin publicar.
