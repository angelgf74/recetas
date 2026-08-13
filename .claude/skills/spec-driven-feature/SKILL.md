---
name: spec-driven-feature
description: Flujo obligatorio de desarrollo dirigido por especificacion (SDD) de este proyecto. Usar antes de implementar cualquier feature o cambio de comportamiento no trivial, y cuando el usuario pida algo sin que exista spec previa.
---

# Desarrollo dirigido por especificación (SDD) en Recetas

Este proyecto exige: **primero spec, luego plan, luego tareas, y solo entonces código.** Si el usuario pide implementar algo sin spec previa, el primer paso es crear la carpeta de la feature, no escribir código.

## La constitución manda

`spec/constitution/` es la fuente de verdad — leer antes de proponer nada:

- `mission.md`: qué es el producto y qué NO es (no es red social, no es planificador de menús, no es catálogo curado). Cualquier idea que huela a valoraciones, comentarios, seguidores o contenido editorial choca aquí.
- `tech-stack.md`: convenciones y límites duros del stack.
- `roadmap.md`: qué está hecho, qué es "Siguiente 🔜", y el backlog con ideas sin decisión.

**Si una feature choca con `mission.md` o `tech-stack.md`, se replantea la feature, no la constitución.**

## Flujo

1. Carpeta `spec/features/NNN-nombre-feature/` con el siguiente número libre (usa `/nueva-feature` para automatizar esto). `spec/features/NNN-nombre-feature/` (literal) es la plantilla, nunca una feature real.
2. `spec.md`: qué hace, por qué, criterios de aceptación verificables con sí/no, fuera de alcance.
3. `plan.md`: enfoque técnico, pasos con archivos afectados, decisiones (con alternativas descartadas y por qué), riesgos (con mitigación). Debe respetar `tech-stack.md`.
4. `tasks.md`: checklist accionable derivada del plan; marcar `[x]` según se avanza. Siempre termina con "Validar contra los criterios de aceptación" y "Mover la feature a Hecho en roadmap.md".
5. Implementar y validar contra los criterios de aceptación.
6. Mover la feature a "Hecho ✅" en `roadmap.md` (usa `/cerrar-feature`).

## Estilo de las entradas de roadmap.md

Cada entrada terminada en "Hecho ✅" no es un resumen de tareas: es prosa que explica qué trae la feature, por qué se hizo así, y a veces qué se descartó y por qué (ej. "se planteó X y se decidió aparte porque..."). Mirar 3-4 entradas recientes antes de escribir una nueva, para calibrar tono y nivel de detalle — varía bastante según cuánta decisión de diseño hubo detrás.

## Idioma

Specs, planes y tareas en español, coherente con el resto de la documentación del proyecto.
