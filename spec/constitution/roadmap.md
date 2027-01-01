# Roadmap

_Orden y estado de las features. Cada entrada apunta a su carpeta en `features/`._

## Hecho ✅

1. **[001 · Esqueleto y persistencia](../features/001-esqueleto-y-persistencia/spec.md)** — solución .NET con las capas hexagonales, PostgreSQL conectado, migración inicial y `GET /salud` recorriendo el camino completo. La regla de dependencias queda vigilada por tests.
2. **[002 · Cuentas de usuario](../features/002-cuentas-de-usuario/spec.md)** — alta en dos pasos con verificación por correo, inicio de sesión con JWT, límites de frecuencia y esqueleto de la web Blazor con sus tres pantallas. Queda pendiente de puesta en producción configurar SPF/DKIM y los secretos en el servidor.

3. **[003 · Recetas privadas](../features/003-recetas-privadas/spec.md)** — crear, editar, ver y borrar recetas propias, con ingredientes como entidad de catálogo compartido. Toda receta nace privada y un usuario no alcanza las de otro.

4. **[004 · Fotos](../features/004-fotos/spec.md)** — subir, servir y borrar imágenes desde el disco del servidor, por endpoint autenticado. El binario nunca entra en PostgreSQL.

5. **[005 · Publicar y despublicar](../features/005-publicar-y-despublicar/spec.md)** — transición de visibilidad y lectura de recetas ajenas publicadas. Incluyó la limpieza de metadatos EXIF de las fotos, que era su requisito previo: publicar sin quitarlos habría expuesto la ubicación de los usuarios.

6. **[006 · Búsqueda multicriterio](../features/006-busqueda-multicriterio/spec.md)** — por nombre, ingredientes y tipo de plato, combinables, insensible a mayúsculas y acentos. Alcanza las recetas propias y las publicadas por otros, nunca las privadas ajenas.

7. **[007 · Web completa](../features/007-web-completa/spec.md)** — el resto del cliente Blazor sobre el esqueleto que dejó la 002: recetario propio, ficha, edición, fotos, publicación y búsqueda, con sesión persistente y rutas protegidas.

8. **[008 · Recuperar contraseña](../features/008-recuperar-contrasena/spec.md)** — enlace de un solo uso por correo para volver a entrar, con la mecánica de la 002 pero caducando en una hora en vez de veinticuatro. Primera feature salida del backlog. Deja anotado que restablecer **no cierra las sesiones ya abiertas**: es consecuencia de los JWT sin estado de la 002.

9. **[009 · Fotos en los listados](../features/009-fotos-en-los-listados/spec.md)** — el recetario y la búsqueda dejan de ser texto puro. Trae miniaturas generadas con ImageSharp, que es lo que hace viable pintar una foto por tarjeta: el archivo original llega a 8 MB y viaja en base64. Las fotos anteriores estrenan miniatura la primera vez que se piden, sin script de relleno.

10. **[010 · Escalar cantidades](../features/010-escalar-cantidades/spec.md)** — una receta puede decir para cuántas raciones es, y la ficha ajusta las cantidades a otro número de comensales. El valor no está en multiplicar sino en **redondear a cantidades medibles**, que es regla de negocio: por eso vive en el dominio y el ajuste se pide al servidor en lugar de calcularse en el navegador.

11. **[011 · Importar receta desde URL](../features/011-importar-desde-url/spec.md)** — pegar un enlace rellena el formulario leyendo el `schema.org/Recipe` de la página. **De una en una y sin guardar nada**: el usuario revisa y guarda, que es lo que la mantiene dentro del "no es un catálogo editorial" de `mission.md`. Estrena peticiones salientes desde el servidor a destinos que elige un usuario, con todo lo que eso obliga a defender (SSRF).

12. **[012 · Android: esqueleto usable](../features/012-android-esqueleto/spec.md)** — aplicación nativa en Kotlin + Compose contra la misma API: sesión, recetario, ficha y búsqueda. Se parte igual que se partió la web (002 esqueleto, 007 resto) y por lo mismo. **Sin AdMob**, que arrastra trabajo que no es código.

13. **[013 · Anuncios en Android](../features/013-anuncios-en-android/spec.md)** — banner de AdMob al pie del recetario y de la búsqueda, y **ninguno en la ficha**, que es la pantalla que se lee cocinando. Consentimiento del RGPD con UMP antes de pedir el primer anuncio, y opción de revocarlo desde Ajustes, que Play exige. La web no lleva publicidad ni la llevará.

14. **[014 · Android: paridad con la web](../features/014-android-paridad-con-la-web/spec.md)** — crear y editar recetas, fotos, publicar, escalar cantidades e importar desde URL. Es a la 012 lo que la 007 fue a la 002.

15. **[015 · Denunciar contenido](../features/015-denunciar-contenido/spec.md)** — denunciar una receta pública ajena, con aviso por correo al responsable y retirada por su parte. Sale de una exigencia concreta: Play no publica una aplicación donde los usuarios comparten contenido si no hay forma de denunciarlo **y** de actuar. Estrena una tercera pregunta de permisos —quién modera— que deliberadamente **no** vive en el dominio y solo abre despublicar.

16. **[016 · Darse de baja](../features/016-darse-de-baja/spec.md)** — borrar la cuenta desde la aplicación, con la contraseña como confirmación, más la página pública que Play exige. El borrado lo orquesta la aplicación y no la base de datos: `recetas.autor_id` no tiene clave foránea, así que borrar al usuario dejaría sus recetas vivas y sin dueño, y ninguna cascada habría tocado los archivos del disco.

