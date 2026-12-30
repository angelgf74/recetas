# 048 · Título y descripción para buscadores — Plan

## Enfoque

Texto estático en `wwwroot/index.html`, que es lo único que existe antes de que arranque Blazor y lo que lee un buscador que no ejecuta código. Nada de componentes nuevos ni de `HeadContent`: la descripción es la misma en todas las rutas, y las que no son la portada piden sesión.

## Implementación

1. `src/Recetas.Web/wwwroot/index.html`: título nuevo y `<meta name="description">`.
2. `src/Recetas.Web/Pages/Home.razor`: el mismo título en su `<PageTitle>`. `HeadOutlet` (`Program.cs`) sustituye el título de `index.html` por el de la página al arrancar; si la portada siguiera diciendo «Recetas», el buscador que ejecuta el código vería un título y el que no, otro.
3. `src/Recetas.Web/wwwroot/robots.txt`: `User-agent: *` y `Allow: /`. Lo sirve el `try_files $uri` de `deploy/nginx-recetas.conf` sin tocar nginx.
4. `tests/Recetas.Web.Tests/Paginas/PortadaParaBuscadoresTests.cs`: lee los ficheros del repositorio y comprueba la descripción, el título, que los dos sitios del título coinciden y que `robots.txt` existe y no cierra el paso.

## Decisiones

- **El título en dos sitios, con un test que los compara**, y no uno solo. Quitar el `<PageTitle>` de la portada no vale: al volver a ella desde otra página se quedaría el título de la anterior.
- **Descripción fija y no por página.** Poner una por ruta con `HeadContent` solo serviría a buscadores que ejecutan el código, para páginas que además no pueden ver.
- **Test sobre el texto de los ficheros**, como `ReferenciasDeProyectoTests` con los `.csproj`: lo que se vigila no lo produce ningún componente, así que bUnit no lo ve.
- **`Allow: /` sin excepciones.** Las rutas privadas no necesitan `Disallow`: sin sesión llevan al inicio de sesión, y cerrarlas en `robots.txt` no protege nada.
- **Sin `sitemap.xml`** (ver `spec.md`).

## Riesgos

- **Que `HeadOutlet` retire la descripción al arrancar.** No lo hace: solo gestiona lo que las páginas declaran. Comprobado con la web publicada en una carpeta y abierta en Chromium: portada, inicio de sesión y vuelta a la portada.
- **Que el texto envejezca** si cambia el producto (por ejemplo, otro criterio de búsqueda). El comentario de `index.html` y esta carpeta dicen de dónde sale cada afirmación.
- **Publicar reinicia la API** unos segundos, aunque no cambie: es un despliegue normal con `srv`.
