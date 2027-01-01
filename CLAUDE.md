# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Estado actual del repositorio

El producto se usa entero desde el navegador. Qué features están hechas y qué viene después: `spec/constitution/roadmap.md`.

**Web:** portada, alta en dos pasos, login, recuperar contraseña en dos pasos, recetario en rejilla de tarjetas con filtro por tipo, ficha, crear/editar, fotos, publicar y buscar. En móvil la navegación es una barra fija al pie (050); desde 40rem, la fila de la cabecera. La sesión vive en `localStorage`; `ManejadorDeAutenticacion` pone la cabecera en cada petición y centraliza el `401`, y `RutaProtegida` redirige al login. Ninguna página construye peticiones a mano.

Endpoints: `GET /salud`, `POST /registro/solicitudes`, `POST /registro/completar`, `POST /contrasena/solicitudes`, `POST /contrasena/restablecer`, `POST /sesiones`, `GET|DELETE /yo`, `GET /yo/datos`, `PUT /yo/contrasena`, `POST /yo/sesiones/cerrar`, `GET|POST /recetas`, `GET /recetas/busqueda` (`?nombre=`, `?ingrediente=` repetible, `?etiqueta=` repetible, `?tipo=`, `?desde=` para paginar), `GET /recetas/favoritas`, `GET|PUT|DELETE /recetas/{id}`, `POST|DELETE /recetas/{id}/publicacion`, `PUT|DELETE /recetas/{id}/favorito`, `POST /recetas/importaciones`, `POST /recetas/importaciones/foto`, `POST /recetas/{id}/denuncias`, `POST /recetas/{id}/fotos`, `GET|DELETE /recetas/{id}/fotos/{fotoId}`, `PUT /recetas/{id}/fotos/{fotoId}/portada`, `GET /recetas/{id}/fotos/{fotoId}/miniatura`, `GET /recetas/{id}/fotos/{fotoId}/mediana` y `POST /sugerencias` (todos protegidos salvo salud, alta, recuperación de contraseña e inicio de sesión).

**Búsqueda:** hay columnas `nombre_para_busqueda` en `recetas` e `ingredientes`, con el texto en minúsculas y sin acentos. Se rellenan con `TextoParaBusqueda.Normalizar`, y **el texto guardado y el de la consulta deben pasar por esa misma función**: si divergen, las búsquedas no encuentran nada y no falla nada. No se usa la extensión `unaccent` porque instalarla exige privilegios que el despliegue no tiene.

**Dos flujos de token por correo, en tablas separadas a propósito:** `solicitudes_de_registro` (alta, 24 h) y `solicitudes_de_contrasena` (restablecimiento, 1 h). Comparten forma pero no significado; unificarlas con un campo "tipo" haría que cada consulta tuviera que acordarse de filtrarlo, y olvidarlo una vez permitiría canjear un enlace de alta por un cambio de contraseña ajena.

**Cambiar la contraseña, restablecerla, darse de baja o pulsar "Cerrar todas las sesiones" invalidan cualquier JWT emitido antes (035).** `Usuario.VersionDeCredenciales` viaja como claim y se compara contra la base de datos en `JwtBearerEvents.OnTokenValidated` (`Program.cs`) en **cada** petición autenticada de la API — vuelve a poner una consulta en ese camino, justo lo que la 002 evitó al elegir JWT sin estado. Decisión de arquitectura consciente, no un descuido: la consulta es barata (una fila por `Id`, `IRepositorioDeUsuarios.ObtenerVersionDeCredencialesAsync`, no el `Usuario` entero) y el coste de no poder cerrar una sesión robada es mayor. Sigue sin poder revocarse un token suelto, solo "todos los de esta cuenta a la vez": para eso haría falta una lista de revocación, que se descartó por más almacenamiento para resolver un problema más pequeño que el que hay. **Desplegar esta feature cerró todas las sesiones existentes una vez**, porque los JWT anteriores no llevaban el claim.

## Permisos: tres preguntas distintas

