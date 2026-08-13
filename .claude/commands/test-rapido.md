---
description: Ejecuta la suite de tests sin los que necesitan Docker
---

Ejecuta:

```
dotnet test --filter "Categoria!=Integracion"
```

Si algo falla, lee el mensaje de error completo antes de proponer un arreglo — no asumas la causa por el nombre del test. Si el fallo es en `Recetas.Arquitectura.Tests`, revisa primero si el cambio reciente cruzó una capa hexagonal hacia dentro (Dominio viendo Infraestructura/Api, o Aplicación viendo Infraestructura/Api) antes de tocar el test en sí.
