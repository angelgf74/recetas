# 042 · Importar receta desde una URL de vídeo

**Estado:** revertida ❌ — implementada, probada contra vídeos reales y
retirada. Ver "Por qué se revirtió" al final. El código ya no existe en el
repositorio; esta spec queda como registro de la investigación real, para no
repetirla si algún día se replantea.

## Qué hace

`POST /recetas/importaciones` (011) reconoce, además de lo que ya lee de
`schema.org/Recipe` en JSON-LD, microdatos o RDFa (011, 033), un cuarto
origen: la página pública de un vídeo o *reel* de una red social que no
publica ninguna receta estructurada, pero sí declara **etiquetas Open
Graph** (`og:title`, `og:description`, `og:image`) para que Facebook,
Twitter y similares generen su vista previa de enlace. Cuando el pie del
vídeo tiene pinta de receta, el borrador sale de ahí. Mismo endpoint, mismo
contrato, mismo campo de URL en la pantalla de "Nueva receta": nada nuevo
que el usuario tenga que aprender.

## Por qué

Muchas recetas hoy circulan como vídeos cortos (Reels, TikToks, Shorts) con
la receta completa escrita en el pie de foto, y hoy no hay forma de
importarlas: no llevan `schema.org/Recipe`.

## Por qué esta vía y no otra

Scrapear el vídeo en sí —sus subtítulos o su audio— exigiría o bien un
navegador sin cabeza para renderizar la página como lo haría un usuario, o
bien una herramienta externa de extracción (tipo `yt-dlp`) que abre sus
propias conexiones salientes a la dirección que el usuario ha pegado. Ambas
rutas están cerradas de antemano en este proyecto:

- Un navegador sin cabeza en el proceso de importación fue vetado
  explícitamente en la 033, por el riesgo de ejecutar script no confiable de
  un origen que no controlamos.
- Una herramienta con conexiones salientes propias rompería la regla de
  `tech-stack.md`: **toda petición saliente a una dirección que elige un
  usuario pasa por el único filtro de destino auditado**
  (`DescargadorDePaginasSeguro`). Una segunda vía de red sin ese filtro es
  exactamente el agujero que la 011 cerró.

Las etiquetas Open Graph, en cambio, ya están en el HTML que
`DescargadorDePaginasSeguro.DescargarAsync` descarga hoy sin ningún cambio:
las plataformas las sirven en el primer `GET`, sin sesión ni JavaScript,
precisamente para que los rastreadores de vista previa las vean. Leerlas es
"entender mejor un HTML que ya se había descargado" — el mismo tipo de
cambio que ya fue la 033 al añadir microdatos y RDFa.

## Honestidad sobre qué plataformas funcionan

Sin lógica específica por plataforma en el código — el lector es genérico y
solo mira etiquetas Open Graph/Twitter Card estándar. **Comprobado con
`curl` contra vídeos reales antes de dar la feature por buena**, no solo
asumido — y el resultado es peor de lo que parecía razonable esperar:

- **YouTube: el caso que peor funciona, al revés de lo que se pensaba al
  diseñar la feature.** `og:description` (y también `<meta
  name="description">`) llegan **truncados a unos 150-200 caracteres**, con
  puntos suspensivos — es un resumen para la vista previa, no la descripción
  completa del vídeo. Probado contra varios vídeos reales de "tortilla de
  patatas": ninguno traía ingredientes ni pasos en ese fragmento, así que la
  importación responderá `422` ("sin receta") en la inmensa mayoría de
  vídeos de YouTube, no solo en el caso raro. La descripción completa existe
  en la página, pero vive dentro de una estructura de datos interna de
  YouTube (no en una etiqueta `meta`), y leerla exigiría lógica atada al HTML
  concreto de esa plataforma — exactamente lo que esta feature evita a
  propósito. Confirmado además con un cuarto vídeo, en rumano
  (`watch?v=6tMhenOLNjE`, "Paste Carbonara"): el mismo problema de fondo se
  ve más claro ahí — `og:description` llega como **una sola línea sin
  saltos**, con los ingredientes separados por `•` en vez de líneas nuevas
  ("Ingrediente:• 200g Macaroane Arnos;• 1 lingură ulei de măsline;..."), así
  que ni siquiera un pie sin truncar habría bastado: `SegmentadorDeTextoDeReceta`
  parte por `\n`, y sin saltos de línea el filtro de calidad (mínimo dos
  líneas con forma de ingrediente sin encabezados) no puede pasar aunque el
  texto entero fuera la receta. Confirma que el lector es agnóstico del
  idioma —falla igual en español y en rumano, por la misma causa— y suma un
  segundo motivo de fondo, además del truncado, por el que YouTube no es una
  fuente fiable con esta técnica.