17. **[017 · Salud del almacenamiento](../features/017-salud-del-almacenamiento/spec.md)** — `GET /salud` comprueba también el disco de las fotos, no solo la base de datos, y dice qué pieza falla. Es lo que hace útil una sonda externa: un monitor que mira el código HTTP no puede saber nada del disco por su cuenta. De paso destapó que el almacén de fotos no creaba su directorio al arrancar —los *singleton* se construyen perezosamente—, así que `/salud` habría dado un falso positivo tras cada despliegue.

18. **[018 · Tests de la web](../features/018-tests-de-la-web/spec.md)** — bUnit para los componentes donde una condición decide qué acciones se ofrecen, que es donde ha fallado dos veces. Y de rebote lo que más urgía: al referenciar `Recetas.Web`, **`dotnet test` por fin la compila**. Antes no lo hacía, comprobado rompiéndola a propósito: 540 pruebas en verde y salida `0`. Un test de arquitectura vigila que esa referencia no desaparezca.

19. **[019 · Exportar mis datos](../features/019-exportar-mis-datos/spec.md)** — descargar en un `.zip` todas tus recetas y tus fotos, con un `datos.json` legible y un `LEEME.txt` que lo explica. Es el derecho de portabilidad del RGPD que la 016 dejó fuera, y la otra mitad de "el autor manda sobre sus datos": irse sin poder llevarse nada es una puerta cerrada con llave. El paquete se escribe sobre la respuesta según se genera, sin cargar las fotos en memoria.

20. **[020 · Aviso de retirada](../features/020-aviso-de-retirada/spec.md)** — cuando el responsable retira una receta de la parte pública, su autor recibe un correo: qué receta, que no se ha borrado nada y a quién escribir. Es lo que separa moderar de censurar, y la 015 lo dejó anotado a propósito. De paso saca la retirada de `GestionDeRecetas`: mientras era idéntica a que el autor dejara de compartir, un parámetro `esResponsable` bastaba; en cuanto una avisa por correo y la otra no, dejaron de ser la misma operación y comparten solo la ruta.

21. **[021 · Favoritos privados](../features/021-favoritos-privados/spec.md)** — marcar una receta para volver a encontrarla, y una pantalla con lo marcado. **Solo lo ve quien lo marca**: no hay recuento ni forma de que el autor se entere, y ese hueco en el contrato es la feature, no un detalle.

    Nació como "valorar recetas de 0 a 5 estrellas" y se cambió a propósito. `mission.md` descarta las valoraciones por su nombre, y el motivo está en la frase siguiente: *"público significa consultable, no conversable"*. Una nota numérica, aunque no lleve texto, hace competir a las recetas entre sí. Los favoritos resuelven el caso de uso real —volver a lo bueno que te encontraste— sin nada de eso. Con las estrellas se cayó también **"3 recetas con 4 o más estrellas no ven publicidad"**: atar la monetización a una puntuación pública la vuelve falsificable con un par de cuentas, porque el alta solo pide un correo.

    La marca **sobrevive a que la receta deje de ser visible, pero la lista no la enseña**: el filtro de visibilidad va en la consulta, o los favoritos serían una forma de seguir viendo lo que alguien dejó de compartir.

22. **[022 · Visor de fotos](../features/022-visor-de-fotos/spec.md)** — la ficha pasa a una tira de miniaturas y la foto se abre a tamaño completo sobre la página. La ganancia no es el visor: es que **la ficha deja de descargar todos los archivos enteros** —y en base64, un 33 % más— solo para enseñar la receta. No se podía hacer antes porque el endpoint de fotos exige cabecera de autorización y una imagen no se puede enlazar, así que sin visor la foto grande quedaba inalcanzable. Ni un endpoint nuevo: todo estaba desde la 009. Teclado y foco con Blazor, **sin JavaScript**, porque la política de seguridad de contenido no admite `unsafe-inline` y eso falla solo en producción.

23. **[023 · Cambiar contraseña desde dentro](../features/023-cambiar-contrasena-desde-dentro/spec.md)** — con la sesión iniciada, cambiarla sabiendo la actual, sin pasar por el correo. La 008 dejó este caso fuera a propósito. Sigue el mismo orden que `BorrarCuenta`: se verifica la contraseña actual antes que validar la nueva, al revés que en el restablecimiento por correo, donde no hay ningún token de un solo uso que proteger de una errata. Avisa por correo al terminar, mismo patrón que la baja y la retirada por moderación: quien no lo pidió sabe que su contraseña está comprometida justo cuando más lo necesita.

24. **[024 · Etiquetas libres](../features/024-etiquetas-libres/spec.md)** — palabras libres sobre una receta ("sin gluten", "rápido", "de la abuela"), complemento de `TipoDePlato` y no sustituto. Calco exacto del catálogo de ingredientes (003/006): una entidad de vínculo explícita (`EtiquetaDeReceta`) en lugar de un many-to-many implícito de EF, precisamente para no reabrir el terreno de la trampa de EF que documenta este archivo — clave `Guid` puesta por el dominio colgada de un padre ya rastreado. Buscar por etiqueta usa el mismo filtro **Y** que los ingredientes, y hereda su garantía de seguridad: el filtro de visibilidad va primero en la misma consulta, así que una etiqueta de una receta privada ajena nunca se puede usar para inferir nada.

