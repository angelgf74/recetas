# 041 · Importar receta desde una foto (OCR) — Plan

## Regla que gobierna todo el diseño

**No es una ampliación de `ImportarReceta` (011): es un caso de uso
hermano.** El disparador es un archivo, no una URL, así que el riesgo
central de la 011 (SSRF) no aplica aquí, y aparece uno distinto que la 011 no
tenía: coste de cómputo y un motor de reconocimiento nuevo del que depender.
Comparte con `ImportarReceta` solo lo que de verdad es igual: la detección de
formato de imagen por bytes (`DetectorDeImagen`) y el tope de tamaño de
`OpcionesDeFotos`.

## Motor de OCR: PaddleOCR local

Comparado con las alternativas:

- **Azure AI Vision / Google Cloud Vision** — descartados. El usuario no
  quiere depender de una cuenta cloud nueva, ni de coste por llamada, ni de
  enviar fotos suyas a un tercero. Es además la primera vez que el servidor
  enviaría un binario de usuario fuera de sí mismo — hasta ahora Brevo solo
  recibe texto.
- **Tesseract local** — descartado frente a PaddleOCR. Ambos evitan la nube,
  pero PaddleOCR reconoce mejor tanto impreso como manuscrito.
- **PaddleOCR local, elegido.** Vía el wrapper NuGet `Sdcb.PaddleOCR`
  (inferencia ONNX en el propio proceso, sin Python, sin llamada HTTP saliente
  a un vendor). **Comprobado, no solo asumido:** los modelos de detección y de
  reconocimiento en escritura latina viajan **incrustados como recurso dentro
  del propio paquete NuGet** (`Sdcb.PaddleOCR.Models.Local` /
  `Sdcb.PaddleOCR.Models.LocalV5`), no como fichero externo — no hay ningún
  directorio que poblar a mano en el servidor, a diferencia de lo que se
  pensaba al escribir la primera versión de este plan. `dotnet publish` los
  incluye solo.

## Implementación

### Dominio

1. Puerto `IReconocedorDeTextoEnImagen`: `Task<string?> ReconocerAsync(byte[] imagen, CancellationToken)`. Un único `null` para cualquier fallo, mismo criterio que `IDescargadorDePaginas`. El dominio no sabe de PaddleOCR ni de ONNX.

### Aplicación

2. `SegmentadorDeTextoDeReceta` — texto plano reconocido por OCR a `RecetaImportada`:
   - Busca encabezados conocidos (sin distinguir mayúsculas, con o sin `:`): `Ingredientes`, `Elaboración`, `Preparación`, `Modo de preparación`, `Instrucciones`, `Pasos`.
   - Con encabezados: la primera línea no vacía antes del primer encabezado es el nombre; las líneas bajo "Ingredientes" pasan una a una por `AnalizadorDeIngrediente` (el mismo que ya usan los lectores de URL); las líneas bajo "Elaboración"/similares se concatenan como elaboración, quitando numeración o viñetas iniciales (`1.`, `1)`, `-`, `•`).
   - Sin encabezados: heurística de reserva. Líneas cortas con forma de "cantidad + unidad + nombre" (reconocidas por `AnalizadorDeIngrediente`) o que empiezan por viñeta/número se tratan como ingredientes; el resto de líneas de prosa se concatenan como elaboración.
   - Expone `ConEncabezados: bool`, para que quien llame sepa cuánto confiar en el resultado.
   - Nunca falla por no encajar: lo no interpretable entra igual como texto. Solo devuelve `null` cuando no hay ninguna línea de texto aprovechable.
3. `ImportarRecetaDesdeFoto(IReconocedorDeTextoEnImagen ocr)`:
   1. `DetectorDeImagen.TryDetectar` sobre los bytes — mismo detector que las subidas y que la 027.
   2. Si el formato no se reconoce → `FormatoNoValido`.
   3. Si supera `OpcionesDeFotos.TamanoMaximoEnBytes` (recibido como parámetro, igual que ya hace `GestionDeFotos.SubirAsync`) → `DemasiadoGrande`.
   4. `ocr.ReconocerAsync(imagen)`. `null` → `NoSePudoLeer`.
   5. `SegmentadorDeTextoDeReceta.Segmentar(texto)`. `null` → `SinReceta`.
   6. En otro caso → `Correcto` con el borrador.
   - Nuevo enum `ResultadoDeImportacionDeFoto { Correcto, FormatoNoValido, DemasiadoGrande, NoSePudoLeer, SinReceta }` — no reutiliza `ResultadoDeImportacion` de la 011 porque sus fallos son distintos: no hay URL que validar, sí hay tamaño y formato de archivo, como en las subidas de fotos.

### Infraestructura

4. `Ocr/ReconocedorDeTextoPaddleOcr.cs` — implementa `IReconocedorDeTextoEnImagen` sobre `Sdcb.PaddleOCR` (`PaddleOcrAll` + `LocalFullModels.LatinV5`). El motor se crea perezosamente (`Lazy<PaddleOcrAll>`) y vive todo el proceso — cargar el modelo es lo caro, se hace una sola vez. Las llamadas se serializan con un `SemaphoreSlim(1,1)`: no hay garantía documentada de que `PaddleOcrAll.Run` admita uso concurrente sobre la misma instancia.
5. Registro en `InyeccionDeDependencias.cs` como `Singleton`, sin interruptor de "servicio real": a diferencia de Brevo o del gestor de sugerencias, el motor no habla con ningún tercero, así que no hay nada que una máquina de desarrollo deba evitar activar por accidente. Los tests que no quieren pagar el coste de cargar el modelo usan su propio doble de `IReconocedorDeTextoEnImagen`, igual que ya hacen con `IDescargadorDePaginas`.
6. **Cuidado con la resolución de versión de NuGet:** `Sdcb.PaddleOCR.Models.Local` 3.3.1 declara su dependencia de `Sdcb.PaddleOCR.Models.LocalV5` como `>= 3.0.0`, no fijada. Sin una referencia explícita a la 3.3.1 en `Recetas.Infraestructura.csproj`, NuGet resuelve la 3.0.0 —la mínima que satisface el rango— que no trae los modelos que `Local` espera encontrar, y `PaddleOcrAll` revienta en tiempo de ejecución con "model not exists". Comprobado fallando y corregido: la referencia explícita a `Sdcb.PaddleOCR.Models.LocalV5` va con un comentario en el `.csproj` explicando por qué está.

