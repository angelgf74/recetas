---
description: Comprueba las trampas conocidas de despliegue antes de publish.ps1
---

Vas a hacer un diagnóstico previo a un despliegue, **sin ejecutar `deploy/publish.ps1`**: esa acción es sensible (toca el servidor en producción) y necesita confirmación explícita del usuario aparte de este chequeo.

Comprueba, en este orden, y reporta cada uno como OK o problema:

1. **Árbol limpio**: `git status`. `publish.ps1` exige árbol limpio para que la release sea reproducible desde git — si hay cambios sin commitear, avisa.
2. **`deploy/publish.ps1` en UTF-8 con BOM**: PowerShell 5.1 lee un `.ps1` sin BOM como ANSI y un carácter multibyte puede volverse una comilla tipográfica que rompe el script. Comprueba los primeros bytes del fichero (BOM `EF BB BF`) y contrasta con `.gitattributes`, que debería fijarlo.
3. **Finales de línea LF en los `.sh`** de `deploy/` (`backup-ficheros.sh`, `remote-activate.sh`): con CRLF, Linux lee el shebang como `bash\r` y falla con un error que no menciona los finales de línea. Comprueba con `git ls-files --eol` o inspeccionando bytes.
4. **Rama y commit**: confirma que se va a desplegar lo que el usuario cree que se va a desplegar (`git log -1`).

Al final, resume en una lista qué está OK y qué hay que arreglar antes de desplegar. No propongas ni ejecutes el propio `publish.ps1`.