25. **[025 · Elegir la foto de portada](../features/025-elegir-foto-de-portada/spec.md)** — el autor designa cuál de sus fotos representa a la receta, en vez de que sea siempre la más antigua. `Receta.FotoDePortada` pasa de puramente derivada a tener una preferencia opcional por delante, con caída automática a la derivada si la elegida se borra. La columna que guarda la elección lleva clave foránea a `fotos` con `ON DELETE SET NULL` — una referencia cruzada entre `recetas` y `fotos` a propósito, con red por partida doble: el dominio limpia la referencia en `QuitarFoto`, y la relación de EF hace *fixup* del lado cliente aunque nadie lo llame. Comprobado quitando cada red por separado: ninguna de las dos es la única que sostiene el comportamiento observable, y hizo falta un test que mirara el campo interno para pillar la que sí.

26. **[026 · Convertir unidades al escalar](../features/026-convertir-unidades-al-escalar/spec.md)** — 500 g que se doblan pasan a leerse "1 kg", no "1000 g". Método nuevo (`EscalarConUnidad`) en vez de un parámetro booleano en `Escalar`, mismo criterio que separó `RetirarPorModeracion` en la 020: dos comportamientos que dejan de significar lo mismo no comparten camino. Solo se activa al pedir raciones explícitamente — la ficha en reposo y el formulario de edición piden lo mismo sin ese parámetro, y convertir siempre habría hecho que editar una receta guardada en gramos mostrara kilogramos y guardarla sin tocar ese campo cambiara la unidad guardada por el simple hecho de haberla mirado.

27. **[027 · Importar también la foto](../features/027-importar-tambien-la-foto/spec.md)** — la imagen del `Recipe` de `schema.org` se descarga, se limpia de metadatos y viaja en el borrador; el cliente la sube tras crear la receta, porque `POST /recetas/importaciones` sigue sin crear nada. Ni un `HttpClient` nuevo ni un `ConnectCallback` nuevo: la descarga de la imagen reutiliza el mismo cliente endurecido de la 011, con el núcleo de descarga extraído a un método compartido.

    **Nota sobre cómo se comprobó de verdad**, porque es una lección que vale para más que esta feature: los primeros tests contra `127.0.0.1` y direcciones internas fijas pasaban igual con protección que sin ella, porque en la máquina de desarrollo no hay nada escuchando ahí — "bloqueado" y "no hay nadie" dan el mismo resultado observable. El test que sí distingue levanta un servidor de verdad en bucle local, listo para responder, y comprueba que el descargador nunca llega a hablar con él. Comprobado saboteando el código a propósito: con un cliente sin protección, ese test falla; los de direcciones fijas no se enteran.

28. **[028 · Android: al día con la web](../features/028-android-al-dia/spec.md)** — favoritos (021), visor de fotos (022), cambiar la contraseña con la sesión iniciada (023), etiquetas libres (024), elegir la foto de portada (025) y que la foto también se importe desde una URL (027), más los dos filtros de búsqueda —tipo de plato y etiqueta— que la 006 le dio a la web y Android nunca pidió. La 026 no exigió nada: la conversión de unidades la decide el servidor y Android ya sabía pintar kilogramos y litros. Mismo enfoque que la 014: la API no gana ni un endpoint, todo es cliente.

29. **[029 · Paginar la búsqueda](../features/029-paginar-busqueda/spec.md)** — `GET /recetas/busqueda` admite `desde`, un desplazamiento para pedir la página siguiente sin cambiar el tope de 50 por respuesta. La 006 lo dejó anotado como "la mitad barata del problema... entra cuando el tope moleste". Web y Android sustituyen el aviso de "afina la búsqueda" por un botón "Cargar más" que suma a lo ya visto; volver a buscar con otro criterio sí sustituye y vuelve a `desde=0`. Sin cursor por fecha+identificador a propósito: un desplazamiento simple puede saltarse o repetir una fila si algo se edita entre páginas, aceptado porque no compensa la complejidad al volumen actual.

30. **[030 · Exportar los favoritos](../features/030-exportar-favoritos/spec.md)** — `datos.json` (019) suma una lista `favoritos` con nombre y tipo de plato de cada receta marcada, propia o ajena. Resuelve la tensión que el backlog dejó anotada sin decidir: solo el identificador no sirve de nada, la receta entera sería colarle a alguien el trabajo de otra persona en su propio paquete. La resolución es el término medio —lo mismo que ya ve cualquiera con acceso a la receta, nunca su contenido—, y el `LEEME.txt` se precisa para decirlo así. Reutiliza `ListarFavoritasAsync` (021) tal cual: mismo filtro de visibilidad, sin consulta nueva.

31. **[031 · Android sin conexión](../features/031-android-sin-conexion/spec.md)** — el recetario y cada receta que se abre se guardan en el dispositivo —texto y miniaturas, nunca fotos a tamaño completo—, y si una petición falla se enseña la copia guardada con un aviso de cuándo se guardó. Solo repliegue tras un fallo, nunca un modo aparte; sin escalado offline, porque el redondeo es del servidor (010) y enseñarlo sin haberlo vuelto a pedir sería mentir sobre las cantidades. Cerrar sesión y borrar la cuenta limpian la copia, para que una cuenta nueva en el mismo dispositivo no herede sin red lo de la anterior. Probado en el dispositivo real con wifi y datos apagados de verdad.

