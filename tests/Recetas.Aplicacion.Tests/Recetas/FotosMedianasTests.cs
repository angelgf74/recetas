using Recetas.Aplicacion.Recetas;
using Recetas.Aplicacion.Tests.Dobles;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Tests.Recetas;

/// <summary>
/// Foto mediana (050), la de la portada de la ficha: mismo recorrido que la
/// miniatura —al subir, perezosa para lo ya subido, visibilidad heredada y
/// borrado con el original—, con otro ancho y otro archivo.
/// </summary>
public class FotosMedianasTests
{
    private const long DiezMegas = 10 * 1024 * 1024;

    private readonly RepositorioDeRecetasEnMemoria _recetas = new();
    private readonly RepositorioDeIngredientesEnMemoria _ingredientes = new();
    private readonly AlmacenDeFotosEnMemoria _almacen = new();
    private readonly EscaladorFalso _escalador = new();
    private readonly RelojFalso _reloj = new(new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero));

    private readonly Guid _ana = Guid.NewGuid();
    private readonly Guid _bruno = Guid.NewGuid();

    private GestionDeFotos Fotos =>
        new(_recetas, _almacen, new LimpiadorQueNoTocaNada(), _escalador, _reloj);

    private GestionDeRecetas RecetasDe =>
        new(_recetas, new ResolverIngredientes(_ingredientes), new ResolverEtiquetas(new RepositorioDeEtiquetasEnMemoria()), _almacen, _reloj);

    // ------------------------------------------------------------ Al subir

    [Fact]
    public async Task Subir_GuardaTambienLaMediana()
    {
        var (_, fotoId) = await SubirFotoAsync(_ana);

        Assert.True(_almacen.ContieneMediana(fotoId));
        Assert.Contains(IEscaladorDeImagenes.AnchoDeFotoMediana, _escalador.AnchosPedidos);
    }

    /// <summary>La miniatura no puede haberse perdido por el camino.</summary>
    [Fact]
    public async Task Subir_SigueGuardandoLaMiniatura()
    {
        var (_, fotoId) = await SubirFotoAsync(_ana);

        Assert.True(_almacen.ContieneMiniatura(fotoId));
        Assert.Contains(IEscaladorDeImagenes.AnchoDeMiniatura, _escalador.AnchosPedidos);
    }

    // -------------------------------------------------------------- Obtener

    [Fact]
    public async Task Obtener_DevuelveLaMediana_NoElOriginalNiLaMiniatura()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);

        var (resultado, foto) = await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.Correcto, resultado);
        Assert.NotNull(foto);
        Assert.Equal(EscaladorFalso.MarcaMediana, await LeerAsync(foto.Contenido));
    }

    /// <summary>
    /// El caso de todas las fotos anteriores a la 050: tienen original y
    /// miniatura, pero no mediana.
    /// </summary>
    [Fact]
    public async Task Obtener_SinMedianaEnDisco_LaGeneraYLaGuarda()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);
        _almacen.OlvidarMediana(fotoId);

        var (resultado, foto) = await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.Correcto, resultado);
        Assert.NotNull(foto);
        Assert.Equal(EscaladorFalso.MarcaMediana, await LeerAsync(foto.Contenido));
        Assert.True(_almacen.ContieneMediana(fotoId));
    }

    [Fact]
    public async Task Obtener_DosVeces_NoLaRegenera()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);
        _almacen.OlvidarMediana(fotoId);

        var llamadasTrasSubir = _escalador.Llamadas;

        await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);
        var llamadasTrasLaPrimera = _escalador.Llamadas;

        await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);

        Assert.Equal(llamadasTrasSubir + 1, llamadasTrasLaPrimera);
        Assert.Equal(llamadasTrasLaPrimera, _escalador.Llamadas);
    }

    [Fact]
    public async Task Obtener_SinOriginalEnDisco_NoEncontrada()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);

        await _almacen.BorrarAsync(fotoId, TipoDeImagen.Jpeg);

        var (resultado, foto) = await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.NoEncontrada, resultado);
        Assert.Null(foto);
    }

    [Fact]
    public async Task Obtener_ConOriginalIlegible_NoEncontrada()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);
        _almacen.OlvidarMediana(fotoId);
        _escalador.Rechazar = true;

        var (resultado, _) = await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.NoEncontrada, resultado);
        Assert.False(_almacen.ContieneMediana(fotoId));
    }

    // ----------------------------------------------------------- Visibilidad

    [Fact]
    public async Task Obtener_DeRecetaPublicadaAjena_SeSirve()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);

        Assert.Equal(
            ResultadoDeReceta.Correcto,
            await RecetasDe.CambiarVisibilidadAsync(_ana, recetaId, publicar: true));

        var (resultado, foto) = await Fotos.ObtenerMedianaAsync(_bruno, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.Correcto, resultado);
        Assert.NotNull(foto);
    }

    /// <summary>
    /// La generación perezosa no puede ser una puerta trasera: pedir la mediana
    /// de una receta privada ajena ni la sirve ni la genera. La dueña sí la
    /// recibe, para que el «no encontrada» de arriba no pueda deberse a que la
    /// mediana no funcione en absoluto.
    /// </summary>
    [Fact]
    public async Task Obtener_DeRecetaPrivadaAjena_NiSeSirveNiSeGenera()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);
        _almacen.OlvidarMediana(fotoId);

        var llamadasAntes = _escalador.Llamadas;

        var (resultado, foto) = await Fotos.ObtenerMedianaAsync(_bruno, recetaId, fotoId);

        Assert.Equal(ResultadoDeFoto.NoEncontrada, resultado);
        Assert.Null(foto);
        Assert.Equal(llamadasAntes, _escalador.Llamadas);
        Assert.False(_almacen.ContieneMediana(fotoId));

        var (resultadoDeLaDuena, _) = await Fotos.ObtenerMedianaAsync(_ana, recetaId, fotoId);
        Assert.Equal(ResultadoDeFoto.Correcto, resultadoDeLaDuena);
    }

    // --------------------------------------------------------------- Borrar

    [Fact]
    public async Task Borrar_SeLlevaTambienLaMediana()
    {
        var (recetaId, fotoId) = await SubirFotoAsync(_ana);
        Assert.True(_almacen.ContieneMediana(fotoId));

        Assert.Equal(ResultadoDeFoto.Correcto, await Fotos.BorrarAsync(_ana, recetaId, fotoId));

        Assert.False(_almacen.ContieneMediana(fotoId));
    }

    // ------------------------------------------------------------ Utilidades

    private static MemoryStream Imagen() => new(DetectorDeImagenTests.Jpeg());

    private static async Task<byte[]> LeerAsync(Stream contenido)
    {
        using var memoria = new MemoryStream();
        await contenido.CopyToAsync(memoria);

        return memoria.ToArray();
    }

    private async Task<(Guid RecetaId, Guid FotoId)> SubirFotoAsync(Guid autor)
    {
        var (_, receta) = await RecetasDe.CrearAsync(autor, new DatosDeReceta(
            "Tortilla",
            TipoDePlato.PlatoPrincipal,
            "Pasos",
            [new LineaDeIngrediente("Patata", 500m, Unidad.Gramo)]));

        var (resultado, foto) = await Fotos.SubirAsync(autor, receta!.Id, Imagen(), DiezMegas);

        Assert.Equal(ResultadoDeFoto.Correcto, resultado);

        return (receta.Id, foto!.Id);
    }
}
