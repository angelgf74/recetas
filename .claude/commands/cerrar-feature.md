---
description: Cierra una feature ya implementada: checklist, estado y roadmap
argument-hint: <NNN>
---

Vas a cerrar el flujo SDD de la feature $ARGUMENTS (pasos 5-6 de CLAUDE.md).

Pasos:

1. Localiza `spec/features/NNN-*/` para el número dado. Si no existe, para y dilo.
2. Lee `spec.md`, `plan.md` y `tasks.md` de esa carpeta.
3. Contrasta el código real (usa Grep/Read, no confíes solo en la spec) contra cada criterio de aceptación de `spec.md` y cada tarea de `tasks.md`. Si algo no está hecho de verdad, no lo marques — dilo y pregunta cómo seguir.
4. Para lo que sí está confirmado: marca `[x]` en `tasks.md`, marca `[x]` en los criterios de aceptación de `spec.md`, y cambia `**Estado:**` a `implementado ✅`.
5. Añade la entrada correspondiente en `spec/constitution/roadmap.md`, sección "Hecho ✅", siguiendo el estilo de las entradas existentes: número en negrita, enlace a `spec.md`, descripción breve en prosa que explique qué trae y por qué, no una lista de tareas. Míralas para calibrar tono y longitud antes de escribir la tuya.
6. Si la feature estaba en "Siguiente 🔜" o en el backlog, quítala de ahí.
7. No hagas commit ni toques git — eso es cosa de `/commit-feature` o del usuario.