32. **[032 · Enviar sugerencias](../features/032-enviar-sugerencias/spec.md)** — desde "Mi cuenta" (web) y Ajustes (Android), con sesión iniciada, hacia el gestor de sugerencias externo (`gestorsugerencias-api.angelgf.com.es`). Resuelve las tres decisiones que el backlog dejó pendientes: la API de Recetas hace de intermediaria (mismo patrón que Brevo para el correo), se manda el correo de la cuenta —lo resuelve el servidor, nunca el cliente— y no hace falta ninguna cabecera contra el gestor porque su contrato publicado no la exige. A diferencia de una denuncia, no hay nada guardado localmente que sobreviva a un fallo del envío: por eso el fallo se le devuelve a quien sugiere, en vez de tragárselo.

33. **[033 · Más formatos al importar](../features/033-mas-formatos-al-importar/spec.md)** — importar desde URL (011) reconoce, además de JSON-LD, microdatos y RDFa. Un DOM real (AngleSharp) en vez de expresiones regulares, porque el dato vive repartido en atributos de un árbol anidado y hay que saber qué `itemprop`/`property` pertenece a qué `itemscope`/`typeof` para que la información nutricional de una receta no se cuele como si fuera el nombre. JSON-LD sigue ganando si una página lleva más de un formato a la vez. Queda fuera —y sigue en el backlog— reconocer páginas que montan la receta con JavaScript.

34. **[034 · El registro de nginx guarda la IP real](../features/034-log-nginx-con-ip-real/spec.md)** — `deploy/nginx/recetas` define su propio `log_format` con la cabecera de Cloudflare en vez de `$remote_addr` (siempre el túnel), con reserva a este último si la cabecera faltara. Con nombre propio y limitado a este sitio: el `nginx.conf` compartido de la máquina, que sigue afectando a las demás aplicaciones del servidor, queda fuera de lo que este repositorio versiona y por tanto fuera de esta feature.

35. **[035 · Cerrar sesiones al cambiar la contraseña](../features/035-cerrar-sesiones-al-cambiar-contrasena/spec.md)** — cambiar o restablecer la contraseña, darse de baja, o pulsar el botón manual "Cerrar todas las sesiones" (Mi cuenta / Ajustes) invalidan cualquier JWT anterior. Se prefirió una versión de credenciales comparada en cada petición (`JwtBearerEvents.OnTokenValidated`) a una lista de revocación por token: solo hace falta cerrar "todas las de esta cuenta", nunca una suelta. Vuelve a poner una consulta en el camino de cada petición autenticada —justo lo que la 002 evitó al elegir JWT sin estado—, decisión de arquitectura consciente y no un descuido. De paso cierra también el hueco de la baja (016): un usuario borrado ya no puede seguir usando su token, por la misma vía y a propósito. Tokens de refresco quedan fuera, aparte en el backlog.

36. **[036 · La columna de clave primaria pasa a snake_case](../features/036-columna-id-en-snake-case/spec.md)** — las ocho tablas con clave simple tenían su columna de clave como `"Id"`, entrecomillada por la mayúscula, mientras el resto de columnas ya estaba en snake_case: cada configuración de EF llamaba `HasColumnName` en todas sus propiedades salvo, sistemáticamente, en la que declaraba `HasKey`. Sin efecto observable fuera de la base de datos —EF entrecomilla siempre—, pero rompía cualquier consulta escrita a mano sin comillas. Una migración de `RenameColumn`, revisada con `dotnet ef migrations script` antes de aplicarla. De paso, la convención snake_case queda explícita en `tech-stack.md` por primera vez: antes solo se podía leer en el código.

37. **[037 · Vista imprimible de una receta](../features/037-vista-imprimible/spec.md)** — un botón en la ficha abre el diálogo de impresión del navegador. Ni plantilla nueva ni PDF generado en el servidor: un bloque `@media print` sobre la misma `FichaDeReceta.razor` decide qué de esa misma página vale la pena en papel —fuera navegación, fotos, favoritos, acciones de autor, moderación y denuncia—. Disponible para cualquiera que pueda ver la receta, no solo su autor: es una forma de consultar, no de administrar. Solo web; Android queda fuera, sin una vía de impresión nativa que nadie haya pedido.

38. **[038 · Buscar por lo que tienes](../features/038-buscar-por-lo-que-tienes/spec.md)** — un campo nuevo, "Lo que tienes", ordena los resultados por cuántos ingredientes de la receta no están en esa lista, primero los que menos faltan. No filtra —una receta a la que le falta todo sigue apareciendo, la última—, así que se combina sin conflicto con el filtro Y de "Ingredientes" (006), que sigue exigiendo que estén todos. El recuento se calcula como subconsulta agregada dentro de la misma consulta EF, validado directamente contra PostgreSQL real antes de dar la traducción por buena, para no romper el principio ya fijado en 006/029 de filtrar y ordenar en la consulta, nunca cargando de más para descartar en memoria. Cierra de paso el "ordenar por relevancia" que la 006 dejó fuera de alcance por falta de un caso de uso real.

39. **[039 · Tiempo de preparación buscable](../features/039-tiempo-de-preparacion/spec.md)** — campo opcional en `Receta`, mismo patrón que `Raciones` (010): sin valor por defecto, porque las recetas que ya existen no dicen cuánto tardan. La búsqueda suma "listo en máximo N minutos", un techo —no un rango— que descarta también lo que no declara tiempo: lo que no se puede confirmar, no cuenta como que sí, igual que el resto de criterios de 006/038. A diferencia de `Raciones`, sí entra en `ResumenDeReceta`: es la propia columna, sin ninguna consulta de más, y sin mostrarlo el filtro no se explica por sí solo.

