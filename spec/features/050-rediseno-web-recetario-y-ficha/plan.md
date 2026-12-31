# 050 · Web: recetario en rejilla y ficha más visual — Plan

_Cómo se implementa lo descrito en `spec.md`. Debe respetar la `constitution/`._

## Enfoque

Casi todo es presentación en `Recetas.Web`: marcado y CSS con los tokens de siempre. La única pieza de servidor es un tamaño de foto nuevo, **mediano**, que sigue paso por paso el camino de la miniatura (009): constante en el dominio, archivo con sufijo junto al original, generación al subir y perezosa para las fotos antiguas, y endpoint dentro del mismo grupo autenticado.

Se hace en cuatro tramos que se pueden comprobar por separado: foto mediana en la API, listados, navegación y ficha.

## Implementación

1. **Foto mediana: dominio y aplicación.**
   - `src/Recetas.Dominio/Puertos/IEscaladorDeImagenes.cs`: constante `AnchoDeFotoMediana = 960`.
   - `src/Recetas.Dominio/Puertos/IAlmacenDeFotos.cs`: `GuardarMedianaAsync` y `AbrirMedianaAsync`; `BorrarAsync` documenta que se lleva también la mediana.
   - `src/Recetas.Aplicacion/Recetas/GestionDeFotos.cs`: `ObtenerMedianaAsync`, con el mismo orden que `ObtenerMiniaturaAsync` (receta → `PuedeVerla` → foto → archivo → generar). La parte común de las dos se extrae a un método privado que recibe el ancho y las dos operaciones del almacén. `SubirAsync` genera también la mediana.
   - Tests: `tests/Recetas.Aplicacion.Tests/Recetas/` (nuevo `FotosMedianasTests`), dobles `AlmacenDeFotosEnMemoria`.

2. **Foto mediana: infraestructura y API.**
   - `src/Recetas.Infraestructura/Fotos/AlmacenDeFotosEnDisco.cs`: sufijo `-med`; `BorrarAsync` borra los tres archivos.
   - `src/Recetas.Api/Endpoints/FotosEndpoints.cs`: `GET /{fotoId:guid}/mediana`, con `Servir` como las otras dos.
   - Tests de integración: `tests/Recetas.Api.Tests/` (nuevo `FotosMedianasTests`, espejo de `MiniaturasTests`).

3. **Cliente web.** `src/Recetas.Web/Servicios/ClienteDeApi.cs`: `DescargarFotoMedianaAsync`. `FotoDeReceta.razor` pasa de un booleano `Miniatura` a un parámetro `Tamano` (`Completa`, `Mediana`, `Miniatura`).

4. **Tarjeta y rejilla.** Componente nuevo `Componentes/TarjetaDeReceta.razor` con la foto, el nombre, la línea de datos y un `ChildContent` para las marcas, que son lo único que cambia entre «Mi recetario», «Favoritos» y «Buscar». Las tres páginas lo usan. La rejilla es `.lista-de-recetas` en `app.css`, con `grid-template-columns: repeat(auto-fill, minmax(…))`; dos columnas en el ancho mínimo.

5. **Ancho de página.** Token nuevo `--ancho-listado` en `tokens.css`. Las páginas de listado llevan `.pagina-ancha`, y `.contenido:has(.pagina-ancha)` usa ese ancho. La ficha y los formularios siguen en `--ancho-contenido`.

6. **Filtro por tipo.** En `Pages/MisRecetas.razor`: los tipos presentes se sacan de la lista ya cargada, en el orden del enumerado; el estado es un campo del componente. Botones con `aria-pressed`.

7. **Barra inferior.** `Layout/MainLayout.razor`: desaparecen `boton-menu` y `_menuAbierto`; la navegación de la cabecera queda solo para 40rem o más, y por debajo se pinta `<nav class="barra-inferior">` con `NavLink`. «Salir» se saca de la navegación y va en `.cabecera-acciones`. Iconos nuevos en `Icono.razor` (`recetario`, `buscar`, `mas`, `corazon`, `cuenta`, `menos`, `comprobar`). El hueco al pie del contenido y `env(safe-area-inset-bottom)` van en `MainLayout.razor.css`.