- `Receta.EsDe(usuarioId)` — **solo el autor**. Gobierna editar, borrar, publicar, y subir o borrar fotos.
- `Receta.PuedeVerla(usuarioId)` — autor **o** receta publicada. Solo para leer la receta y descargar sus fotos.
- **Ser el responsable del servicio** (015) — no vive en la entidad: es el correo de `Moderacion:CorreoDelResponsable`, comparado con el del JWT en la capa de API. **Solo abre despublicar recetas públicas ajenas**, nunca editar, borrar, ni ver privadas. Se pasa como parámetro explícito a `CambiarVisibilidadAsync` para que no se cuele en otras operaciones, y hay tests de que no lo hace.

Confundirlas permitiría a cualquiera modificar recetas públicas ajenas. Los nombres son distintos a propósito.

La **única excepción** es la retirada por moderación, y **no es un parámetro de `GestionDeRecetas`**: vive en `RetirarPorModeracion` (020). Comparte la ruta `DELETE /recetas/{id}/publicacion` con el autor que deja de compartir —para quien pulsa es la misma acción— pero la retirada **avisa por correo al autor** y despublicar lo propio no. El endpoint intenta primero la vía del autor y solo cae en la moderación si la receta no es suya y quien pide es el responsable; así el responsable despublicando lo suyo no se autoenvía un aviso.

**Favoritos (021) — el filtro está en la lectura, no en la escritura.** La marca (`favoritos`, clave compuesta usuario+receta) **no se borra cuando el autor despublica**: quien decide qué sale es `ListarFavoritasAsync`, que comprueba la visibilidad **de ahora dentro de la consulta**. Si ese filtro se cae, marcar una receta antes de que la retiren se convierte en acceso permanente a ella. Marcar exige `PuedeVerla` —lo propio también vale—; desmarcar no exige nada, o quedaría una fila que su dueño no puede quitar. **No hay recuento de favoritos en ninguna respuesta**, y el hueco es deliberado: un contador es la valoración que `mission.md` descarta, con otro nombre.

**Denunciar (015) es lo que permite publicar en Play.** Play obliga a que una aplicación donde los usuarios comparten contenido tenga forma de denunciarlo **y** de actuar. `POST /recetas/{id}/denuncias` guarda la denuncia **y luego** avisa por correo: si el envío falla, la denuncia sigue existiendo. Denunciar dos veces lo mismo responde igual pero no duplica ni vuelve a avisar. Retirar **despublica, no borra**: el autor conserva su receta.

**Importar desde URL (011) — el único sitio donde el servidor pide una dirección que escribe un usuario.** Eso es SSRF, y `DescargadorDePaginasSeguro` es lo que lo contiene: `ConnectCallback` que valida **la IP a la que se conecta** (validar al resolver el nombre deja abierto el DNS rebinding), redirecciones a mano con tope porque cada salto hay que volver a comprobarlo, tope de bytes y de tiempo, y solo HTML. `ComprobadorDeDireccionesPublicas` tiene la lista de rangos; **cualquier cambio ahí va con test**. El error es **el mismo** para "dirección interna", "no responde" y "no existe": si distinguiera, el endpoint sería un escáner de la red del servidor. No quitar ninguna de esas defensas sin entender cuál tapa qué.

**Importar también descarga la foto (027), con el mismo `DescargadorDePaginasSeguro`.** `DescargarImagenAsync` no es un cliente nuevo: comparte `HttpClient` y `ConnectCallback` con `DescargarAsync` a través de un núcleo común (`DescargarBytesAsync`), precisamente para no reabrir el hueco que la 011 cerró. La imagen se detecta por bytes y se limpia de EXIF con el mismo `ILimpiadorDeImagenes` que las fotos subidas por el usuario — una foto de un tercero puede llevar la ubicación de quien la hizo, no de quien importa. **Probar esto es más difícil de lo que parece:** contra `127.0.0.1` fijo, un cliente sin protección y uno protegido dan el mismo resultado si no hay nada escuchando ahí. El test que de verdad distingue levanta un servidor real en bucle local y comprueba que nunca se le habla.

`POST /recetas/importaciones` **no crea nada**: devuelve un borrador que rellena el formulario. Es lo que mantiene la feature dentro del "no es un catálogo editorial" de `mission.md`, junto con que sea de una en una.

