# 042 · Importar receta desde una URL de vídeo — Plan

## Regla que gobierna todo el diseño

**Cero cambios en el descargador, en el filtro SSRF, en el endpoint o en el
contrato de petición.** La única superficie nueva es un lector más de HTML
ya descargado — exactamente el mismo tipo de cambio que ya fue la 033 al
añadir microdatos y RDFa a la cadena de lectores de la 011.

## Implementación

1. `src/Recetas.Aplicacion/Recetas/LectorDeRecetaEnMetaEtiquetas.cs` (nuevo) — parsea el HTML con AngleSharp (ya dependencia desde la 033, sin coste nuevo). Busca `<meta property="og:title">`, `og:description`, `og:image`; si no hay OG, cae a `twitter:title`/`twitter:description` como reserva.
2. Pasa `og:description` por `SegmentadorDeTextoDeReceta` (introducido en la 041 — mismo problema: texto libre con saltos de línea, sin estructura).
3. **Filtro de calidad, más estricto que en la 041**: solo produce un borrador si el segmentador encontró `ConEncabezados == true`, o si no, al menos dos líneas que `AnalizadorDeIngrediente` reconozca con forma de ingrediente. En cualquier otro caso, `null`. Diferencia clave con la 041: allí el usuario ya decidió fotografiar una receta; aquí la URL puede ser cualquier cosa, y sin este filtro cualquier `og:description` largo generaría un borrador con apariencia de receta.
4. `src/Recetas.Aplicacion/Recetas/ImportarReceta.cs` — la cadena de lectores pasa a `LectorDeRecetaEnJsonLd.Leer(html) ?? LectorDeRecetaEnMicrodatos.Leer(html) ?? LectorDeRecetaEnRdfa.Leer(html) ?? LectorDeRecetaEnMetaEtiquetas.Leer(html)`. Va el último a propósito: es la señal más débil de las cuatro.
5. Si `og:image` resulta una URL http(s) válida, reutiliza sin cambios el flujo de descarga + limpieza EXIF que ya existe desde la 027 (mismo `IDescargadorDePaginas.DescargarImagenAsync`, mismo `ILimpiadorDeImagenes`).

## Decisiones

- **Última en la cadena de prioridad.** Es la señal más débil de las cuatro; una página con marcado estructurado nunca debería perder frente a un pie de foto.
- **Filtro de calidad obligatorio antes de aceptar el resultado.** Alternativa descartada: aceptar siempre y dejar que el usuario descarte el borrador a mano — se rechaza porque banalizaría el `422` fiable que hoy tiene la 011, y porque el coste de un falso positivo (un borrador con basura donde debería ir el nombre) es peor que el de responder `422` de más.
- **Reutiliza `SegmentadorDeTextoDeReceta` de la 041**, en vez de una heurística propia. El problema —texto libre con saltos de línea, sin estructura— es idéntico; duplicarlo mantendría dos heurísticas de "qué es un ingrediente" que con el tiempo se desincronizarían.
- **Sin lógica por plataforma.** Mismo espíritu que el error único de la 011: distinguir "esto es Instagram y no vale" de "esto no tiene receta" añadiría código frágil atado a cómo cada plataforma sirve su HTML hoy, que cambia sin aviso.
- **`yt-dlp`/subproceso, descartado.** Abriría una segunda vía de conexión saliente elegida por el usuario, fuera del único filtro SSRF auditado — justo lo que `tech-stack.md` prohíbe.
- **Navegador sin cabeza, descartado.** Mismo veto ya razonado en la 033, con el riesgo añadido de ejecutar script de un origen no confiable.

## Archivos afectados

- `LectorDeRecetaEnMetaEtiquetas.cs` (nuevo)
- `ImportarReceta.cs` (cadena de lectores)
- Tests: `LectorDeRecetaEnMetaEtiquetasTests` (nuevo), `ImportarRecetaTests` (prioridad de lectores)

## Riesgos

- **Falsos positivos de "esto es una receta".** Mitigado por el filtro de calidad; cubierto con un test explícito de página no-receta.
- **Plataformas que dejan de servir Open Graph sin sesión.** No es un fallo del código, es el límite que ya documenta la sección de honestidad del `spec.md`; no se resuelve con más código, solo se explica al usuario.
- **HTML adversario caro de analizar.** Ya cubierto por el mismo tope de bytes de `DescargadorDePaginasSeguro` que protege a los otros tres lectores; no se añade ningún límite nuevo.