8. **Ficha.** `Pages/FichaDeReceta.razor`:
   - Portada: botón con `FotoDeReceta Tamano="Mediana"` de `FotoDePortadaId`; abre el visor en el índice de esa foto. Tira de miniaturas solo con dos fotos o más.
   - Bloque de datos (`<dl>`), botones − / + junto al campo de raciones, lista de ingredientes con casilla (`<input type="checkbox">` y su `<label>`), pasos en `<ol>`.
   - La decisión de numerar vive en `Servicios/PasosDeElaboracion.cs`, una función pura con sus tests.
   - Acciones de autor con texto: `Confirmacion` gana un parámetro para pintar icono **y** texto.
   - `@media print` en `app.css`: fuera casillas, tachados, portada-botón y barra.

9. **Tests de web** (`tests/Recetas.Web.Tests`): filtro (`MisRecetasTests`, nuevo), barra (`MainLayoutTests`), ficha (`FichaDeRecetaTests`: portada, datos, − / +, tachado, numeración, acciones con texto) y `PasosDeElaboracionTests`.

10. **Documentación.** `CLAUDE.md` (lista de endpoints y párrafo de miniaturas), `tech-stack.md` (`Foto`), ayuda de la aplicación si menciona el menú.

## Decisiones

- **Un endpoint `/mediana`, no un parámetro `?ancho=`.** Un ancho libre obligaría a acotarlo y a decidir qué se guarda en disco para cada valor: sería una fábrica de archivos a petición del cliente. Dos tamaños con nombre son dos archivos por foto, que se borran con ella. Tampoco es un endpoint a medida de Blazor: Android lo usará en su feature de paridad.
- **960 px.** La portada se pinta a lo ancho de la columna de lectura: 46rem en escritorio (736 px) y el ancho del teléfono en móvil (unos 390 px, 1170 de dispositivo a triple densidad). 960 cubre el escritorio a densidad 1,25 y deja el móvil a 2,4×, que no se distingue. Más ancho engorda una imagen que viaja en base64.
- **La mediana se genera también al subir**, no solo de forma perezosa. Quien sube una foto vuelve a la ficha acto seguido: generarla ahí evita que la primera vista pague el escalado. La perezosa queda para las fotos anteriores, como en la 009. **Va después de `PuedeVerla`**, como manda `tech-stack.md`.
- **Dos métodos más en `IAlmacenDeFotos`, no un parámetro de tamaño.** Se valoró generalizar el puerto con un enumerado (`GuardarReducidaAsync(tamano)`). Se descarta: cambia la firma que usan el adaptador, el doble y los tests de la 009 para ahorrar dos métodos, y el almacén seguiría teniendo que saber el sufijo de cada tamaño. La duplicación que sí molesta —la secuencia «comprobar, abrir, generar»— se quita en `GestionDeFotos`.
- **La portada se recorta al pintarla (`object-fit: cover`), y pulsarla abre la foto entera.** La 009 eligió no recortar al **generar** la miniatura para no decidir por el usuario qué parte del plato importa. Eso se respeta: el archivo mediano conserva la proporción. El recorte es solo de presentación, como ya pasa con la miniatura cuadrada de los listados, y el visor enseña la foto completa.
- **La tira de miniaturas se queda cuando hay varias fotos.** El lienzo proponía un contador «1 / 3 fotos» sobre la portada. Se descarta: la tira ya existe, tiene tests y enseña qué fotos hay sin tener que abrir el visor para saberlo.
- **Se conserva el campo numérico de raciones.** Los botones − y + son más fáciles con el dedo, pero pasar de 4 a 12 raciones son ocho toques y ocho peticiones; escribirlo es una. Conviven.
- **El tachado es una casilla de verdad**, no un botón con `aria-pressed`: un lector de pantalla ya sabe anunciar «marcado», y la etiqueta ampliada da el área táctil. El estado se guarda por posición del ingrediente, que no cambia al escalar.
- **La numeración se desactiva entera si algún párrafo trae la suya.** Numerar unos sí y otros no dejaría una lista con saltos. Es presentación, como partir la elaboración en párrafos; por eso vive en la web y no en el dominio. Android tendrá que repetir la regla en su paridad.
- **Las acciones de autor siguen al final de la ficha.** Editar es ocasional y leer es lo habitual: subirlas empujaría ingredientes y pasos hacia abajo en el móvil. El favorito e «Imprimir» sí suben, antes de los ingredientes, porque son de todo el que lee.
- **El filtro enseña solo los tipos presentes y en singular.** Siete botones fijos dejarían la mayoría sin resultados en un recetario pequeño. El texto sale de `TextosDeEnumerado.DeTipo`, el mismo que ya lleva la tarjeta.
- **`.contenido:has(.pagina-ancha)` y no cambiar el ancho por defecto.** Ensanchar `.contenido` obligaría a envolver todas las demás páginas para devolverlas a la columna estrecha. `:has()` está en todos los navegadores actuales; uno que no lo entienda ve la rejilla en la columna de siempre, con menos columnas.
- **Sin dependencias nuevas.**