### Contratos

8. `RespuestaDeImportacion.Origen` pasa de `string` a `string?` — nulo cuando el borrador no viene de una URL. Único cambio al contrato que ya usan 011/027; hay que confirmar que el cliente Web actual tolera un origen nulo.

### API

9. `POST /recetas/importaciones/foto`, cuerpo binario puro (como `POST /recetas/{id}/fotos`, `.DisableAntiforgery()`, sin JSON), autenticado, con `LimitesDePeticiones.ImportacionDeFoto` propio — el OCR local es más caro en CPU que servir una página, aunque no tenga coste de vendor.

### Web

10. `NuevaReceta.razor` gana un segundo bloque de importación: `<input type="file" accept="image/*" capture="environment">` (abre la cámara en móvil sin JavaScript) + botón, mismo flujo de precarga del formulario que la importación por URL, con un aviso explícito de que el texto reconocido puede tener errores de lectura.

### Despliegue

11. Ningún paso manual nuevo: los modelos van dentro del paquete NuGet. El único efecto observable es que el publicado de la API crece bastante (las librerías nativas de inferencia de PaddleInference rondan varios cientos de MB) — anotado en `deploy/README.md` para que no sorprenda un `scp` más lento, no porque haga falta actuar.

## Decisiones

- **Caso de uso hermano, no una ampliación de `ImportarReceta`.** Los riesgos y las dependencias no se solapan (SSRF vs. coste de OCR); mezclarlos habría acoplado dos cosas que cambian por motivos distintos.
- **PaddleOCR local, sin cuenta cloud.** Ver comparación arriba. Alternativa descartada: Azure/Google, por cuenta+coste+privacidad; Tesseract, por peor precisión.
- **Endpoint propio, `POST /recetas/importaciones/foto`.** Alternativa descartada: extender `POST /recetas/importaciones` para aceptar también un cuerpo binario según `Content-Type` — mezclar dos formas de cuerpo en la misma ruta rompe la forma limpia de contrato que hoy tiene cada endpoint, y además esta importación necesita su propio límite de frecuencia, distinto al de la URL.
- **La foto no se guarda ni se ofrece como foto de la receta.** Es una foto de una página, no del plato; guardarla confundiría "de dónde vino el texto" con "cómo se ve la receta".
- **Segmentación best-effort, nunca falla por no encajar.** Mismo argumento que ya usa la 011 para un ingrediente ilegible: perder información es peor que dejarla mal etiquetada y revisable.
- **Categoría de test de integración para el motor real**, igual que ya exige Docker para la suite de integración con base de datos: los tests unitarios usan un doble de `IReconocedorDeTextoEnImagen`; los que invocan PaddleOCR de verdad cargan el modelo (varios segundos) y se filtran igual que hoy se filtra `Categoria=Integracion`.
- **Sin runtime de OpenCvSharp oficial para Linux.** `Sdcb.PaddleOCR` depende de OpenCvSharp para decodificar imágenes, y OpenCvSharp **no publica** un paquete `OpenCvSharp4.runtime.linux-x64` oficial y agnóstico de distribución —solo hay compilaciones atadas a una versión concreta de Ubuntu, o el paquete comunitario `Sdcb.OpenCvSharp4.mini.runtime.linux-x64` del mismo autor que PaddleSharp—. Se usa este último, deliberadamente: es el que el propio ecosistema Sdcb recomienda emparejar con `Sdcb.PaddleOCR`, y no está atado a una versión de Ubuntu concreta (el servidor corre Ubuntu 26.04). Comprobado con un `dotnet publish` sin `-r`: el resultado incluye `runtimes/linux-x64/native/` y `runtimes/win-x64/native/` a la vez, y .NET elige el que toca en tiempo de ejecución — no hace falta fijar el RID de publicación para que funcione en el servidor.

## Riesgos

- **Calidad de OCR en manuscrito, peor que un servicio en la nube.** Aceptado a cambio de no depender de cuenta, coste ni privacidad de un tercero; el borrador es siempre revisable antes de guardar.
- **El publicado de la API crece mucho** (varios cientos de MB, por las librerías nativas de PaddleInference). No es un problema de correctitud, solo de tiempo de `scp`; anotado en `deploy/README.md`.
- **Runtime nativo de OpenCvSharp para Linux, de origen comunitario y no del proyecto oficial de OpenCvSharp.** Ver decisión de arriba. Si en el futuro dejara de mantenerse, la alternativa es compilar `libOpenCvSharpExtern.so` a mano en el servidor.
- **Entorno de test sin el modelo cargado.** Mitigado separando tests unitarios (doble de `IReconocedorDeTextoEnImagen`) de tests de integración (motor real).
- **Segmentación imprecisa sin encabezados.** Best-effort a propósito; el usuario revisa el formulario antes de guardar.
- **Coste de CPU del reconocimiento.** Mitigado con el límite de frecuencia propio del endpoint, y con serializar las llamadas al motor (una foto a la vez).
