using Recetas.Dominio.Recetas;

namespace Recetas.Dominio.Tests.Recetas;

public class TiempoDePreparacionDeRecetaTests
{
    private static readonly DateTimeOffset Momento = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private static Receta Crear(int? tiempoDePreparacion = 30) =>
        Receta.Crear(
            Guid.NewGuid(), "Tortitas", TipoDePlato.Postre, "Mezclar y cuajar.", Momento,
            raciones: null, tiempoDePreparacion: tiempoDePreparacion);

    [Fact]
    public void SinIndicarlo_LaRecetaNoTieneTiempo()
    {
        Assert.Null(Crear(tiempoDePreparacion: null).TiempoDePreparacion);
    }

    [Fact]
    public void ConUnValorValido_LoGuarda()
    {
        Assert.Equal(30, Crear(30).TiempoDePreparacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(601)]
    public void FueraDeRango_NoSePuedeCrear(int minutos)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Crear(minutos));
    }

    [Fact]
    public void Actualizar_PuedeCambiarlo()
    {
        var receta = Crear(30);

        receta.Actualizar("Tortitas", TipoDePlato.Postre, "Mezclar.", Momento, tiempoDePreparacion: 45);

        Assert.Equal(45, receta.TiempoDePreparacion);
    }

    [Fact]
    public void Actualizar_PuedeQuitarlo()
    {
        var receta = Crear(30);

        // Quitarlo es una edición legítima: "resulta que no sé cuánto tarda".
        receta.Actualizar("Tortitas", TipoDePlato.Postre, "Mezclar.", Momento, tiempoDePreparacion: null);

        Assert.Null(receta.TiempoDePreparacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(601)]
    public void Actualizar_FueraDeRango_Revienta(int minutos)
    {
        var receta = Crear(30);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            receta.Actualizar("Tortitas", TipoDePlato.Postre, "Mezclar.", Momento, tiempoDePreparacion: minutos));

        // Y la receta se queda como estaba.
        Assert.Equal(30, receta.TiempoDePreparacion);
    }
}
