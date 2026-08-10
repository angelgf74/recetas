# 034 · El registro de nginx guarda la IP real — Tareas

## nginx

- [x] `map $http_cf_connecting_ip $recetas_ip_real` en `deploy/nginx/recetas`.
- [x] `log_format recetas_combined`, con `$recetas_ip_real` en vez de
      `$remote_addr`.
- [x] Los dos `access_log` (API y web) usan `recetas_combined`.

## Documentación

- [x] `deploy/README.md` — nota resuelta.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.

## Despliegue (usuario, por `sudo`)

- [x] `scp` + `sudo install` + `sudo nginx -t` + `sudo systemctl reload
      nginx`. Hecho el 10 de agosto de 2026.
- [x] Comprobado: `curl /salud` real seguido de la última línea de
      `recetas-api.access.log` trae la IP del cliente
      (`79.117.171.65`), no `127.0.0.1`.
- [ ] Sin comprobar aparte: la reserva a `$remote_addr` sin cabecera de
      Cloudflare, y el mismo sitio web (no solo la API).