40. **[040 · Android: imprimir y exportar mis datos](../features/040-android-imprimir-y-exportar/spec.md)** — cierra los dos únicos huecos de paridad que quedaban con la web, los dos dejados a propósito como "si se pide, se añade" en sus features originales (019 y 037). Imprimir usa `PrintManager` con un `WebView` que nunca se muestra, solo para generar el `PrintDocumentAdapter` de un HTML sin fotos —mismo espíritu que `window.print()` en la web—. Exportar trae el mismo `.zip` de la 019 y lo ofrece por el selector de compartir del sistema en vez de una "carpeta de descargas" que Android no tiene, servido por un `FileProvider` acotado a un subdirectorio propio del caché, nunca al caché entero.

41. **[041 · Importar receta desde una foto (OCR)](../features/041-importar-desde-foto/spec.md)** — caso de uso hermano de `ImportarReceta` (011), no una ampliación suya: el disparador es un archivo, no una URL, así que no hay SSRF que contener y sí un motor de OCR nuevo del que depender. Reconoce el texto con **PaddleOCR en local** (`Sdcb.PaddleOCR` + `LocalFullModels.LatinV5`), sin cuenta ni coste ni envío de fotos a un tercero — descartados Azure/Google Vision por eso mismo, y Tesseract por peor precisión. Los modelos viajan **incrustados en el paquete NuGet**, sin ningún fichero que desplegar a mano en el servidor. `SegmentadorDeTextoDeReceta` reparte el texto reconocido entre nombre, ingredientes y elaboración por encabezados ("Ingredientes"/"Elaboración"...) o, en su ausencia, por una heurística de reserva. Endpoint propio, `POST /recetas/importaciones/foto`, cuerpo binario como las subidas de fotos, con su propio límite de frecuencia. Mordedura real durante el desarrollo: `Sdcb.PaddleOCR.Models.Local` declara su dependencia de `LocalV5` como `>= 3.0.0`, y sin fijarla a la 3.3.1 explícitamente NuGet resuelve la mínima, que no trae los modelos — el `.csproj` lleva el comentario.

42. ~~**[042 · Importar receta desde una URL de vídeo](../features/042-importar-desde-video/spec.md)**~~ — **implementada y luego revertida.** Un cuarto lector, `LectorDeRecetaEnMetaEtiquetas`, leía las etiquetas Open Graph/Twitter Card del pie de un vídeo cuando no había `schema.org/Recipe`. Probada contra cinco vídeos reales (cuatro de YouTube, uno de Instagram): `422` en los cinco — YouTube trunca `og:description` a ~150-200 caracteres o la sirve en una sola línea sin saltos que el segmentador no puede partir en ingredientes; Instagram no sirve descripción alguna sin sesión iniciada. La señal de la que dependía la feature no traía la receta en la práctica, así que se retiró: código, tests y la mención en la ayuda (043) fuera. Detalle completo en `spec.md` ("Por qué se revirtió"), que se conserva como registro de la investigación real.

43. **[043 · Página de ayuda en un modal](../features/043-ayuda/spec.md)** — botón "Ayuda" en la cabecera, visible en toda página con sesión o sin ella (cubre alta e inicio de sesión), que abre un modal con la guía de uso de la aplicación entera: cuenta, recetario, búsqueda, ajustar raciones, las dos importaciones, imprimir/exportar y denunciar. Mismo patrón de diálogo accesible que el visor de fotos (022) — foco al abrir, Escape para cerrar, sin JavaScript propio — pero con estado abierto/cerrado interno al componente, como `Confirmacion`, y tarjeta clara en vez de fondo oscuro porque aquí hay párrafos que leer, no una foto. Contenido estático en el propio componente: es texto de la aplicación, no un dato de usuario ni algo que deba administrarse sin desplegar.

44. **[044 · Android: importar desde foto y ayuda](../features/044-android-foto-y-ayuda/spec.md)** — cierra los dos huecos de paridad que dejaron la 041 y la 043 sin llegar a Android, mismo espíritu que la 040 con la 019/037. Importar desde foto reutiliza el selector de imágenes que ya usaba subir una foto a una receta existente y el mismo endpoint que la web, `POST /recetas/importaciones/foto`; ayuda es un `AlertDialog` de Material3 con el mismo contenido que `Ayuda.razor`, colgado de un botón nuevo en `Barra` junto a Nueva/Buscar/Favoritas/Ajustes. Sin cámara en vivo —el selector reutilizado tampoco la ofrece— y sin ayuda en las pantallas previas a iniciar sesión, que no comparten `Barra`. De paso corrige un contrato que habría reventado en cuanto se usara: `RespuestaDeImportacion.origen` era no nulable en Android, y el servidor no manda ese campo cuando la importación viene de una foto.

45. **[045 · No publicar la configuración local](../features/045-no-publicar-configuracion-local/spec.md)** — `dotnet publish` copiaba todos los `appsettings*.json`, así que el `appsettings.Development.json` de quien despliega (clave JWT y contraseña de la base de desarrollo, sin la de Brevo) viajaba al servidor en cada release, legible por cualquier usuario. Excluido en `Recetas.Api.csproj` con `CopyToPublishDirectory="Never"`, junto a la plantilla `Example`, y retiradas a mano las copias de las cinco releases. Producción nunca lo cargó. Detectado al portar el despliegue a Jornal.

