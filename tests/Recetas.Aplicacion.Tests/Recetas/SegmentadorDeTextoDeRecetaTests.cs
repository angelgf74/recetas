using Recetas.Aplicacion.Recetas;

namespace Recetas.Aplicacion.Tests.Recetas;

public class SegmentadorDeTextoDeRecetaTests
{
    [Fact]
    public void ConEncabezados_RepartElTextoEntreIngredientesYElaboracion()
    {
        var texto =
            """
            Fabada asturiana
            Ingredientes
            500 g de fabes
            2 chorizos
            Elaboración
            Poner las fabes en remojo.
            Cocer todo a fuego lento.
            """;

        var (receta, conEncabezados) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.True(conEncabezados);
        Assert.Equal("Fabada asturiana", receta!.Nombre);
        Assert.Equal(2, receta.Ingredientes.Count);
        Assert.Contains("Poner las fabes en remojo.", receta.Elaboracion);
        Assert.Contains("Cocer todo a fuego lento.", receta.Elaboracion);
    }

    [Fact]
    public void ConEncabezadosSinAcentoNiMayusculas_LosReconoceIgual()
    {
        // El OCR no siempre respeta tildes ni mayúsculas.
        var texto =
            """
            Migas
            ingredientes:
            300 g de pan
            elaboracion:
            Freir el pan.
            """;

        var (receta, conEncabezados) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.True(conEncabezados);
        Assert.Single(receta!.Ingredientes);
        Assert.Contains("Freir el pan.", receta.Elaboracion);
    }

    [Fact]
    public void ConEncabezados_QuitaViñetasYNumeracionDeLaElaboracion()
    {
        var texto =
            """
            Tortilla
            Ingredientes
            4 huevos
            Elaboración
            1. Batir los huevos.
            2. Cuajar en la sartén.
            """;

        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.Equal("Batir los huevos.\nCuajar en la sartén.", receta!.Elaboracion);
    }

    [Fact]
    public void SinEncabezados_LaPrimeraLineaEsElNombreYLoDemasSeReparte()
    {
        var texto =
            """
            Tortilla de patatas
            4 huevos
            2 patatas grandes
            Se pelan y se fríen las patatas antes de mezclarlas con el huevo.
            """;

        var (receta, conEncabezados) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.False(conEncabezados);
        Assert.Equal("Tortilla de patatas", receta!.Nombre);
        Assert.Equal(2, receta.Ingredientes.Count);
        Assert.Contains("Se pelan y se fríen las patatas", receta.Elaboracion);
    }

    [Fact]
    public void SinEncabezados_LineasConVinetaTambienSeTratanComoIngredientes()
    {
        var texto =
            """
            Ensalada
            - 1 lechuga
            - 2 tomates
            Mezclar todo.
            """;

        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.Equal(2, receta!.Ingredientes.Count);
    }

    [Fact]
    public void UnaLineaDeIngredienteIlegible_SeConservaComoNombre()
    {
        var texto =
            """
            Ensalada
            Ingredientes
            un chorrito de aceite de oliva
            Elaboración
            Mezclar.
            """;

        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        var ingrediente = Assert.Single(receta!.Ingredientes);
        Assert.Equal("un chorrito de aceite de oliva", ingrediente.Nombre);
        Assert.Null(ingrediente.Cantidad);
    }

    [Fact]
    public void TextoVacio_DevuelveNull()
    {
        var (receta, conEncabezados) = SegmentadorDeTextoDeReceta.Segmentar("   \n  \n");

        Assert.Null(receta);
        Assert.False(conEncabezados);
    }

    [Fact]
    public void TextoNulo_DevuelveNull()
    {
        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(null);

        Assert.Null(receta);
    }

    [Fact]
    public void ConEncabezadosPeroSinLineaAntes_NoHayNombreYDevuelveNull()
    {
        var texto =
            """
            Ingredientes
            300 g de harina
            """;

        var (receta, _) = SegmentadorDeTextoDeReceta.Segmentar(texto);

        Assert.Null(receta);
    }
}
