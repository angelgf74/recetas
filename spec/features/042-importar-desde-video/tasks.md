# 042 · Importar receta desde una URL de vídeo — Tareas

## Aplicación

- [x] `LectorDeRecetaEnMetaEtiquetas`: `og:title`/`og:description`/`og:image`, reserva en `twitter:title`/`twitter:description`.
- [x] Filtro de calidad: encabezados explícitos o al menos dos líneas con forma de ingrediente.
- [x] `ImportarReceta` encadena el cuarto lector, el último de la lista.

## Pruebas

- [x] Receta reconocida por encabezados en `og:description`.
- [x] Receta reconocida solo por forma de ingredientes, sin encabezados.
- [x] Página sin pinta de receta → `null`/`422`.
- [x] Prioridad: JSON-LD/microdatos/RDFa ganan a las meta-etiquetas cuando coexisten.
- [x] `og:image` válida reutiliza el flujo de descarga + limpieza EXIF de la 027.
- [x] Los tests SSRF existentes (`DescargadorDePaginasSeguroTests`, `ImportacionSsrfTests`) siguen en verde sin tocarlos.

## Cierre

- [x] Prueba manual con `curl` contra URLs reales de YouTube (tres vídeos de "tortilla de patatas"): **`og:description` llega truncado a ~150-200 caracteres, nunca la receta completa** — la importación responderá `422` en la mayoría de vídeos de YouTube, no en el caso raro. Hallazgo documentado en `spec.md` ("Honestidad sobre qué plataformas funcionan"), corrigiendo la expectativa optimista con la que se diseñó la feature.
- [x] Prueba manual contra una URL real de Instagram (`https://www.instagram.com/p/CoHuBlzjwKb/`, un reel de recetas): confirmado con `curl` usando el mismo `User-Agent` que `DescargadorDePaginasSeguro` (`RecetasBot/1.0`) que la página **no lleva ni `og:description` ni `twitter:description`** — Instagram no sirve descripción alguna a un cliente sin sesión, solo `og:image`/`og:url`/`twitter:title` con el nombre de la cuenta. `LectorDeRecetaEnMetaEtiquetas.Leer` devuelve `null` antes de llegar al filtro de calidad; la importación responde `422` en todo caso, no solo cuando el pie no tiene pinta de receta. Confirma la expectativa ya anotada en `spec.md` sin comprobar. TikTok sigue sin probarse contra una URL real.
- [x] Validar contra los criterios de aceptación de `spec.md` — se cumplen todos (el lector no genera falsos positivos ni rompe nada existente); el hallazgo de YouTube es una limitación de alcance práctico, no un criterio incumplido.
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`, dejando constancia del hallazgo de YouTube.

## Revertida

- [x] Con cinco vídeos reales probados (cuatro YouTube, uno Instagram) y `422` en todos, se decide retirar la feature: la señal de la que depende no trae la receta en la práctica. Ver "Por qué se revirtió" en `spec.md`.
- [x] `LectorDeRecetaEnMetaEtiquetas.cs` y su test borrados; enganche en `ImportarReceta.cs` quitado; tests de `ImportarRecetaTests.cs` específicos de meta-etiquetas borrados.
- [x] Mención en `Ayuda.razor` ("Desde un vídeo") quitada.
- [x] Roadmap: entrada 042 marcada como revertida, sin renumerar las que siguen.
- [x] `dotnet test --filter "Categoria!=Integracion"` en verde tras la retirada.
