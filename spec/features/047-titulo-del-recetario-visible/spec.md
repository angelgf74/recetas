# 047 · Android: el título del recetario se ve entero

**Estado:** implementado ✅

## Qué hace

En la aplicación Android, la cabecera del recetario enseña «Mi recetario» entero y, debajo, sus cinco acciones (Nueva, Buscar, Favoritas, Ajustes, Ayuda). Hoy el título sale como «..».

## Por qué

La cabecera pone el título y las acciones en una sola fila. Las acciones se miden primero y el título se queda con lo que sobre. Con cuatro ya iba justo (la 021 tuvo que reducir el relleno de los botones) y la 044 añadió «Ayuda»: en un teléfono de unos 390 dp de ancho al título le quedan unos 20 dp, que solo dan para los puntos suspensivos. Se vio el 2026-12-12 en un teléfono real. Es la primera pantalla que se ve al entrar, y sale rota.

## Criterios de aceptación

- [x] En un teléfono de 360 dp de ancho o más, la cabecera del recetario enseña «Mi recetario» completo.
- [x] Las cinco acciones siguen en la cabecera, con el mismo texto y el mismo orden, y hacen lo mismo.
- [x] En una pantalla más estrecha, en la que las cinco acciones no quepan, ninguna queda inalcanzable: la fila se desplaza.
- [x] Las demás pantallas (ficha, buscar, favoritas, ajustes, escribir receta) conservan su cabecera de una fila con «‹ Volver».
- [x] `gradlew test` en verde y la variante de publicación compila.
- [x] No cambia nada en la API, en la web ni en `Recetas.Contratos`.

## Fuera de alcance

- **Rediseñar la cabecera** (iconos, menú de desbordamiento): cambiaría cómo se llega a Ajustes y a Ayuda, que Play exige que sean accesibles; aquí solo se arregla que el título no desaparezca.
- **Las cabeceras con «‹ Volver»**: tienen una sola acción y el título ya cabe; un nombre de receta largo se corta con puntos suspensivos, que es lo esperado.
- **La web**: su cabecera es otra y no tiene este problema.
