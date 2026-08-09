# 029 · Paginar la búsqueda — Tareas

## Dominio / Infraestructura

- [x] `IRepositorioDeRecetas.BuscarAsync` con `desde`.
- [x] `RepositorioDeRecetasEf.BuscarAsync` — `Skip(desde)`.
- [x] `DoblesDeRecetas.BuscarAsync` (test) — mismo `Skip`.

## Aplicación / API

- [x] `GestionDeRecetas.BuscarAsync` con `desde`.
- [x] `RecetasEndpoints.BuscarAsync` — parámetro `desde`, `400` si es negativo.

## Web

- [x] `ClienteDeApi.BuscarAsync` con `desde`.
- [x] `Buscar.razor` — acumula resultados, botón "Cargar más", reinicia
      al cambiar y reenviar el formulario.

## Android

- [x] `ClienteDeApi.buscar` con `desde`.
- [x] `AppViewModel` — acumula resultados, distingue "nueva búsqueda" de
      "cargar más" (`cargarMas: Boolean`).
- [x] `PantallaDeBusqueda` — botón "Cargar más" como pie de
      `ListaDeRecetas` (parámetro `pie` nuevo, reutilizable).

## Pruebas

- [x] `BusquedaTests` (integración): `desde` trae la página siguiente sin
      repetir la primera; `desde` negativo responde `400`; sin `desde` se
      comporta como `desde=0` (cubierto por el resto de la suite, que no
      lo manda).
- [x] `BuscarTests` (bUnit, nuevo): sin más resultados no ofrece "Cargar
      más"; con más, lo ofrece y al pulsarlo suma sin sustituir; una
      búsqueda nueva sí sustituye. Comprobado que el de acumular
      distingue de verdad: saboteado a sustituir en vez de sumar, el test
      falla; revertido, vuelve a pasar.

## Cierre

- [x] `dotnet test` en verde: 213+184+81+17+28+173, sin fallos (el
      `ConsultarSaludTests.Comprobaciones_SeLanzanEnParalelo` que había
      fallado antes por carga de la máquina pasó limpio en esta pasada).
- [x] `gradlew test` y `gradlew assembleDebug` en verde.
- [x] `CLAUDE.md` y `roadmap.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
