# 051 · Limpieza tras el rediseño

**Estado:** implementado ✅

## Qué hace

Arregla tres cosas pequeñas que salieron a la vista al hacer la 050. Ninguna añade nada: dos son defectos visibles de la web y la tercera es ruido de herramientas.

1. **La marca «Recetas» de la cabecera deja de llevar recuadro.**
2. **Una tarjeta cuya foto no se puede descargar enseña el hueco de «sin foto»**, con el icono, en lugar de un rectángulo en blanco.
3. **`dotnet format` deja de querer cambiar ficheros que nadie ha tocado.**

## Por qué

**El recuadro es un choque de clases, no una decisión.** La cabecera usa `class="marca"` con su regla en el CSS aislado del layout (`MainLayout.razor.css`), que no pide borde. Desde la 007 hay otra `.marca`, global, en `app.css`: la de las etiquetas «Publicada», «Privada» y «De otra persona», con borde, esquinas y relleno lateral. El CSS aislado de Blazor protege al componente de que sus reglas salgan, no de que entren las globales, así que el enlace de la cabecera recibe las dos. Lleva así desde la 007; se vio al rehacer la cabecera en la 050.

**El hueco en blanco parece un fallo de la página.** `FotoDeReceta` pinta un bloque vacío cuando una miniatura no llega, y en la tarjeta ese bloque pierde el borde y queda del color de la tarjeta. Una receta sin foto, en cambio, enseña el icono de la olla. Para quien mira el recetario las dos situaciones son la misma —no hay imagen que enseñar— y no puede hacer nada distinto en una que en otra.

**`dotnet format` no estaba limpio en `main`**, y quien lo lanza sobre la solución entera se encuentra el diff lleno de ficheros ajenos a lo suyo: pasó al cerrar la 050. Son cuatro causas distintas:

- **Las catorce migraciones.** EF las genera con marca de orden de bytes y con `namespace` de llaves; `.editorconfig` pide lo contrario. No es deriva: es código generado tratado como escrito a mano, y cada migración nueva lo reintroduce.
- **Tres ficheros con los `using` desordenados** (`RegistroEndpoints.cs`, `SesionesEndpoints.cs`, `BorrarCuentaTests.cs`).
- **Dos avisos de xUnit** en `ExportarDatosTests.cs`, que `dotnet format` corrige solo.
- **Una constante local en mayúscula inicial**, `PoliticaDeLaWeb` en `Program.cs`, contra la regla de nombres de `.editorconfig` (locales en minúscula inicial). Esta no se corrige sola, y con ella `--verify-no-changes` termina en error aunque no haya nada que reformatear.

## Criterios de aceptación

- [x] La marca «Recetas» de la cabecera no tiene borde, esquinas redondeadas ni relleno lateral.
- [x] Las etiquetas «Publicada», «Privada» y «De otra persona» se ven igual que antes.
- [x] Una tarjeta cuya foto de portada no se puede descargar pinta lo mismo que la tarjeta de una receta sin foto.
- [x] La portada de la ficha y su tira de miniaturas siguen avisando de que la foto no se ha podido cargar.
- [x] `dotnet format Recetas.slnx --verify-no-changes` no encuentra nada que cambiar.
- [x] Ninguna migración cambia.
- [x] `dotnet test` completo, con los de integración, en verde.

## Fuera de alcance

- **Vigilar el formato en la CI.** `.editorconfig` pide `end_of_line = crlf` y el runner de Ubuntu descarga en LF: tal cual, la comprobación fallaría en todos los ficheros. Antes hay que decidir qué final de línea manda, y eso no es limpieza.
- **La miniatura de 320 px, algo blanda en tarjetas anchas.** Es una decisión de tamaño de imagen, no un defecto.
- **El falso positivo de `srv` con los `<!--email_off-->`** al verificar la publicación. Es del proyecto `srv`.
- **Android.** No usa este CSS ni este componente.
