namespace Recetas.Web.Tests.Servicios;

/// <summary>
/// Cuándo se numeran los pasos de la elaboración (050).
/// </summary>
/// <remarks>
/// La elaboración es texto libre: hay quien escribe párrafos sin más y quien
/// los numera a mano. Numerar encima de lo segundo dejaría «1. 1. Batir».
/// </remarks>
public class PasosDeElaboracionTests
{
    [Fact]
    public void VariosParrafos_SonUnPasoCadaUno_YSeNumeran()
    {
        var pasos = PasosDeElaboracion.De("Batir los huevos.\nFreír la patata.\nCuajar.");

        Assert.Equal(["Batir los huevos.", "Freír la patata.", "Cuajar."], pasos.Pasos);
        Assert.True(pasos.SeNumeran);
    }

    [Fact]
    public void LineasVaciasYEspaciosDeSobra_NoSonPasos()
    {
        var pasos = PasosDeElaboracion.De("  Batir los huevos.  \r\n\r\n   \nCuajar.\n");

        Assert.Equal(["Batir los huevos.", "Cuajar."], pasos.Pasos);
    }

    /// <summary>
    /// Un «1» solitario delante del único párrafo no ayuda a retomar nada: no
    /// hay otro paso del que distinguirlo.
    /// </summary>
    [Fact]
    public void UnSoloParrafo_NoSeNumera()
    {
        var pasos = PasosDeElaboracion.De("Mezclar todo y servir frío.");

        Assert.Single(pasos.Pasos);
        Assert.False(pasos.SeNumeran);
    }

    [Theory]
    [InlineData("1. Batir los huevos.\n2. Freír la patata.")]
    [InlineData("1) Batir los huevos.\n2) Freír la patata.")]
    [InlineData("1 - Batir los huevos.\n2 - Freír la patata.")]
    [InlineData("1: Batir los huevos.\n2: Freír la patata.")]
    [InlineData("1º Batir los huevos.\n2º Freír la patata.")]
    [InlineData("Paso 1: batir los huevos.\nPaso 2: freír la patata.")]
    [InlineData("paso 1. Batir los huevos.\npaso 2. Freír la patata.")]
    public void SiElAutorYaLosNumero_NoSeNumeranOtraVez(string elaboracion)
    {
        var pasos = PasosDeElaboracion.De(elaboracion);

        Assert.Equal(2, pasos.Pasos.Count);
        Assert.False(pasos.SeNumeran);
    }

    /// <summary>
    /// Basta un párrafo con número propio para no numerar ninguno: numerar unos
    /// sí y otros no dejaría una lista con saltos.
    /// </summary>
    [Fact]
    public void ConUnSoloParrafoNumeradoPorElAutor_NoSeNumeraNinguno()
    {
        var pasos = PasosDeElaboracion.De("Precalentar el horno.\n1. Batir los huevos.\n2. Hornear.");

        Assert.False(pasos.SeNumeran);
    }

    /// <summary>
    /// Empezar por una cifra no es numerar: son cantidades, tiempos o
    /// temperaturas, y esos pasos sí necesitan su número.
    /// </summary>
    [Theory]
    [InlineData("200 g de harina se tamizan.\nSe añade la leche.")]
    [InlineData("2 huevos se baten aparte.\nSe mezclan con lo demás.")]
    [InlineData("1,5 litros de agua a hervir.\nSe echa la pasta.")]
    [InlineData("1.5 litros de agua a hervir.\nSe echa la pasta.")]
    [InlineData("1-2 minutos por cada lado.\nSe sirve caliente.")]
    [InlineData("180 °C durante media hora.\nSe deja enfriar.")]
    [InlineData("90 °C durante media hora.\nSe deja enfriar.")]
    public void EmpezarPorUnaCantidad_NoCuentaComoNumeracionPropia(string elaboracion)
    {
        Assert.True(PasosDeElaboracion.De(elaboracion).SeNumeran);
    }

    [Fact]
    public void ElaboracionVacia_NoTienePasos()
    {
        var pasos = PasosDeElaboracion.De("   \n  ");

        Assert.Empty(pasos.Pasos);
        Assert.False(pasos.SeNumeran);
    }
}