46. **[046 · Anuncios de prueba en la copia instalada por USB](../features/046-anuncios-de-prueba-por-usb/spec.md)** — probar el APK de publicación en un teléfono antes de subir, como manda `CLAUDE.md`, servía anuncios reales a quien desarrolla: tráfico inválido, con la cuenta de publicador y sus otras diez aplicaciones en juego. La regla de la 013 solo cubría la compilación de depuración. Ahora la app mira quién la instaló: sin instalador o con el de `adb` pide el bloque de prueba de Google; con cualquier otro, o si no se puede leer, el de la compilación, para que un fallo ahí nunca deje sin ingresos a la copia de Play. La decisión queda en el registro (`adb logcat -s Anuncios`). No se registra el teléfono como dispositivo de prueba (su identificador no se conoce al compilar) y la copia de prueba interna de Play sigue con anuncios reales. Comprobado en un teléfono en las dos ramas: copia por `adb` el 2026-12-12 («Instalador: null (anuncios de prueba)» y rótulo «Anuncio de prueba») y copia de Play el 13 con la 1.2.1 («Instalador: com.android.vending» y anuncio de un anunciante real en pantalla). Ojo al probar: con un DNS privado que bloquee publicidad la carga falla con «Ad failed to load : 0» y parece un fallo de la app.

47. **[047 · Android: el título del recetario se ve entero](../features/047-titulo-del-recetario-visible/spec.md)** — la cabecera del recetario ponía el título y las acciones en una sola fila, y en una `Row` los botones se miden antes: con la quinta acción («Ayuda», 044) al título le quedaban unos 20 dp y salía como «..» en la primera pantalla que se ve al entrar. Ahora el título va en su línea y las cinco acciones debajo, repartidas por el ancho y con desplazamiento horizontal si no caben (pasa por debajo de unos 350 dp). Se descartó un menú de desbordamiento: tres acciones y el título siguen sin caber en 360 dp, y escondería Ajustes, por donde se llega a las opciones de privacidad de los anuncios. Las cabeceras con «‹ Volver» no cambian. Visto en un teléfono real el 2026-12-12 y comprobado en él el 13, también en estrecho.

48. **[048 · Título y descripción para buscadores](../features/048-descripcion-para-buscadores/spec.md)** — la web es Blazor WebAssembly y lo único que llega antes de arrancar es `index.html`, que se titulaba «Recetas» a secas y no llevaba descripción: un buscador solo tenía el «Cargando…». Ahora el título es «Recetas: tu recetario privado, en la web y en Android», como la ficha de Play, y hay una descripción de una frase que solo afirma lo que el producto hace (no dice «gratis» ni «sin anuncios»: Android lleva publicidad). El título está en dos sitios, `index.html` y el `<PageTitle>` de la portada, porque `HeadOutlet` lo sustituye al arrancar; un test los compara. `/robots.txt` existe de verdad: antes nginx respondía con la portada y un `200`. Sin `sitemap.xml`: solo se indexa la portada. Comprobado con la web publicada en una carpeta y abierta en Chromium.

49. **[049 · Paquetes con avisos de seguridad](../features/049-paquetes-con-avisos/spec.md)** — al publicar la 048 se vio que NuGet marcaba tres dependencias con una vulnerabilidad de gravedad alta, las tres de denegación de servicio; aquí salen como advertencia y nadie las había visto. Corregidas dos: `Microsoft.Bcl.Cryptography` (transitiva de `JwtBearer` y `JsonWebTokens`, de la 10.0.2 a la 10.0.16 con una referencia directa en Infraestructura) y `Microsoft.Extensions.Validation` (subiendo los paquetes de Blazor de la 10.0.9 a la 10.0.16, a la par del runtime con el que ya se publica la web). Queda fuera `YamlDotNet`, que arrastra la biblioteca de OCR: su corrección está dos versiones mayores más allá y, por lo que se ve en este código, no es alcanzable (Recetas no lee YAML; lo lee el OCR de sus propios modelos). Comprobado con la suite completa y con el recorrido entero con sesión en Chromium, sobre la web publicada en una carpeta contra la API local. El de `YamlDotNet` se miró después y se queda, con una nota en el `.csproj` de Infraestructura: la versión 3.3.2 de la biblioteca de OCR tampoco lo arregla, y el único YAML que se lee aquí es el del modelo incrustado en el paquete.

