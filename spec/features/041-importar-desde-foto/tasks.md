# 041 · Importar receta desde una foto (OCR) — Tareas

## Dominio

- [x] Puerto `IReconocedorDeTextoEnImagen`.

## Aplicación

- [x] `SegmentadorDeTextoDeReceta`: con encabezados, sin encabezados (heurística de reserva), texto vacío/inaprovechable.
- [x] `ImportarRecetaDesdeFoto`.
- [x] `ResultadoDeImportacionDeFoto`.

## Infraestructura

- [x] `ReconocedorDeTextoPaddleOcr` sobre `Sdcb.PaddleOCR` (`PaddleOcrAll` + `LocalFullModels.LatinV5`, serializado con `SemaphoreSlim`).
- [x] Registro `Singleton` en `InyeccionDeDependencias` — sin interruptor de servicio real, no hace falta.
- [x] Paquetes NuGet: `Sdcb.PaddleOCR`, `Sdcb.PaddleOCR.Models.Local` + `Sdcb.PaddleOCR.Models.LocalV5` (referencia explícita, ver nota en el `.csproj`), runtimes nativos win64/linux-x64 para Paddle y OpenCvSharp.
- ~~`OpcionesDeOcr`~~ — no hace falta: los modelos van incrustados en el paquete, no hay ruta que configurar.
- ~~Adaptador de consola~~ — no hace falta: el motor no habla con ningún tercero, así que no hay razón para desactivarlo por defecto en desarrollo.

## Contratos

- [x] `RespuestaDeImportacion.Origen` a `string?`.
- [x] Confirmado que el cliente Web actual tolera un origen nulo (el campo ya era `string?` en el estado de Blazor).

## API

- [x] `POST /recetas/importaciones/foto`, cuerpo binario, autenticado.
- [x] `LimitesDePeticiones.ImportacionDeFoto`.

## Web

- [x] `NuevaReceta.razor`: bloque de importación con `<InputFile>` (cámara en móvil vía `capture="environment"`).
- [x] `ClienteDeApi.ImportarRecetaDesdeFotoAsync`.

## Despliegue

- [x] Sin paso manual: los modelos van dentro del paquete NuGet. `deploy/README.md` solo anota que el publicado crece bastante.

## Pruebas

- [x] `SegmentadorDeTextoDeReceta`: con encabezados, sin encabezados, texto vacío, encabezados sin nombre delante, viñetas/numeración.
- [x] `ImportarRecetaDesdeFoto` con OCR falso: correcto, formato no válido, demasiado grande, sin texto, sin receta.
- [x] Test de que un ingrediente ilegible se conserva como texto.
- [x] Endpoint (`ImportacionDeFotoTests`, con `ReconocedorDeTextoEspia`): 200, 400 formato no admitido, 422 sin texto reconocible, 502 fallo del motor, 401 sin sesión, no crea ninguna receta.
- [x] Integración con el motor real (`ReconocedorDeTextoPaddleOcrTests`, `Categoria=Integracion`): reconocimiento sobre una imagen generada con texto real, imagen en blanco → `null`, bytes que no son una imagen → `null` sin reventar.

## Cierre

- [x] Validar contra los criterios de aceptación de `spec.md`.
- [x] `dotnet test --filter "Categoria!=Integracion"` en verde (805 pruebas totales en la suite completa, incluida la de integración).
- [x] Mover la feature a "Hecho" en `../../constitution/roadmap.md`.