## Riesgos

- **La mediana abre una segunda puerta a las fotos privadas si se genera antes de comprobar permisos.** Mitigación: el método común de `GestionDeFotos` comprueba `PuedeVerla` antes de tocar el almacén, y hay un test de integración que pide la mediana de una receta privada ajena y exige `404` sin que se cree el archivo.
- **Archivos medianos huérfanos.** Si `BorrarAsync` no se lleva el `-med`, quedan en disco para siempre y sobreviven a un borrado de cuenta. Mitigación: test del adaptador que guarda las tres versiones, borra y comprueba que no queda ninguna.
- **Disco y copias.** Cada foto pasa a ocupar un archivo más, de unos 100–200 KB. La copia de `deploy/backup-ficheros.sh` cubre la carpeta entera, así que entra sola; conviene mirar el espacio libre tras desplegar.
- **La barra fija tapa contenido o el pie de un formulario.** Mitigación: relleno inferior en `.contenido` igual a la altura de la barra más `safe-area-inset-bottom`, y comprobación a mano en «Nueva receta», que es la página con el botón de guardar al final.
- **Tests de bUnit que buscaban el botón de menú o iconos sin texto.** Se reescriben sobre texto visible, que es la convención; si alguno falla por haber perdido una vía de llegar a una acción, es justo lo que ese test protege.
- **Vista impresa (037).** El marcado de ingredientes y pasos cambia. Mitigación: revisar `@media print` y comprobar la impresión a PDF en el navegador.
- **Android no cambia y sigue funcionando**: el contrato solo crece. Se comprueba que no se ha tocado ningún DTO existente.

## Lo que cambió al implementarlo

- **La barra no usa `NavLink`.** «Nueva» es `/recetas/nueva`, que empieza igual que el recetario: con coincidencia por prefijo quedaban señalados los dos, y con coincidencia exacta la ficha de una receta no señalaba ninguno. El destino actual se calcula a mano en `MainLayout` y se pinta con `aria-current`; el layout escucha `LocationChanged` porque no se vuelve a crear al navegar.
- **Los destinos de la barra no miden lo mismo.** Cinco columnas iguales no dejan sitio a «Mi recetario» en un móvil de 320 px; cada uno ocupa lo que pide su rótulo y se reparte el resto.
- **Con la barra, el botón «Nueva receta» de la cabecera del recetario se esconde en móvil**: era el mismo destino dos veces en la misma pantalla.
- **La casilla se dibuja con `appearance: none`**, no tiñendo la nativa con `accent-color`: Safari no lo admitió hasta finales de 2025 y habría que mantener dos aspectos.
- **Un solo párrafo no se numera**, y una cantidad o una temperatura al principio de un paso («200 g», «90 °C») no cuenta como numeración propia del autor. Lo segundo salió de un test que fallaba.
- **Las clases de la línea de ingrediente son `linea-de-ingrediente` y `linea-marcada`.** `.ingrediente` ya era del formulario de edición y sus reglas deformaban la casilla; se vio en el navegador, no en los tests, que no miran CSS.
- **`FotoDeReceta` recuerda qué foto tiene pintada.** Sin eso, cada repintado de la ficha —marcar un ingrediente— volvía a descargar la portada.