50. **[050 · Web: recetario en rejilla y ficha más visual](../features/050-rediseno-web-recetario-y-ficha/spec.md)** — la web enseñaba las recetas como una lista de filas con una miniatura de 5,5rem y escondía la navegación de móvil tras un botón de menú: la foto, que es lo que distingue una receta de otra, era lo más pequeño de la pantalla. Ahora «Mi recetario», «Mis favoritos» y «Buscar» son una rejilla de tarjetas con la foto arriba (dos columnas en móvil, las que quepan desde 40rem), «Mi recetario» se filtra por tipo de plato sin pedir nada al servidor —solo con los tipos que hay—, y en móvil hay una barra fija al pie con los cinco destinos; «Salir» pasa a la cabecera para no desaparecer con el menú. La ficha abre con la portada en grande, un bloque con tiempo, raciones y número de ingredientes, botones − y + junto al campo de raciones (que se queda: de 4 a 12 son ocho toques), ingredientes que se tachan según se van echando —estado de la pantalla, no se guarda— y pasos numerados salvo que el autor ya los numerase. Las acciones de autor llevan su nombre escrito, no solo un icono. **Toca la API**: la portada grande chocaba con la 022, que dejó de descargar el archivo completo al abrir la ficha, y la miniatura de 320 px se ve borrosa a ese ancho; hay un tamaño nuevo de 960 px, `GET /recetas/{id}/fotos/{fotoId}/mediana`, que se genera y se borra igual que la miniatura y, como ella, nunca antes de comprobar `PuedeVerla`. Se descartó un `?ancho=` libre: sería un generador de archivos a petición de quien llama. **Android no cambia**: su cabecera se fijó en la 047 y la barra inferior tendría que convivir con el banner de AdMob; irá en su propia feature de paridad. Comprobado con la suite completa y en Chrome a 320, 360 y 1280 px contra la API local; la vista impresa, aplicando sus reglas sobre la página y no con el diálogo de imprimir. Sin probar en iOS, donde importan el relleno del área segura y el zoom de los campos.

51. **[051 · Limpieza tras el rediseño](../features/051-limpieza-tras-el-rediseno/spec.md)** — tres cosas pequeñas que salieron a la vista al hacer la 050. La marca «Recetas» de la cabecera llevaba recuadro desde la 007 sin que nadie lo hubiera decidido: su clase, `marca`, se llamaba igual que la de las etiquetas «Publicada» y «Privada» de `app.css`, y el CSS aislado de Blazor impide que las reglas de un componente salgan, no que las globales entren; la de la cabecera pasa a `marca-de-la-aplicacion`. Una tarjeta cuya foto no se podía descargar quedaba como un rectángulo en blanco; ahora enseña el mismo hueco con el icono que una receta sin foto, y solo en los listados (`PortadaDeReceta`): la ficha sigue avisando de que la foto no ha cargado, porque allí la foto existe. Y `dotnet format` vuelve a salir limpio: las migraciones se marcan como código generado en `.editorconfig` en vez de reformatearlas —EF las escribe con marca de orden de bytes y `namespace` de llaves, y la siguiente lo reintroduciría—, más tres ficheros con los `using` desordenados, dos avisos de xUnit y una constante local mal nombrada en `Program.cs`. Queda fuera vigilar el formato en la CI: `.editorconfig` pide CRLF y el runner descarga en LF, y antes hay que decidir cuál manda.

## Siguiente 🔜

_Las siete features del plan inicial están hechas. Lo siguiente sale del backlog._

_El orden no es caprichoso: **005 depende de que existan recetas (003)**, y **006 solo tiene sentido cuando hay algo público que buscar (005)**. Las reglas de visibilidad se prueban en cuanto nacen, no al final._

_La web se parte en dos a propósito: la **002** levanta el esqueleto porque el enlace de verificación necesita una página donde aterrizar, y la **007** construye el resto una vez la API está completa. Entre medias (003–006) la validación es por tests de integración y peticiones HTTP directas, sin invertir en interfaz para features que aún se están moviendo._

## Backlog / ideas 💡

### Antes que ninguna feature nueva ⚠️ · las tres hechas

_Con la aplicación publicada hay datos de otras personas dentro. Estas tres no
añadían nada visible y eran las que evitan perderlo todo. Se cerraron el 7 y 8 de
agosto de 2026; se dejan aquí, tachadas, porque lo que hay que **mantener** vivo
—restaurar de vez en cuando, no ignorar los avisos— se olvida antes si el motivo
desaparece de la lista._

- ~~**Copias de seguridad.**~~ **Hecho y probado de extremo a extremo.** Las dos
  piezas —bases con `pgbackup.sh`, fotos con `deploy/backup-ficheros.sh`—,
  automáticas por cron y sincronizadas a OneDrive con `rclone`. El **8 de agosto
  de 2026** se recorrió el ciclo entero: copia local, subida, descarga desde
  OneDrive, extracción en limpio y `diff -r` contra el original. Idénticas.
  Conviene repetirlo de vez en cuando: lo que se estropea en silencio no es el
  script, es el testigo de acceso a OneDrive.