**Escalar cantidades (010):** `Receta.Raciones` es opcional; sin ese dato no se puede escalar y la ficha no lo ofrece. `GET /recetas/{id}?raciones=N` devuelve las cantidades ajustadas y **no escribe nada**: escalar es leer. El cálculo va en `EscaladoDeCantidades`, en el dominio, porque lo que importa no es multiplicar sino **redondear a cantidades medibles** —contables a media unidad, gramos y mililitros a entero, el resto a cuartos, y nunca a cero—, y eso es regla de negocio: en Blazor quedaría fuera del alcance de Android. `AlGusto` y `Pizca` no escalan. Se escala **siempre desde lo guardado**, nunca desde lo ya escalado, para no acumular redondeos.

**Convertir unidades al escalar (026):** gramo y mililitro pasan a kilogramo y litro cuando el resultado llega a 1000 — solo hacia arriba, solo esos dos pares. Vive en `EscaladoDeCantidades.EscalarConUnidad`, aparte de `Escalar`, y `Receta.EscalarA` solo llama a la versión que convierte **cuando de verdad se ha pedido escalar** (`PuedeEscalarseA`). La ficha en reposo y el formulario de edición piden la receta sin `?raciones=`, así que nunca ven la conversión: si la vieran, editar algo guardado en gramos mostraría kilogramos, y guardar sin tocar ese campo cambiaría la unidad guardada por el hecho de haberla mirado.

**Miniaturas (009):** cada foto tiene una versión reducida en el mismo directorio, con sufijo `-min`. No lleva fila propia ni identificador: su ruta se deriva de la foto. Las fotos subidas antes de la 009 no tienen miniatura hasta que alguien la pide: se genera y se guarda en esa primera petición. **Esa generación perezosa va después de comprobar `PuedeVerla`**, o sería una puerta trasera a las fotos privadas ajenas.

**Foto mediana (050):** un tercer tamaño, 960 px y sufijo `-med`, para la portada de la ficha. Existe porque la miniatura (320 px) se ve borrosa a ese ancho y el archivo completo es justo lo que la ficha dejó de descargar en la 022 —viaja en base64, un 33 % más—; el completo sigue pidiéndose solo al abrir el visor. Mismas reglas que la miniatura, y por el mismo camino (`GestionDeFotos.ObtenerReducidaAsync`): se genera al subir, perezosamente para las fotos anteriores **y siempre después de `PuedeVerla`**, y `BorrarAsync` se lleva los tres archivos. Es un endpoint fijo y no un `?ancho=` a propósito: un ancho libre dejaría a quien llama fabricar archivos en el disco del servidor.

**Ingredientes tachados y filtro por tipo (050) son estado de la pantalla**, no datos: no se guardan ni viajan a la API. Las marcas van por posición del ingrediente, que es lo que no cambia al ajustar raciones.

**Foto de portada (009, elección explícita desde la 025):** `Receta.FotoDePortada` es la elegida por el autor (`FotoDePortadaElegidaId`) si sigue existiendo, y si no la más antigua — sigue siendo derivada para quien no elige nada. La columna que guarda la elección tiene FK a `fotos.Id` con `ON DELETE SET NULL`, una referencia cruzada a propósito entre `recetas` y `fotos`; el dominio además limpia esa misma columna en `QuitarFoto`. Las dos redes son independientes: quitar cualquiera de las dos por separado no rompe el comportamiento observable, solo deja el agregado con una referencia colgada por dentro que ningún consumidor externo llega a notar.

**ImageSharp está fijado en la 3.1**: la 4.0 exige clave de licencia en tiempo de compilación y el proyecto no compila sin ella. Actualizar rompe el build, no solo la licencia.

**Enviar sugerencias (032) pasa por la API, nunca directo del cliente al gestor externo** (`gestorsugerencias-api.angelgf.com.es`), mismo patrón que Brevo para el correo: una sola llamada saliente, decidida en un solo sitio, sin CORS que abrir en un servicio de un tercero. El correo que viaja es el de la cuenta, resuelto por el servidor a partir del JWT — nunca del cuerpo de la petición, como el resto de la API. **A diferencia de una denuncia (015), aquí no hay nada guardado localmente**: una sugerencia no persiste en este proyecto, solo se relaya, así que un fallo del gestor externo se le devuelve a quien la mandó (`502`) en lugar de tragárselo como hace `GestionDeDenuncias` con un correo que falla — tragárselo aquí perdería la sugerencia sin dejar rastro en ningún sitio. Por defecto usa un adaptador de consola, como Brevo antes de activarlo: `Sugerencias:UsarServicioReal` en `false` hasta que se active a propósito.

