# 034 · El registro de nginx guarda la IP real — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Todo el cambio vive en `deploy/nginx/recetas`, el único fichero de nginx que
versiona este repositorio. Un `map` calcula la IP a anotar —la de Cloudflare
si viene, si no la del túnel— y un `log_format` propio la usa en vez de
`$remote_addr`. Los dos `access_log` (API y web) pasan a nombrarlo. Nada de
esto toca el `nginx.conf` compartido de la máquina.

## Implementación

1. **`deploy/nginx/recetas`** —
   - Nuevo `map $http_cf_connecting_ip $recetas_ip_real { default
     $http_cf_connecting_ip; '' $remote_addr; }`, junto al `map` de la CSP
     que ya existe arriba del fichero (mismo sitio, mismo criterio: se
     define una vez y se referencia dos veces).
   - Nuevo `log_format recetas_combined '$recetas_ip_real - $remote_user
     [$time_local] "$request" $status $body_bytes_sent "$http_referer"
     "$http_user_agent"';` — el formato `combined` de nginx tal cual, con
     `$remote_addr` cambiado por `$recetas_ip_real`.
   - `access_log /var/log/nginx/recetas-api.access.log recetas_combined;` y
     `access_log /var/log/nginx/recetas.access.log recetas_combined;` — se
     añade el nombre del formato a los dos `access_log` que ya existían.
2. **`deploy/README.md`** — la nota "El registro de nginx no guarda la IP
   real" pasa de pendiente a resuelta, con la fecha y el comando usado para
   comprobarlo (mismo estilo que la nota de la IP real que ya hay justo
   encima, en la sección "La IP real del cliente").
3. **`spec/constitution/roadmap.md`** — se quita del backlog, entra como
   "Hecho".
4. **Despliegue** — no hay `dotnet test` que cubra un fichero de
   configuración de nginx; la comprobación es `nginx -t` en el servidor y
   una petición real seguida de mirar el log. Mismo camino que cualquier
   cambio de nginx de este proyecto (`deploy/README.md`, sección 4):
   `scp` + `sudo install` + `sudo nginx -t` + `sudo systemctl reload nginx`.
   Esto exige `sudo` interactivo en `agfserver-angel`, que no está
   disponible sin contraseña salvo para los comandos concretos de
   `remote-activate.sh`: los pasos van al usuario, no se ejecutan aquí.

## Decisiones

- **`log_format` con nombre propio, no redefinir `combined`** — nginx no
  deja redefinir un nombre de formato ya usado en otro sitio del servidor
  sin arriesgarse a un choque si otro fichero de `sites-enabled` también
  define algo con ese nombre. Un nombre propio (`recetas_combined`) no
  colisiona con nada y dice de quién es con solo mirarlo.
- **Alcance limitado a este fichero, no al `nginx.conf` compartido** — ver
  la sección "Alcance" de `spec.md`. Tocar el `nginx.conf` de la máquina
  además se saldría de lo que este repositorio versiona: no hay manera de
  desplegarlo con el mismo `scp`+`install` que el resto de `deploy/`, porque
  no vive aquí.
- **`map` con reserva a `$remote_addr`, no un campo que pueda quedar
  vacío** — mismo criterio que ya sigue este fichero con `X-Forwarded-For`:
  nunca dejar un hueco donde antes había un dato, aunque sea uno poco útil
  (`127.0.0.1`). Una entrada de log vacía en el campo de la IP es peor que
  una que apunte al túnel: parece un fallo de configuración, no una
  decisión.

## Riesgos

- **Nombre de `log_format` choca con otro sitio del servidor.** Mitigado
  con el prefijo `recetas_`, igual que ya hace `$recetas_csp`. No hay forma
  de comprobar los demás ficheros de `sites-enabled` desde este
  repositorio —no son suyos—, así que la mitigación es por convención de
  nombre, no por inspección.
- **`nginx -t` falla por un error de sintaxis en el `map` o el
  `log_format`.** Igual que cualquier cambio de este fichero: el propio
  paso de despliegue (`sudo nginx -t && sudo systemctl reload nginx`,
  encadenado con `&&`) no llega a recargar si falla, así que el peor caso
  es que el cambio no entre en vigor, no que el sitio se caiga.
