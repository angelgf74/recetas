# 048 · Título y descripción para buscadores

**Estado:** implementado ✅

## Qué hace

La portada de la web se presenta a los buscadores con un título que dice qué es («Recetas: tu recetario privado, en la web y en Android») y con una descripción de una frase. Además, `/robots.txt` existe de verdad.

## Por qué

La web es Blazor WebAssembly: lo que llega al pedir la página es `index.html` con el título «Recetas», sin descripción y con un «Cargando…». Un buscador tenía que elegir entre ese texto y, si ejecuta el código, las tres líneas de la portada; y «Recetas» a secas no distingue el producto de cualquier web de recetas. La ficha de Play ya se llama «Recetas: tu recetario privado».

`/robots.txt` no existía y nginx, que manda a `index.html` todo lo que no encuentra, respondía con la portada y un `200`: un buscador pedía un fichero de texto y recibía una página web.

Se detectó el 2026-12-30 al repasar las webs enlazadas desde angelgf.com.es: era una de las cinco sin descripción.

## Criterios de aceptación

- [x] `index.html` lleva `<meta name="description">`, de entre 70 y 160 caracteres.
- [x] El título de `index.html` empieza por «Recetas: » y no pasa de 60 caracteres.
- [x] La portada (`/`) deja el mismo título cuando arranca Blazor, y la descripción sigue en la página.
- [x] Las demás páginas conservan su título («Iniciar sesión · Recetas»…).
- [x] La web publicada sirve `/robots.txt` como texto, sin cerrar el paso a nada.
- [x] El texto solo afirma lo que el producto hace: fotos, búsqueda por nombre, ingrediente y tipo de plato, recetas privadas al nacer, compartir las que se elija, acceso con cuenta, web y Android.

## Fuera de alcance

- **`sitemap.xml`**: solo hay una página que indexar, la portada. Todo lo demás pide sesión.
- **Descripción en `privacidad.html` y `borrar-cuenta.html`**: son páginas a las que se llega por enlace desde la ficha de Play, no por un buscador.
- **Open Graph e imagen para compartir**: otra feature, si llega a hacer falta.
- **Contenido de la portada visible sin ejecutar código** (prerrenderizado): cambiaría cómo se publica la web.
- **«Gratis» o «sin anuncios» en el texto**: la aplicación Android lleva publicidad (013), así que no se afirma.
