using OpenCvSharp;
using Recetas.Infraestructura.Ocr;

namespace Recetas.Infraestructura.Tests.Ocr;

/// <summary>
/// El único test de esta clase que carga el modelo de PaddleOCR de verdad.
/// Categorizado como el resto de la suite que exige algo pesado (aquí, cargar
/// un modelo en memoria en vez de Docker): no corre en
/// <c>dotnet test --filter "Categoria!=Integracion"</c>.
/// </summary>
[Trait("Categoria", "Integracion")]
public class ReconocedorDeTextoPaddleOcrTests
{
    [Fact]
    public async Task ConUnaFotoDeTextoImpresoLegible_ReconoceElTexto()
    {
        using var motor = new ReconocedorDeTextoPaddleOcr();
        var imagen = GenerarImagenConTexto("Ingredientes", "300 g de harina", "2 huevos");

        var texto = await motor.ReconocerAsync(imagen);

        Assert.NotNull(texto);
        Assert.Contains("Ingredientes", texto);
        Assert.Contains("harina", texto);
    }

    [Fact]
    public async Task ConUnaImagenEnBlanco_NoReconoceNada()
    {
        using var motor = new ReconocedorDeTextoPaddleOcr();
        using var mat = new Mat(200, 200, MatType.CV_8UC3, Scalar.White);
        var imagen = mat.ToBytes(".png");

        var texto = await motor.ReconocerAsync(imagen);

        Assert.Null(texto);
    }

    [Fact]
    public async Task ConBytesQueNoSonUnaImagen_NoRevientaYDevuelveNull()
    {
        using var motor = new ReconocedorDeTextoPaddleOcr();

        var texto = await motor.ReconocerAsync([1, 2, 3, 4]);

        Assert.Null(texto);
    }

    private static byte[] GenerarImagenConTexto(params string[] lineas)
    {
        using var imagen = new Mat(400, 900, MatType.CV_8UC3, Scalar.White);

        var y = 60;

        foreach (var linea in lineas)
        {
            Cv2.PutText(imagen, linea, new Point(30, y), HersheyFonts.HersheySimplex, 1.1, Scalar.Black, 2);
            y += 80;
        }

        return imagen.ToBytes(".png");
    }
}