## Dos trampas de EF que ya han mordido

- **Nunca acceder a `.Valor` de un objeto valor convertido dentro de una consulta LINQ** (`ingrediente.Nombre.Valor`). Compila y revienta en ejecución con "The LINQ expression could not be translated", que llega al cliente como un `500`. Se compara el objeto completo y EF aplica el conversor a los parámetros.
- **Las entidades con clave `Guid` generada por el dominio necesitan `ValueGeneratedNever()`** si se cuelgan de un padre ya rastreado. Si no, EF ve la clave rellena, deduce que la fila existe y emite `UPDATE` en lugar de `INSERT`; el error es un `DbUpdateConcurrencyException` de "0 filas afectadas" que no menciona la causa. A las que se añaden con `Add()` no les pasa, porque EF marca el grafo entero como nuevo. Es la razón por la que `IngredienteDeReceta` y `EtiquetaDeReceta` (024) son entidades de vínculo explícitas con clave compuesta, y no un many-to-many implícito de EF: un many-to-many reintroduciría este mismo terreno para una relación que no lo necesita.

La `constitution/` es la fuente de verdad: leerla antes de proponer nada. `spec/features/NNN-nombre-feature/` **no es una feature real**: es el molde a copiar.

## Flujo de trabajo obligatorio (SDD)

El proyecto sigue desarrollo dirigido por especificación: **primero spec, luego plan, luego tareas, y solo entonces código**. Antes de escribir cualquier implementación:

1. Crear `spec/features/NNN-nombre-feature/` con el siguiente número libre (`001`, `002`, …), copiando la plantilla.
2. `spec.md` — qué hace, por qué, criterios de aceptación verificables con sí/no.
3. `plan.md` — enfoque técnico, pasos con archivos afectados, decisiones y riesgos. Debe respetar `constitution/tech-stack.md`.
4. `tasks.md` — checklist accionable; marcar `[x]` según se avanza.
5. Implementar y validar.
6. Mover la feature a "Hecho" en `spec/constitution/roadmap.md`.

**La constitución manda:** si una feature choca con `mission.md` o `tech-stack.md`, se replantea la feature, no la constitución.

Si el usuario pide implementar algo sin spec previa, crear primero la carpeta de feature con los tres archivos.

## Qué es el producto

Recetario en la nube, **de acceso solo con cuenta**. El alta es en **dos pasos con verificación de correo**: el usuario indica su correo, recibe un enlace y al abrirlo elige contraseña; solo entonces existe la cuenta. Los usuarios guardan recetas con fotos. Cada receta es **privada** (nace así, solo el autor) o **pública** (visible para cualquier usuario registrado). No hay acceso anónimo a nada. Búsqueda por nombre, ingredientes y tipo de plato.

No es una red social (sin comentarios, valoraciones ni seguidores), ni planificador de menús, ni catálogo curado. Detalle en `spec/constitution/mission.md`.

## Arquitectura

Todo en C#/.NET 10 sobre un servidor de red local, expuesto vía túnel Cloudflare, publicado con `srv`.

- **API REST** — arquitectura hexagonal, EF Core, PostgreSQL, JWT. Fotos en el disco del servidor, nunca en la BD. Correo transaccional por la API HTTP de **Brevo**, tras el puerto `IEnviadorDeCorreo` (en desarrollo y tests se sustituye por un adaptador que no envía nada real).
- **Web** — Blazor WebAssembly. Cliente estático que consume la API por HTTP; sin reglas de negocio. CSS propio con tokens en variables y estilo aislado por componente: sin framework CSS ni biblioteca de componentes.
- **Android** — Kotlin + Compose en `android/`, **proyecto Gradle aparte de la solución .NET**: `dotnet build` no lo compila y `gradlew` no compila lo otro. Desde la 012 existe el esqueleto —sesión, recetario, ficha, búsqueda—; desde la 014 escribe recetas igual que la web, y desde la 028 está al día con todo lo que la web sumó después (favoritos, visor de fotos, cambiar contraseña, etiquetas, portada, importar la foto), desde la 031 guarda el recetario y las recetas ya abiertas para poder verlas sin red —repliegue tras un fallo, nunca escritura offline—, y desde la 044 también importa desde foto y tiene ayuda en la aplicación. Desde la 052 tiene lo que la 050 dio a la web —rejilla de tarjetas, filtro por tipo, portada con la foto mediana, ingredientes que se tachan y pasos numerados—, **salvo la barra inferior**, que sigue en el backlog. Lleva **publicidad AdMob** desde la 013 (banner al pie del recetario y de la búsqueda, ninguno en la ficha; consentimiento con UMP), única monetización del producto y solo en esa superficie: la web y la API no la conocen ni la mencionan en el contrato. Que el anuncio llegue a salir depende además de la consola de AdMob (mensaje de consentimiento): el estado está en `android/README.md`, apartado AdMob.