- **Instagram: comprobado, y peor que YouTube.** Probado con `curl` contra
  `https://www.instagram.com/p/CoHuBlzjwKb/` (un reel de recetas) usando el
  mismo `User-Agent` que envía `DescargadorDePaginasSeguro`
  (`RecetasBot/1.0`): la página responde `200` pero **no lleva ni
  `og:description` ni `twitter:description`**, solo `og:image`, `og:url` y un
  `twitter:title` genérico con el nombre de la cuenta. Instagram no sirve
  descripción alguna a un cliente sin sesión iniciada. `422` siempre, no solo
  cuando el pie no tiene pinta de receta — ni siquiera llega al filtro de
  calidad.
- **TikTok: sin comprobar contra una URL real** (no había una publicación de
  prueba de la que partir sin inventarse una dirección). Es razonable esperar
  el mismo problema, visto lo de Instagram, pero queda sin confirmar.

**Conclusión honesta:** esta vía funciona para pies **cortos** que quepan en
el fragmento de vista previa (algunas recetas breves de TikTok/Instagram
pueden encajar) y para páginas que no truncan su `og:description` en
absoluto, pero **no** es una forma fiable de importar la receta completa de
un vídeo largo de YouTube. Se documenta así en vez de prometer una cobertura
que la prueba real no sostiene. Queda como la mejor opción disponible dentro
de los límites que la constitución impone (sin navegador sin cabeza, sin
segunda vía de red, sin lógica por plataforma), y sigue siendo estrictamente
mejor que no tener nada: cuando funciona, ahorra teclear a mano.

## Criterios de aceptación

- [x] Una página sin `schema.org/Recipe` pero con `og:title` + `og:description`
      con pinta de receta (encabezados reconocibles, o varias líneas con
      forma de ingrediente) produce un borrador con nombre, ingredientes y
      elaboración.
- [x] Una página con `og:description` que no tiene ninguna pinta de receta
      **no** produce un borrador falso: sigue respondiendo `422`, igual que
      hoy sin JSON-LD.
- [x] Si la página lleva JSON-LD, microdatos o RDFa además de etiquetas Open
      Graph, gana el formato estructurado — nunca el pie de foto.
- [x] Si hay `og:image` con una URL http(s) válida, el borrador la trae
      descargada y limpia de metadatos, igual que en la 027.
- [x] Ningún cambio de comportamiento en `DescargadorDePaginasSeguro`: los
      tests SSRF existentes (011) siguen en verde sin modificarlos.
- [x] Mismo `502`/`422` genéricos que ya usa la 011, sin distinguir mensaje
      por dominio o plataforma.
- [x] `dotnet build`/`dotnet test` en verde.
- [x] Test de que una página cualquiera con `og:description` no relacionada
      con recetas no genera un borrador.

## Fuera de alcance

- **Scrapear el vídeo, sus subtítulos o su audio.** Solo texto ya presente
  en el HTML servido al primer `GET`.
- **`yt-dlp` o cualquier herramienta con conexiones salientes propias.**
  Violaría la regla de un único cliente HTTP auditado para destinos que
  elige el usuario.
- **Navegador sin cabeza** para páginas que renderizan con JavaScript.
  Mismo veto que ya deja anotado la 033.
- **OCR sobre `og:image`** (texto de la receta como imagen superpuesta, no
  en el pie). Comparte motor con la 041 pero es una fuente de datos
  distinta; se deja fuera hasta que haya un caso pedido.
- **Lógica específica por plataforma.** El lector es agnóstico.

## Por qué se revirtió

Probado contra cinco vídeos reales (cuatro de YouTube, uno de Instagram) antes
de dar la feature por cerrada, y el patrón se repitió en todos: `422` sin
receta, no por fallo de código sino porque la señal de la que depende esta
feature —`og:description`/`twitter:description`— **no trae la receta** en la
práctica. YouTube la trunca a ~150-200 caracteres o la sirve como una sola
línea sin saltos que el segmentador no puede partir en ingredientes;
Instagram no sirve descripción alguna sin sesión iniciada. TikTok se quedó
sin probar, pero no había motivo para esperar mejor resultado visto lo demás.

Con eso, la superficie —un cuarto lector, su filtro de calidad, sus tests—
costaba mantenimiento sin devolver casi nunca una receta de verdad: no
"funciona poco", sino que en la práctica no funciona con el contenido real
que se probó. Se retira el código (`LectorDeRecetaEnMetaEtiquetas` y su
enganche en `ImportarReceta`) y la mención en la ayuda (043). Las otras tres
vías de `ImportarReceta` —JSON-LD, microdatos, RDFa (011, 033)— no se tocan:
el problema es específico de depender del pie de un vídeo, no de la
importación por URL en general.
