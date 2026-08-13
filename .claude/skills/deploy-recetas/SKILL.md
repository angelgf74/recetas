---
name: deploy-recetas
description: Cadena de despliegue de Recetas (Cloudflare, nginx, Kestrel) y sus trampas de fichero conocidas. Usar al tocar deploy/publish.ps1, deploy/*.sh, deploy/nginx, deploy/systemd, o al diagnosticar por que algo funciona en local y no en produccion.
---

# Despliegue de Recetas

`./deploy/publish.ps1` compila, empaqueta y activa en `agfserver-angel`. Detalle completo y pasos previos con `sudo` en `deploy/README.md` — leerlo antes de tocar el proceso de despliegue en sí, esto es un resumen de lo que muerde si se ignora.

## Cadena

Cloudflare → cloudflared → nginx `:80` → Kestrel `127.0.0.1:54009`. Web en `https://recetas.angelgf.com.es`, API en `https://recetas-api.angelgf.com.es`.

## Trampas de codificación de fichero (silenciosas, no salen en el diff normal)

- **`publish.ps1` debe guardarse en UTF-8 con BOM.** PowerShell 5.1 lee un `.ps1` sin BOM como ANSI; un carácter multibyte puede convertirse en una comilla tipográfica que rompe el análisis del script. `.gitattributes` lo fija — si un editor lo vuelve a guardar sin BOM, vuelve a romperse sin avisar hasta ejecutarlo.
- **Los `.sh` de `deploy/` deben ir con LF, nunca CRLF.** Con CRLF, Linux lee el shebang como `bash\r` y responde "no such file or directory", un error que no menciona en absoluto los finales de línea — fácil de perseguir por el sitio equivocado.

## Otras cosas que muerden

- **El servicio corre como usuario `webapps`**, no como el usuario que despliega. Es porque PostgreSQL usa autenticación `peer` sobre el socket Unix: con otro usuario del sistema, la conexión se rechaza aunque la cadena de conexión sea correcta — el error parece de credenciales pero es de usuario del sistema operativo.
- **La URL de la API en la web se reescribe al empaquetar, no por variable de entorno.** Blazor WASM es estático y no tiene arranque en servidor que lea configuración en tiempo de ejecución.
- **`publish.ps1` exige árbol de trabajo limpio** para que la release sea reproducible desde git — el deploy etiqueta releases con el SHA del árbol de trabajo (ver memoria "Commits directos en main": no hay ramas de feature en este repo).

## Antes de desplegar

Usa `/deploy-check` para verificar árbol limpio, BOM de `publish.ps1` y finales de línea de los `.sh` sin ejecutar el despliegue real. `publish.ps1` en sí es una acción sensible (toca producción) — no ejecutarlo sin que el usuario lo pida explícitamente.
