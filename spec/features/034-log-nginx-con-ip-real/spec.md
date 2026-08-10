# 034 · El registro de nginx guarda la IP real

**Estado:** en curso

## Qué hace

Los ficheros de log de nginx (`recetas-api.access.log`, `recetas.access.log`)
anotan la IP real de quien hace la petición, en vez de `127.0.0.1` en todas
las líneas.

## Por qué

Cloudflare → cloudflared → nginx son saltos locales: `$remote_addr`, que es
lo que usa el formato `combined` por defecto, siempre es el túnel. El
limitador de peticiones ya distingue a cada usuario —lee
`X-Forwarded-For`/`X-Real-IP`, sobrescritas con `$http_cf_connecting_ip`
(comprobado en producción el 9 de agosto de 2026, ver `deploy/README.md`)—,
pero el registro no. Si algún día hay abuso —un intento de fuerza bruta,
tráfico raro—, el registro no dice de dónde vino, solo que "vino del túnel",
que es siempre cierto y nunca útil.

## Alcance: solo este sitio, no el nginx compartido del servidor

El backlog anotaba que el problema "afecta a todas las aplicaciones del
servidor", porque el formato `combined` por defecto vive en
`/etc/nginx/nginx.conf`, que no es de este proyecto. **Esta feature no lo
toca.** `deploy/nginx/recetas` —lo único versionado en este repositorio— pasa
a definir su propio `log_format`, con nombre propio, y lo usa solo en sus dos
`access_log`. Cambiar el formato por defecto para todo el servidor:

- Se saldría de lo que `deploy/` versiona: `nginx.conf` es de la máquina, no
  de este repositorio, y tocarlo afecta a aplicaciones que no son esta.
- Rompería el registro de cualquier sitio del servidor que no viva detrás de
  este mismo túnel de Cloudflare: `$http_cf_connecting_ip` estaría vacío ahí,
  y es mejor mantenerlo fuera de su alcance que dejarlo con una cabecera que
  no le corresponde.

## Cómo se resuelve la IP que falta

Una petición que llegara a nginx sin pasar por Cloudflare —imposible desde
fuera, pero no desde el propio servidor: `curl` local, comprobaciones desde
`agfserver-angel`— no trae `$http_cf_connecting_ip`. En vez de dejar el campo
vacío en el log, se usa un `map` que cae a `$remote_addr` cuando la cabecera
falta: mismo criterio defensivo que ya sigue nginx con `X-Forwarded-For` en
este mismo fichero, nunca un campo en blanco.

## Criterios de aceptación

- [ ] Una petición real (vía Cloudflare) a `recetas-api.angelgf.com.es` deja
      en `recetas-api.access.log` la IP del cliente, no `127.0.0.1`.
- [ ] Lo mismo para `recetas.angelgf.com.es` y `recetas.access.log`.
- [ ] Una petición directa a nginx sin la cabecera de Cloudflare (`curl`
      local al puerto 80) sigue anotándose, con `$remote_addr` como reserva,
      no con un campo vacío.
- [ ] `nginx -t` pasa antes de recargar — como en cualquier cambio de nginx
      de este proyecto (`deploy/README.md`, sección 4).
- [ ] El resto de sitios del servidor (fuera de este repositorio) no cambian
      de formato de log.

## Fuera de alcance

- **Rotación o retención de logs.** Ya la gestiona `logrotate` del sistema,
  fuera de este proyecto.
- **Un panel o alerta sobre el contenido del log.** Sigue siendo un fichero
  de texto que se mira a mano si hace falta.
