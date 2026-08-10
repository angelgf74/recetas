# 033 · Más formatos al importar

**Estado:** hecha

## Qué hace

Importar desde URL (011) reconoce, además del JSON-LD que ya lee, dos formas
más de marcar una receta con `schema.org/Recipe`: **microdatos**
(`itemscope`/`itemtype`/`itemprop`) y **RDFa** (`typeof`/`property`). Sigue
siendo la misma pantalla y el mismo endpoint; solo cambia cuántas páginas
saben leerse.

## Por qué

JSON-LD es el formato mayoritario porque es el que pide Google para la ficha
enriquecida, pero no el único: algunas webs de recetas —sobre todo plantillas
de WordPress más antiguas— siguen publicando microdatos, y alguna, RDFa.
Contra esas páginas, hoy `POST /recetas/importaciones` responde como si no
hubiera ninguna receta. El backlog lo dejaba anotado junto con "páginas que
montan la receta con JavaScript"; esta feature resuelve solo la primera
parte.

## Cómo decide qué leer

Se intenta en orden — JSON-LD primero, por ser el mayoritario y el más
barato de analizar — y se queda con el primero que reconozca algo:

1. `LectorDeRecetaEnJsonLd` (ya existía).
2. `LectorDeRecetaEnMicrodatos` (nuevo).
3. `LectorDeRecetaEnRdfa` (nuevo).

Una página no debería llevar más de uno de los tres a la vez, pero si los
llevara, gana JSON-LD: es la fuente que Google exige, así que es la que la
propia web más ha cuidado.

## El análisis usa un DOM de verdad, no expresiones regulares

`LectorDeRecetaEnJsonLd` no necesitaba entender HTML: el JSON-LD vive dentro
de una etiqueta `<script>` que una expresión regular localiza sin ambigüedad,
y de ahí para adentro es JSON, que sí tiene una gramática que
`System.Text.Json` ya sabe leer. Microdatos y RDFa son distintos: el dato
está repartido en atributos de un árbol de elementos anidados —una receta
puede tener un `itemscope` de "información nutricional" colgando dentro del
`itemscope` de la receta, con su propio `itemprop="name"` para el nombre del
nutriente, que no debe confundirse con el nombre de la receta—, y eso exige
saber qué elemento es hijo de cuál. Se usa **AngleSharp** para parsear el HTML
a un DOM navegable; ya es dependencia del proyecto (la arrastra bUnit en
`Recetas.Web.Tests`, fijada en la 1.5.0 por el aviso de seguridad
CVE-2026-54570 corregido en esa versión) y aquí el motivo para fijar esa
misma versión es más fuerte todavía: este lector sí analiza HTML de un
tercero no confiable, así que el aviso que en los tests era teórico aquí es
real.

## Alcance de lo que se reconoce

Igual que `LectorDeRecetaEnJsonLd`, defensivo y no exhaustivo: lo que no
encaja en los patrones más comunes se ignora en vez de romper la
importación. Cada lector nuevo entiende:

- `name` — el nombre de la receta. Sin él no hay receta que importar, igual
  que en JSON-LD.
- `recipeYield` — las raciones; se queda con el primer número.
- `recipeIngredient` — una línea por cada elemento con esa propiedad,
  pasada por `AnalizadorDeIngrediente` como ya hace JSON-LD.
- `recipeInstructions` — un paso por cada elemento con esa propiedad. Si el
  elemento es a su vez un ítem anidado (`HowToStep`), se lee su propiedad
  `text`; si no, se usa su propio texto.
- `image` — la primera imagen declarada.

**No cubierto:** pasos agrupados en `HowToSection` con una lista anidada de
`itemListElement` (JSON-LD sí lo soporta). Es un nivel más de anidamiento que
no se ha visto en ninguna página real de prueba para RDFa o microdatos;
añadir el código sin un caso real que lo justifique sería adivinar.

## Criterios de aceptación

- [x] Una página con microdatos completos (nombre, raciones, ingredientes,
      pasos, imagen) se importa igual de bien que una con JSON-LD. Cubierto
      por `LectorDeRecetaEnMicrodatosTests.UnaRecetaCompleta_SeLeeEntera`.
- [x] Una página con RDFa completo, igual. Cubierto por
      `LectorDeRecetaEnRdfaTests.UnaRecetaCompleta_SeLeeEntera`.
- [x] Los pasos como `HowToStep` anidado se leen tanto en microdatos como en
      RDFa. Cubierto en los mismos tests de receta completa.
- [x] Sin `name` reconocible, la importación responde "sin receta", como ya
      hace hoy con JSON-LD. Cubierto por `UnaRecetaSinNombre_NoDevuelveNada`
      en ambos lectores.
- [x] Un `itemscope` o `typeof` ajeno a la receta (información nutricional,
      valoraciones, autor) no contamina los campos de la receta. Cubierto
      por `UnItemscopeAjeno_NoContaminaLosCampos` /
      `UnTypeofAjeno_NoContaminaLosCampos`, con sabotaje verificado: quitado
      el filtro de alcance, el test cae y devuelve el nombre del `itemscope`
      ajeno; revertido, vuelve a pasar.
- [x] Si la página lleva JSON-LD y microdatos a la vez, se usa el JSON-LD.
      Cubierto por `ImportarRecetaTests.ConJsonLdYMicrodatosALaVez_GanaJsonLd`.
- [x] Una página sin ninguno de los tres formatos sigue respondiendo "sin
      receta", igual que hoy. Cubierto por los tests ya existentes de
      `ImportarRecetaTests` (no tocados) más
      `UnaPaginaSinMicrodatos_NoDevuelveNada` / `UnaPaginaSinRdfa_NoDevuelveNada`.
- [x] El resto de la feature 011 (validación de la URL, SSRF, foto vía 027)
      no cambia: estos lectores solo entran una vez que el HTML ya está
      descargado. No se ha tocado `DescargadorDePaginasSeguro` ni el filtro
      de destino; los tests previos de `ImportarRecetaTests` sobre eso
      siguen en verde sin modificarlos.

## Fuera de alcance

- **Páginas que montan la receta con JavaScript.** El servidor no ejecuta
  JavaScript al importar — sería añadir un navegador sin cabeza al proceso
  de importación, con el propio riesgo de ejecutar script de un origen no
  confiable. Queda anotado aparte en el backlog.
- **`HowToSection` anidado** en microdatos y RDFa (ver más arriba).
- **Microformatos** (`hRecipe`, con clases CSS en vez de atributos): en
  desuso desde que `schema.org` existe; ninguna página de prueba lo usa.
