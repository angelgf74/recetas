using OpenCvSharp;
using Recetas.Dominio.Puertos;
using Sdcb.PaddleInference;
using Sdcb.PaddleOCR;
using Sdcb.PaddleOCR.Models.Local;

namespace Recetas.Infraestructura.Ocr;

/// <summary>
/// OCR local con PaddleOCR, sin llamada de red a ningún tercero.
/// </summary>
/// <remarks>
/// Los modelos —detección y reconocimiento en escritura latina— viajan
/// incrustados en el paquete NuGet <c>Sdcb.PaddleOCR.Models.Local</c>: no hay
/// ningún fichero que desplegar aparte del propio publicado de la API.
/// <para>
/// El motor se carga una sola vez —cargar el modelo es lo caro— y se registra
/// como <c>Singleton</c>. No hay garantía documentada de que
/// <see cref="PaddleOcrAll.Run(Mat, int)"/> admita llamadas concurrentes sobre
/// la misma instancia, así que se serializan con un <see cref="SemaphoreSlim"/>:
/// el motor local no tiene el mismo presupuesto que un servicio en la nube
/// pensado para atender peticiones en paralelo, y el límite de frecuencia
/// propio del endpoint (041) ya asume un coste alto por petición.
/// </para>
/// </remarks>
public sealed class ReconocedorDeTextoPaddleOcr : IReconocedorDeTextoEnImagen, IDisposable
{
    private readonly Lazy<PaddleOcrAll> _motor = new(CrearMotor);
    private readonly SemaphoreSlim _turno = new(1, 1);

    public async Task<string?> ReconocerAsync(byte[] imagen, CancellationToken cancelacion = default)
    {
        using var mat = Cv2.ImDecode(imagen, ImreadModes.Color);

        if (mat.Empty())
        {
            return null;
        }

        await _turno.WaitAsync(cancelacion);

        try
        {
            var texto = _motor.Value.Run(mat).Text;

            return string.IsNullOrWhiteSpace(texto) ? null : texto;
        }
        finally
        {
            _turno.Release();
        }
    }

    private static PaddleOcrAll CrearMotor() =>
        new(LocalFullModels.LatinV5, PaddleDevice.Mkldnn())
        {
            AllowRotateDetection = true,

            // Una foto de un libro o de una nota no viene con texto girado del
            // revés; solo con la página torcida, que sí cubre AllowRotateDetection.
            Enable180Classification = false
        };

    public void Dispose()
    {
        if (_motor.IsValueCreated)
        {
            _motor.Value.Dispose();
        }

        _turno.Dispose();
    }
}
