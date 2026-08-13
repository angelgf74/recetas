using Recetas.Aplicacion.Recetas;
using Recetas.Dominio.Puertos;

namespace Recetas.Aplicacion.Tests.Recetas;

public class ImportarRecetaDesdeFotoTests
{
    private const long TamanoMaximo = 8 * 1024 * 1024;

    // Cabecera JPEG mínima (FF D8 FF), suficiente para DetectorDeImagen: el
    // contenido real de la foto no importa aquí, solo lo reconoce el OCR falso.
    private static readonly byte[] BytesDeUnaImagen = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

    private readonly ReconocedorFalso _ocr = new();

    private ImportarRecetaDesdeFoto CasoDeUso => new(_ocr);

    [Fact]
    public async Task ConTextoReconocible_DevuelveElBorrador()
    {
        _ocr.Texto =
            """
            Fabada
            Ingredientes
            500 g de fabes
            Elaboración
            Cocer a fuego lento.
            """;

        using var contenido = new MemoryStream(BytesDeUnaImagen);
        var (resultado, receta) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.Correcto, resultado);
        Assert.Equal("Fabada", receta!.Nombre);
    }

    [Fact]
    public async Task UnArchivoVacio_DiceQueElFormatoNoEsValido()
    {
        using var contenido = new MemoryStream();
        var (resultado, receta) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.FormatoNoValido, resultado);
        Assert.Null(receta);
        Assert.Equal(0, _ocr.Llamadas);
    }

    [Fact]
    public async Task UnArchivoQueNoEsUnaImagen_DiceQueElFormatoNoEsValido()
    {
        using var contenido = new MemoryStream("esto no es una imagen"u8.ToArray());
        var (resultado, _) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.FormatoNoValido, resultado);
        Assert.Equal(0, _ocr.Llamadas);
    }

    [Fact]
    public async Task UnaFotoMasGrandeQueElMaximo_DiceQueEsDemasiadoGrande()
    {
        using var contenido = new MemoryStream(BytesDeUnaImagen);
        var (resultado, _) = await CasoDeUso.EjecutarAsync(contenido, tamanoMaximoEnBytes: 2);

        Assert.Equal(ResultadoDeImportacionDeFoto.DemasiadoGrande, resultado);
        Assert.Equal(0, _ocr.Llamadas);
    }

    [Fact]
    public async Task SiElMotorNoReconoceNada_DiceQueNoSePudoLeer()
    {
        _ocr.Texto = null;

        using var contenido = new MemoryStream(BytesDeUnaImagen);
        var (resultado, receta) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.NoSePudoLeer, resultado);
        Assert.Null(receta);
    }

    [Fact]
    public async Task SiElTextoReconocidoNoTieneNingunaLineaAprovechable_DiceQueNoHayReceta()
    {
        _ocr.Texto = "   ";

        using var contenido = new MemoryStream(BytesDeUnaImagen);
        var (resultado, receta) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.SinReceta, resultado);
        Assert.Null(receta);
    }

    [Fact]
    public async Task UnTextoSinEncabezados_TambienDevuelveUnBorradorAprovechable()
    {
        _ocr.Texto =
            """
            Tortilla de patatas
            4 huevos
            2 patatas
            Se fríen las patatas y se mezclan con el huevo batido.
            """;

        using var contenido = new MemoryStream(BytesDeUnaImagen);
        var (resultado, receta) = await CasoDeUso.EjecutarAsync(contenido, TamanoMaximo);

        Assert.Equal(ResultadoDeImportacionDeFoto.Correcto, resultado);
        Assert.Equal("Tortilla de patatas", receta!.Nombre);
        Assert.Equal(2, receta.Ingredientes.Count);
    }

    private sealed class ReconocedorFalso : IReconocedorDeTextoEnImagen
    {
        public string? Texto { get; set; }

        public int Llamadas { get; private set; }

        public Task<string?> ReconocerAsync(byte[] imagen, CancellationToken cancelacion = default)
        {
            Llamadas++;
            return Task.FromResult(Texto);
        }
    }
}