Dos reglas que atraviesan todo el diseño:

1. **Las dependencias apuntan hacia dentro.** `Api` → `Aplicacion` → `Dominio`; `Infraestructura` implementa los puertos del dominio. Si el dominio necesita un `using` de EF o ASP.NET, el diseño está mal.
2. **La API se diseña como si Android ya existiera.** Nada de endpoints a medida de Blazor: un solo contrato para todas las superficies.

Los DTOs viven en un proyecto compartido (`Recetas.Contratos`) entre API y web, para que el contrato no se duplique.

## Reglas que no se negocian

Están en `spec/constitution/tech-stack.md` (secciones "Convenciones" y "Límites duros"). Las de mayor impacto al escribir código:

- Autorización **siempre** en servidor. Blazor WASM corre en el navegador del usuario: su código es visible y manipulable.
- **Todo endpoint exige JWT salvo registro e inicio de sesión.** Sin sesión, `401`. Incluye las fotos: la carpeta de imágenes no se sirve como estáticos, sale por endpoint autenticado.
- Pedir una receta privada ajena devuelve `404`, no `403` — un `403` confirmaría que existe.
- Contraseñas solo con derivación con sal; nunca en claro ni con hash rápido.
- El token de verificación del alta es un **secreto**: generador criptográfico (no `Guid`/`Random`), guardado hasheado, de un solo uso y con caducidad. Fuera de los logs.
- El paso 1 del alta responde igual exista o no ya ese correo — si no, filtra qué direcciones tienen cuenta.
- Una receta pública muestra su contenido, no el correo de su autor.

## Comandos

La solución es `Recetas.slnx` (formato .NET 10), **no** `.sln`. La app Android tiene sus propios comandos, en `android/README.md`: usa el **JDK 21 de Android Studio** (no el del sistema) y llega a la API local con `adb reverse tcp:5199 tcp:5199`, no con `10.0.2.2`, porque esa entra por la red y la para el cortafuegos.

```
docker compose up -d                       # PostgreSQL local — puerto 5433 del host, no 5432
dotnet run --project src/Recetas.Api       # API en http://localhost:5199
dotnet run --project src/Recetas.Web       # web en http://localhost:5200 (necesita la API)
dotnet test                                # suite completa (integración necesita Docker)
dotnet test --filter "Categoria!=Integracion"             # sin Docker
dotnet test --filter "FullyQualifiedName~NombreDelTest"   # un test concreto
dotnet format                              # estilo
```

En desarrollo **no se envía correo real**: el enlace de alta se escribe en el log de la API con el prefijo `[CORREO SIMULADO]`. De ahí se saca el token para completar un alta en local.

El 5432 lo ocupa otro proyecto en esta máquina; por eso el compose publica el 5433. Los comandos `dotnet ef` necesitan `ASPNETCORE_ENVIRONMENT=Development` para ver la cadena de conexión local.

Lista completa, incluidas migraciones de EF, en la sección "Comandos" de `tech-stack.md`. Mantener ambos sitios sincronizados.

## Despliegue

Con `srv` (skill `servidor`), desde la raíz del repo: `srv.json` publica la web Blazor en `https://recetas.angelgf.com.es` y la API en `https://recetas-api.angelgf.com.es` (salud `/salud`, puerto 54009), con la base `recetas`, las migraciones por bundle de EF y el dato `fotos`. Detalle en `deploy/README.md`.