- ~~**El repositorio no tiene remoto.**~~ **Hecho.** Está en
  [github.com/angelgf74/recetas](https://github.com/angelgf74/recetas), público y
  con `README`. Se comprobó antes de subirlo que ni el almacén de firma, ni las
  credenciales de Brevo, ni ninguna contraseña habían entrado nunca en la
  historia. **Lo que sigue viviendo solo en un disco es el almacén de firma de
  Android** (`recetas-release.jks`), y con razón: quien lo tenga puede publicar
  actualizaciones en tu nombre. Guardarlo aparte es cosa tuya, no del
  repositorio.

- ~~**Vigilancia del servicio.**~~ **Hecho.** `/salud` comprueba base de datos y
  disco (017), y un monitor de UptimeRobot lo consulta cada cinco minutos desde
  fuera del servidor, avisando por correo si deja de responder `200`. Externo a
  propósito: un vigilante en la misma máquina se cae con ella.

### Calidad

_Las dos primeras salen de fallos que ya han ocurrido en este proyecto, no de
buenas prácticas en abstracto._

- ~~**Meter `Recetas.Web` en la cadena de verificación** y **tests de interfaz.**~~
  Las dos con la **018**: resultó que el arreglo natural de la primera —un
  proyecto de tests que referencia la web— era exactamente lo que hacía falta
  para la segunda.

- ~~**Integración continua.**~~ **Hecha.** `.github/workflows/verificar.yml`, en
  cada empujón y en cada solicitud de cambios: la solución .NET —con la suite
  entera, porque el runner trae Docker— y la aplicación Android en depuración.
  **No despliega nada**: desplegar sigue siendo deliberado con `srv subir --publicar`
  (antes `publish.ps1`), que exige el árbol limpio para que la release salga de un commit.

- ~~**Comprobar que el límite de peticiones distingue a los usuarios.**~~
  **Comprobado el 9 de agosto de 2026 contra producción, y funciona.** Se agotó
  el límite de inicio de sesión desde una IP externa (10 permitidos, el 11 con
  `429`) y acto seguido una petición **directa a Kestrel desde el servidor**
  respondió `401`, no `429`.

  Eso lo demuestra: sin las cabeceras de reenvío, todo el tráfico externo llegaría
  a Kestrel como `127.0.0.1` —cloudflared y nginx están ambos en local—, o sea el
  mismo cubo que la petición local, y habría salido limitada.

### Producto y mantenimiento

- ~~**Publicar en Google Play**~~ — **hecho el 7 de agosto de 2026**, en producción y solo para España: [com.angelgf.recetas](https://play.google.com/store/apps/details?id=com.angelgf.recetas). El camino completo, con lo que exigió cada declaración, queda en `android/play/publicar.md`.

  **Los enlaces profundos, comprobados el 9 de agosto de 2026 con la aplicación instalada desde la tienda.** `pm get-app-links` pasó de `1024` —verificación fallida, con la copia instalada por cable— a `verified`, y abrir una dirección del dominio lanza la aplicación en lugar del navegador.

  Eso confirma de paso la decisión delicada de aquel día: en `assetlinks.json` va la huella del certificado con el que **Play refirma** (`4A:7E:85:…`), no la de subida. Con la de subida seguiría fallando, y sin ningún error que lo explicara: el enlace simplemente abriría el navegador.
- **Tokens de refresco** — el JWT sigue durando 7 días sin renovación silenciosa. Se planteó junto con "cerrar sesiones al cambiar la contraseña" y se decidió aparte: la 035 resolvió la revocación (versión de credenciales) sin tocar la duración del token.
- **Páginas que montan la receta con JavaScript, al importar.** El servidor no ejecuta JavaScript al traer una página (011/033): un navegador sin cabeza en el proceso de importación traería su propio riesgo, al ejecutar script de un origen no confiable.


- **Actualizar ImageSharp a la 4.0, cuando llegue la licencia comunitaria.** Solicitada el 8 de agosto de 2026; hay clave de prueba hasta el **6 de noviembre**. **No migrar antes de tener la definitiva**: la 4.0 no compila sin clave, así que hacerlo con la de prueba pone fecha de caducidad al build. Sin urgencia, además: la 3.1 sigue recibiendo parches de seguridad. Cuando toque, la clave va fuera del control de versiones —el repositorio es público— y hay que revisar los cambios de API.



- **Exención de publicidad por recetas compartidas** — quien tenga diez recetas públicas deja de ver anuncios. **Se puede hacer sin tocar la API**: Android ya recibe la visibilidad de cada receta en `GET /recetas` y puede contarlas él, así que `tech-stack.md` sigue intacto.

  Dos objeciones antes de hacerla: premiar por **cantidad** empuja a publicar por publicar, que es justo el contenido que la 015 obliga a moderar; y si alguien despublica una receta y baja de diez, **le vuelven los anuncios**, que se lee como castigo y no hay forma de explicarlo bien en la interfaz.

- **Exención de publicidad manual (`SinPublicidad` en `usuarios`)** — marcar cuentas concretas que no ven anuncios. **Choca con `tech-stack.md`**, que dice que la API no se entera de que hay publicidad: no hay forma elegante de esquivarlo, porque es un campo sobre publicidad en el contrato, y ponerle un nombre neutro solo escondería la excepción. Hacerla es **cambiar la constitución**, no añadir una feature. Antes conviene concretar para quién es: si son unas pocas cuentas conocidas, puede que no haga falta el campo.

### Ideas nuevas, sin decisión tomada

_Propuestas del 10 de agosto de 2026, ninguna con spec todavía. Se ajustan a `mission.md`: ninguna es red social, planificador ni catálogo editorial._

- **Notas privadas por receta** — un campo de texto libre que solo ve el autor ("la próxima vez, menos sal"). Mismo hueco que los favoritos (021): privado, no puntúa, no compara una receta con otra. Distinto de una valoración, que `mission.md` descarta explícitamente.
- **Android: al día con la 050** — rejilla de tarjetas, filtro por tipo, portada grande con el tamaño mediano, ingredientes que se tachan y pasos numerados. La barra inferior es la parte dudosa: la 047 acaba de fijar la cabecera con sus cinco acciones, y al pie del recetario ya está el banner de AdMob; antes de moverla hay que mirar qué dice la política de AdMob sobre anuncios pegados a la navegación.
- **Recordar el último filtro de búsqueda** — pulido de interfaz, sin dato nuevo en el servidor: vive en `localStorage`/preferencias locales, igual que la sesión.

> Cada feature nueva se crea como `features/NNN-nombre-feature/` con `spec.md`, `plan.md` y `tasks.md` antes de tocar código.
