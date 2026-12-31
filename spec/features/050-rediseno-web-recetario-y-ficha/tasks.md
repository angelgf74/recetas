# 050 · Web: recetario en rejilla y ficha más visual — Tareas

_Checklist accionable derivada del `plan.md`. Tareas pequeñas y concretas; marca `[x]` al completarlas._

## Foto mediana (API)

- [x] Constante `AnchoDeFotoMediana` y métodos `GuardarMedianaAsync` / `AbrirMedianaAsync` en los puertos.
- [x] Tests de aplicación: mediana al subir, generación perezosa, `PuedeVerla` antes de generar, receta ajena privada.
- [x] `GestionDeFotos.ObtenerMedianaAsync` y parte común con la miniatura.
- [x] `AlmacenDeFotosEnDisco`: sufijo `-med` y borrado de los tres archivos, con test.
- [x] Endpoint `GET /recetas/{id}/fotos/{fotoId}/mediana` y tests de integración (`401`, `404`, ancho máximo, no amplía).

## Listados

- [x] `ClienteDeApi.DescargarFotoMedianaAsync` y parámetro `Tamano` en `FotoDeReceta`.
- [x] Componente `TarjetaDeReceta` y uso en «Mi recetario», «Favoritos» y «Buscar».
- [x] Rejilla en `app.css`, token `--ancho-listado` y `.pagina-ancha`.
- [x] Filtro por tipo en `MisRecetas.razor`, con tests.

## Navegación

- [x] Iconos nuevos en `Icono.razor`.
- [x] Barra inferior en `MainLayout`, «Salir» en la cabecera, sin botón de menú.
- [x] Tests de `MainLayout` al día.

## Ficha

- [x] `PasosDeElaboracion` con tests.
- [x] Portada grande, tira solo con varias fotos.
- [x] Bloque de datos, botones − / +, ingredientes con casilla, pasos numerados.
- [x] Acciones de autor e «Imprimir» con texto (`Confirmacion` con icono y texto).
- [x] `@media print` revisado.
- [x] Tests de `FichaDeReceta` al día.

## Cierre

- [x] `dotnet test` completo y `dotnet format` sobre lo que toca la feature. (Sobre la solución entera reformatea 18 ficheros ajenos —migraciones y `using`—: deriva anterior, que no es de aquí.)
- [x] Recorrido en el navegador a 320, 360 y 1280 px: listados, filtro, barra, ficha con y sin fotos. La impresión, aplicando las reglas de `@media print` sobre la página, no con el diálogo de imprimir.
- [x] `CLAUDE.md` y `tech-stack.md` con el endpoint y el tamaño nuevos; ayuda de la aplicación si hace falta.
- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
