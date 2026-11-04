---
description: Comprueba las trampas conocidas de despliegue antes de srv subir --publicar
---

Vas a hacer un diagnóstico previo a una publicación, **sin publicar**: `srv subir --publicar` toca el servidor en producción y necesita confirmación explícita del usuario aparte de este chequeo.

Comprueba, en este orden, y reporta cada uno como OK o problema:

1. **Árbol limpio**: `git status`. srv no publica con cambios sin commit (tampoco con ficheros sin seguimiento): si los hay, avisa.
2. **Finales de línea LF en los `.sh`** de `deploy/` (`backup-ficheros.sh`) y en `deploy/nginx-recetas.conf`: comprueba con `git ls-files --eol`.
3. **Puerto coherente**: el `api.puerto` de `srv.json` y el `proxy_pass` de `deploy/nginx-recetas.conf` son el mismo.
4. **Ensayo**: `srv subir` (sin `--publicar`). Resume commit, release, tamaño del paquete, qué cambia frente a lo publicado y si hay migraciones.
5. **Rama y commit**: confirma que se va a publicar lo que el usuario cree (`git log -1`).

Al final, resume en una lista qué está OK y qué hay que arreglar antes de publicar. No ejecutes `srv subir --publicar`.