```
srv estado                 # release activa y salud
srv subir                  # ensayo; srv subir --publicar para publicar (migra y espera a /salud)
srv volver                 # vuelve a la release anterior (con ensayo)
srv logs api               # journal de recetas-api
srv secreto --nombres      # nombres de la configuración de producción, nunca valores
```

Cadena: Cloudflare → cloudflared → nginx :80 → Kestrel `127.0.0.1:54009`.

Cosas que muerden si se ignoran:

- **La configuración de producción de la API son variables de entorno** en `/etc/recetas/app.env`, que pone Angel con `srv secreto <NOMBRE>` (lista en `deploy/README.md`). Nunca se leen ni se muestran sus valores.
- **El sitio de nginx es propio** (`deploy/nginx-recetas.conf`, `nginx` en `srv.json`) por la política de seguridad de contenido: la plantilla de srv no la lleva. Lleva el puerto 54009 escrito: si cambia `api.puerto`, cambian los dos.
- **El servicio corre como `webapps`** porque PostgreSQL usa autenticación `peer` sobre el socket Unix: con otro usuario la conexión se rechaza aunque la cadena sea correcta.
- **La web toma la URL de la API de `wwwroot/appsettings.Production.json`**, no de una variable de entorno: Blazor WASM es estático y no tiene arranque en servidor. Es la única excepción a la regla de `.gitignore` que deja fuera los `appsettings.Production.json`.
- **`appsettings.Development.json` y la plantilla `Example` no se publican** (`CopyToPublishDirectory="Never"` en `Recetas.Api.csproj`, 045): `dotnet publish` copia todos los `appsettings*.json`, y la configuración local viajaba al servidor en cada release.
- **srv no publica con cambios sin commit**, y compila desde el disco: un fichero ignorado que el build recoja (un `appsettings.Production.json` de la API, por ejemplo) viajaría al servidor sin estar en git.
- **Los `.sh` deben ir con LF.** Con CRLF, Linux lee el shebang como `bash\r` y responde "no such file or directory", que no menciona los finales de línea.

## Publicar en Google Play

Igual en todos los proyectos Android, con `gplay` (skill `google-play`), desde `android/`:

    gplay version --parche        # o --menor, --mayor, x.y.z
    gplay compilar                # AAB firmado y verificado en release/
    gplay subir --canal internal  # ensayo; con --publicar, de verdad

La firma la hace `gplay compilar`. El keystore está en `~/.google-play/keystores/` y su
contraseña en el Administrador de credenciales de Windows. En el proyecto no hay
contraseñas ni scripts de firma. La configuración está en `android/playstore/gplay.json`,
las notas en `android/playstore/listing/<idioma>/changelogs/<versionCode>.txt`, la ficha en
`android/playstore/listing/` (`gplay ficha descargar` / `publicar`) y su material de trabajo
(textos de la ficha, capturas, gráficos y la guía `publicar.md`) en `android/playstore/fuentes/`.

Antes de subir, probar el APK de publicación en un teléfono (R8): `gplay compilar --apk --instalar`. Esa copia no tiene instalador registrado y pide anuncios de prueba de Google (`CopiaDePruebas`, 046; `adb logcat -s Anuncios` enseña «Instalador: …»). La instalada desde Play, también la de prueba interna, lleva anuncios reales: ahí no se tocan.

## Tests de arquitectura

`tests/Recetas.Arquitectura.Tests` vigila la regla de dependencias con **dos enfoques que se complementan**, y hay que mantener los dos:

- `ReglaDeDependenciasTests` inspecciona el ensamblado compilado. Punto ciego: no ve un paquete declarado pero todavía sin usar, porque el compilador no emite esa referencia.
- `ReferenciasDeProyectoTests` lee los `.csproj`, así que detecta la infracción al declararla.

Al añadir un proyecto a la solución, extender ambos.

## Nomenclatura

Dominio y tipos **en español** (`Receta`, `TipoPlato`, `PublicarReceta`), coherente con la documentación. Las piezas del framework se dejan como vienen (`Program`, `DbContext`).

## Idioma

La documentación del proyecto está en español. Mantener specs, planes y tareas en español.
