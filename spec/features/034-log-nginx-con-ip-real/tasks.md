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

- [ ] `scp deploy/nginx/recetas agfserver-angel:/tmp/recetas-nginx`
- [ ] `sudo install -o root -g root -m 644 /tmp/recetas-nginx
      /etc/nginx/sites-available/recetas && sudo nginx -t && sudo
      systemctl reload nginx`
- [ ] Comprobar: una petición real a `recetas-api.angelgf.com.es/salud` y
      mirar la última línea de `recetas-api.access.log` — debe traer la IP
      del cliente, no `127.0.0.1`.
- [ ] Comprobar la reserva: un `curl` directo desde el propio servidor (sin
      pasar por Cloudflare) sigue anotando algo, no un campo vacío.
