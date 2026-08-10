# 033 · Más formatos al importar — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Dos lectores nuevos, `LectorDeRecetaEnMicrodatos` y `LectorDeRecetaEnRdfa`,
con la misma forma que `LectorDeRecetaEnJsonLd`: clase estática, un método
`Leer(string html) -> RecetaImportada?`, cero dependencia de HTTP. `ImportarReceta`
los encadena con `??` detrás del que ya existe. Ningún cambio en el
descargador, en el filtro SSRF ni en el endpoint: todo lo nuevo vive dentro
de la frontera que ya separaba "traer el HTML" de "entender el HTML".

## Implementación

1. **`src/Recetas.Aplicacion/Recetas.Aplicacion.csproj`** — añadir
   `PackageReference Include="AngleSharp" Version="1.5.0"`, con el mismo
   comentario sobre CVE-2026-54570 que ya lleva
   `tests/Recetas.Web.Tests/Recetas.Web.Tests.csproj`, remarcando que aquí el
   HTML analizado sí es de un tercero no confiable.
2. **`src/Recetas.Aplicacion/Recetas/LectorDeRecetaEnMicrodatos.cs`** (nuevo)
   — parsea con `AngleSharp.Html.Parser.HtmlParser`, busca el primer
   elemento con `itemscope` cuyo `itemtype` contenga un token que acabe en
   `/Recipe` (comparación por segmento de ruta, sin distinguir mayúsculas,
   para admitir `http://schema.org/Recipe`, `https://schema.org/Recipe` y
   variantes con barra final). Sobre ese elemento:
   - Recorre el subárbol buscando `[itemprop]`; cada propiedad se atribuye
     al `itemscope` más cercano (el suyo propio si lo tiene, si no el del
     ancestro más próximo) — así una propiedad de un `itemscope` anidado
     (información nutricional, valoraciones) no se cuela en la receta.
   - El valor de un elemento con `itemprop` sigue la regla de
     `schema.org`/microdatos: `content` en `<meta>`, `src` en elementos de
     medio (`img`, `source`, `video`…), `href` en `<a>`/`<link>`/`<area>`,
     `datetime` en `<time>` (con su texto como reserva), texto en cualquier
     otro caso.
   - `recipeInstructions`: si el elemento con esa propiedad tiene además
     `itemscope` (un `HowToStep`), se usa su propiedad `text` interna; si
     no, su propio valor.
3. **`src/Recetas.Aplicacion/Recetas/LectorDeRecetaEnRdfa.cs`** (nuevo) —
   mismo patrón que el de microdatos, pero con `typeof` en vez de
   `itemscope`/`itemtype` (busca un elemento cuyo `typeof` tenga un token
   igual a `Recipe` o que acabe en `:Recipe`, para cubrir tanto el `vocab`
   por defecto de `schema.org` como un prefijo `schema:`), y `property` en
   vez de `itemprop`. El límite de alcance de cada propiedad usa `typeof`
   como frontera, igual que `itemscope` en microdatos. El valor de una
   propiedad, en RDFa, mira primero el atributo `content` si existe (RDFa lo
   permite en cualquier elemento, no solo en `<meta>`), y si no, la misma
   lista de casos por etiqueta que microdatos.
4. **`src/Recetas.Aplicacion/Recetas/ImportarReceta.cs`** — la línea
   `var receta = LectorDeRecetaEnJsonLd.Leer(html);` pasa a encadenar los
   tres lectores con `??`, en el orden del `spec.md`.
5. **Tests** — `tests/Recetas.Aplicacion.Tests/Recetas/LectorDeRecetaEnMicrodatosTests.cs`
   y `LectorDeRecetaEnRdfaTests.cs`, mismo estilo que
   `LectorDeRecetaEnJsonLdTests.cs`: páginas HTML completas como constantes,
   una receta completa, ingredientes partidos, `HowToStep` anidado, un
   `itemscope`/`typeof` ajeno que no debe contaminar, página sin ninguna
   receta reconocible. Un test en `ImportarRecetaTests.cs` que compruebe el
   orden de prioridad cuando una página lleva JSON-LD y microdatos a la vez.

## Decisiones

- **AngleSharp en vez de expresiones regulares** — microdatos y RDFa
  reparten el dato en atributos de un árbol anidado; sin saber qué elemento
  es hijo de cuál no hay forma correcta de distinguir el `itemprop="name"`
  de la receta del de un `itemscope` de información nutricional colgando
  dentro. Ya es dependencia del proyecto vía bUnit, así que no añade una
  cadena de confianza nueva, solo la mueve de "solo en tests" a "también en
  producción" — motivo de más para mantenerla al día. Alternativa
  descartada: seguir con regex, que ya cuesta mantener para JSON-LD (que es
  mucho más simple) y sería frágil e incorrecto para HTML anidado.
- **Dos clases separadas y no una sola con un `enum Formato`** — microdatos
  y RDFa comparten la forma general (buscar un ítem, recorrer sus
  propiedades, resolver el valor de cada una) pero difieren en qué atributo
  marca cada cosa. Una sola clase con ramas `if (formato == Microdatos)`
  intercaladas sería más difícil de leer que dos clases cortas, cada una
  fiel a su propia gramática — mismo criterio que ya separa
  `LectorDeRecetaEnJsonLd` como su propia clase en vez de una rama dentro de
  otra cosa.
- **`HowToSection` con `itemListElement` anidado, fuera de esta feature** —
  añadir ese nivel de anidamiento sin una página real que lo use sería
  adivinar la forma exacta que tomaría, y con el criterio del propio
  `LectorDeRecetaEnJsonLd` ("lo que no encaja se ignora") un paso perdido no
  rompe la importación, solo la deja algo incompleta.
- **Orden de prioridad JSON-LD → microdatos → RDFa** — JSON-LD es el que
  pide Google, así que es el que las webs más cuidan; si una página duplica
  el marcado (frecuente durante migraciones de un formato a otro), es más
  probable que la copia desactualizada sea la más antigua de las dos.

## Riesgos

- **HTML adversario que dispare un análisis caro.** El tamaño del HTML ya
  está acotado por el tope de bytes de `DescargadorDePaginasSeguro` (011):
  esta feature no analiza nada que no estuviera ya descargado y limitado
  antes de esta feature. No se añade ningún límite nuevo porque el que ya
  existía cubre este caso igual que cubre el análisis de JSON-LD.
- **Falsos positivos: un `itemscope`/`typeof` de otra cosa con
  `itemprop="name"`/`property="name"` casual.** Mitigado por exigir que el
  elemento raíz sea explícitamente de tipo `Recipe`; una página que no
  declare ese tipo no se toca, igual que hoy con JSON-LD y `@type`.
- **Desincronía con `LectorDeRecetaEnJsonLd` si algún día cambia su
  alcance** (por ejemplo, si aprende a leer `HowToSection`). Al ser tres
  clases independientes, un cambio en una no se refleja en las otras dos
  automáticamente; queda anotado en el `spec.md` de esta feature como algo
  a revisar si se toca el lector de JSON-LD más adelante.
