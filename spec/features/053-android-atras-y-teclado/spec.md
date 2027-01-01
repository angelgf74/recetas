# 053 · Android: el botón «atrás» y el teclado

**Estado:** implementado ✅ — un criterio pendiente de ver en un teléfono (el banner con el teclado abierto)

## Qué hace

Dos arreglos en la aplicación Android, los dos sobre cosas que el teléfono da por hechas y la aplicación no atendía.

- **El botón «atrás» del sistema vuelve a la pantalla anterior** en vez de cerrar la aplicación. Desde «Mi recetario» y desde el inicio de sesión sigue saliendo, que es lo que toca: no hay nada antes.
- **Volver de una receta lleva a donde se abrió.** Abierta desde la búsqueda, vuelve a la búsqueda, con lo que se había escrito y con los resultados; abierta desde favoritas, a favoritas. Vale igual para «atrás» y para «‹ Volver».
- **Dejar de editar una receta vuelve a su ficha**, no al recetario.
- **La tecla de buscar del teclado busca.** En cualquier campo de «Buscar».
- **El teclado ya no tapa lo que hay debajo.** La pantalla se encoge hasta el borde del teclado y se puede desplazar hasta el botón; vale para todas las pantallas con campos de texto.

## Por qué

Hasta ahora «atrás» solo estaba atendido en el visor de fotos. En cualquier otra pantalla cerraba la aplicación: quien abría una receta y pulsaba «atrás» para volver al listado se encontraba en el escritorio del teléfono. Con la 052 pesa más, porque la rejilla y el filtro invitan a entrar y salir de recetas.

Al mirarlo salió que «‹ Volver» tampoco volvía: todas las pantallas llevaban al recetario. Abrir un resultado de la búsqueda y volver tiraba la búsqueda. Atender «atrás» copiando eso habría dejado el fallo a medias.

Y un fallo escondido en la búsqueda: lo escrito vivía en la pantalla y los resultados en el modelo. Salir y volver dejaba los resultados de antes bajo un formulario vacío, y «Cargar más» pedía entonces la segunda página de otra búsqueda.

Del teclado: tres campos de la búsqueda pedían la tecla de buscar y ninguno hacía nada al pulsarla. Y la aplicación se dibuja de borde a borde sin decirle al sistema qué hacer con el teclado, así que este tapaba el botón «Buscar» y obligaba a cerrarlo para llegar a él.

No toca la API ni la web.

## Criterios de aceptación

_Atrás_

- [x] Desde la ficha, la búsqueda, favoritas, ajustes y el formulario, «atrás» del sistema no cierra la aplicación.
- [x] Desde «Mi recetario» y desde el inicio de sesión, «atrás» sale de la aplicación, como hasta ahora.
- [x] Con el visor de fotos abierto, «atrás» cierra el visor y deja la ficha, como hasta ahora.
- [x] Una receta abierta desde «Mi recetario» vuelve a «Mi recetario», con el filtro por tipo que hubiera.
- [x] Una receta abierta desde la búsqueda vuelve a la búsqueda, con los campos como estaban y los mismos resultados, sin pedirlos otra vez.
- [x] Una receta abierta desde favoritas vuelve a favoritas.
- [x] Cambiar las raciones en la ficha no cambia adónde se vuelve.
- [x] Desde el formulario de una receta que se está editando se vuelve a su ficha, y desde ahí a donde se abrió; desde el de una receta nueva, al recetario.
- [x] Desde «Crear cuenta» y «Recuperar contraseña» se vuelve al inicio de sesión. «Recuperar contraseña» y «Elige tu contraseña», por test; «Crear cuenta», también en el emulador.
- [x] «‹ Volver» y «atrás» hacen lo mismo en todas las pantallas.

_Búsqueda_

- [x] Entrar en «Buscar» desde la cabecera del recetario enseña el formulario vacío y ningún resultado, aunque antes se hubiera buscado algo.
- [x] «Cargar más» pide la página siguiente de la búsqueda que se hizo, aunque después se haya cambiado un campo sin volver a buscar. Por test, no en el emulador.

_Teclado_

- [x] En «Buscar», la tecla de acción del teclado es la de buscar en todos los campos de texto, lanza la búsqueda y cierra el teclado.
- [x] Pulsar el botón «Buscar» también cierra el teclado: los resultados no quedan detrás de él.
- [x] Con el teclado abierto en «Buscar» se puede desplazar hasta el botón «Buscar» sin cerrarlo.
- [ ] Con el teclado abierto, el banner de anuncios de «Buscar» no sube encima del teclado. **Sin ver en pantalla, por eso queda sin marcar**: el emulador no carga anuncios. Comprobado solo que sin banner la rejilla llega justo hasta el teclado (ver el plan). Pendiente de verlo en un teléfono.
- [x] En el formulario de receta, con el teclado abierto se puede desplazar hasta «Guardar», y el campo en el que se escribe queda a la vista.
- [x] El inicio de sesión, el alta y el cambio de contraseña en ajustes se siguen pudiendo rellenar y enviar con el teclado abierto.

_Calidad_

- [x] Tests de JVM para la regla de «atrás», el origen de la ficha y los criterios de búsqueda, vistos fallar antes de escribir el código.
- [x] `gradlew test` y `gradlew assembleDebug` pasan sin avisos nuevos.
- [x] Visto en un emulador contra la API local.

## Fuera de alcance

- **Conservar la posición de la lista al volver.** Al volver de una receta, el listado empieza arriba, como hasta ahora; en la búsqueda eso deja el formulario a la vista y los resultados debajo. Al backlog.
- **Avisar antes de descartar un formulario con cambios.** «Atrás» en el formulario pierde lo escrito, igual que «‹ Volver» hoy y que cerrar la aplicación antes. Al backlog.
- **Recordar la última búsqueda entre sesiones.** Sigue en el backlog como idea sin decidir; aquí la búsqueda solo sobrevive a abrir una receta y volver.
- **Una pila de navegación general** o `navigation-compose`. Siguen siendo pocas pantallas con un único nivel por debajo del recetario.
- **La barra inferior y el tema**, que siguen en el backlog.
- Subir la versión y publicar en Play: paso aparte, con `gplay`.
