---
description: Propone un mensaje de commit siguiendo la convencion feat(NNN) del repo
---

Vas a preparar (no ejecutar sin confirmación) un commit siguiendo la convención real de este repo.

Pasos:

1. Ejecuta `git status` y `git diff` (staged y no staged) para ver qué ha cambiado.
2. Identifica el/los número(s) de feature `NNN` implicados: mira si el cambio toca una carpeta `spec/features/NNN-.../` o código descrito en ella. Si el cambio toca varias features a la vez, usa el formato `041/043/044: descripción` que ya aparece en el historial.
3. Elige el tipo según el cambio real: `feat` (funcionalidad nueva), `fix` (corrección), `docs`, `refactor` — mira `git log --oneline -20` para calibrar contra el estilo reciente.
4. Redacta el mensaje: `tipo(NNN): descripción breve en minúsculas, sin punto final`. Si no hay número de feature claro (cambio de infraestructura del repo, por ejemplo), sigue el patrón más cercano visto en el historial en vez de inventar uno nuevo.
5. Enséñale al usuario el mensaje propuesto y el `git diff` resumido, y pide confirmación antes de hacer `git add`/`git commit`. No hagas commit sin que el usuario lo apruebe explícitamente — este repo trabaja en `main` directamente, sin ramas de feature, así que un commit aquí ya afecta a la rama principal.
