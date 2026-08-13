---
description: Crea la carpeta de una feature nueva siguiendo el flujo SDD del proyecto
argument-hint: <nombre-en-kebab-case>
---

Vas a crear el arranque de una feature nueva en `spec/features/`, paso 1 del flujo SDD obligatorio descrito en CLAUDE.md.

Nombre pedido: $ARGUMENTS

Pasos:

1. Mira las carpetas existentes en `spec/features/` y calcula el siguiente número libre `NNN` (tres dígitos, cero a la izquierda), ignorando la plantilla `NNN-nombre-feature`.
2. Crea `spec/features/NNN-<nombre>/` copiando la estructura de `spec/features/NNN-nombre-feature/` (`spec.md`, `plan.md`, `tasks.md`).
3. Rellena las cabeceras de los tres ficheros con el número y el nombre reales (`# NNN · <Nombre de la feature>`, etc.), dejando el resto de placeholders `<...>` tal cual para que el usuario los complete — no inventes contenido de negocio.
4. Antes de dar la feature por creada, contrasta la idea (si el usuario la ha descrito) contra `spec/constitution/mission.md` y `spec/constitution/tech-stack.md`. Si choca con la constitución, dilo explícitamente en vez de crear la carpeta: la constitución manda, no la feature.
5. No toques `roadmap.md` todavía — eso es al cerrar la feature (`/cerrar-feature`), no al abrirla.
6. Resume qué carpeta creaste y qué falta rellenar.
