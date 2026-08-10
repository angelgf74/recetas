using Recetas.Aplicacion.Recetas;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Tests.Recetas;

public class LectorDeRecetaEnMicrodatosTests
{
    private const string RecetaCompleta =
        """
        <!DOCTYPE html>
        <html><body>
        <div itemscope itemtype="https://schema.org/Recipe">
          <h1 itemprop="name">Tortilla de patatas</h1>
          <span itemprop="recipeYield">4 raciones</span>
          <ul>
            <li itemprop="recipeIngredient">6 huevos</li>
            <li itemprop="recipeIngredient">800 g de patatas</li>
            <li itemprop="recipeIngredient">sal al gusto</li>
          </ul>
          <ol>
            <li itemprop="recipeInstructions" itemscope itemtype="https://schema.org/HowToStep">
              <span itemprop="text">Pelar y cortar las patatas.</span>
            </li>
            <li itemprop="recipeInstructions" itemscope itemtype="https://schema.org/HowToStep">
              <span itemprop="text">Freírlas a fuego medio.</span>
            </li>
          </ol>
          <img itemprop="image" src="https://ejemplo.com/foto.jpg" />
        </div>
        </body></html>
        """;

    [Fact]
    public void UnaRecetaCompleta_SeLeeEntera()
    {
        var receta = LectorDeRecetaEnMicrodatos.Leer(RecetaCompleta);

        Assert.NotNull(receta);
        Assert.Equal("Tortilla de patatas", receta.Nombre);
        Assert.Equal(4, receta.Raciones);
        Assert.Equal(3, receta.Ingredientes.Count);
        Assert.Contains("Pelar y cortar las patatas.", receta.Elaboracion);
        Assert.Contains("Freírlas a fuego medio.", receta.Elaboracion);
        Assert.Equal("https://ejemplo.com/foto.jpg", receta.UrlDeImagen);
    }

    [Fact]
    public void LosIngredientes_LleganPartidos()
    {
        var receta = LectorDeRecetaEnMicrodatos.Leer(RecetaCompleta);

        var patatas = receta!.Ingredientes.Single(linea => linea.Nombre == "patatas");

        Assert.Equal(800m, patatas.Cantidad);
        Assert.Equal(Unidad.Gramo, patatas.Unidad);
    }

    [Fact]
    public void UnIngredienteIlegible_NoSePierde()
    {
        var receta = LectorDeRecetaEnMicrodatos.Leer(RecetaCompleta);

        Assert.Contains(receta!.Ingredientes, linea => linea.Nombre == "sal al gusto");
    }

    [Fact]
    public void UnPasoDeTextoSuelto_TambienSeLee()
    {
        var receta = LectorDeRecetaEnMicrodatos.Leer(
            """
            <div itemscope itemtype="https://schema.org/Recipe">
              <span itemprop="name">Pan</span>
              <li itemprop="recipeIngredient">500 g de harina</li>
              <p itemprop="recipeInstructions">Amasar y hornear.</p>
            </div>
            """);

        Assert.Equal("Amasar y hornear.", receta!.Elaboracion);
    }

    /// <summary>
    /// Un <c>itemscope</c> ajeno a la receta (información nutricional) no debe
    /// prestar su <c>itemprop="name"</c> al nombre de la receta.
    /// </summary>
    [Fact]
    public void UnItemscopeAjeno_NoContaminaLosCampos()
    {
        var receta = LectorDeRecetaEnMicrodatos.Leer(
            """
            <div itemscope itemtype="https://schema.org/Recipe">
              <div itemprop="nutrition" itemscope itemtype="https://schema.org/NutritionInformation">
                <span itemprop="name">Ficha nutricional</span>
                <span itemprop="calories">200 calorías</span>
              </div>
              <span itemprop="name">Con info nutricional</span>
              <li itemprop="recipeIngredient">1 unidad de algo</li>
            </div>
            """);

        // El itemprop="name" ajeno va primero en el documento: si el alcance no
        // filtrara por itemscope, "FirstOrDefault" se quedaría con el suyo.
        Assert.Equal("Con info nutricional", receta!.Nombre);
    }

    [Fact]
    public void UnaPaginaSinMicrodatos_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnMicrodatos.Leer("<html><body>Hola</body></html>"));
    }

    [Fact]
    public void UnItemscopeDeOtroTipo_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnMicrodatos.Leer(
            """
            <div itemscope itemtype="https://schema.org/NewsArticle">
              <span itemprop="name">Una noticia</span>
            </div>
            """));
    }

    [Fact]
    public void UnaRecetaSinNombre_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnMicrodatos.Leer(
            """
            <div itemscope itemtype="https://schema.org/Recipe">
              <li itemprop="recipeIngredient">300 g de harina</li>
            </div>
            """));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SinHtml_NoDevuelveNada(string html)
    {
        Assert.Null(LectorDeRecetaEnMicrodatos.Leer(html));
    }

    [Fact]
    public void UnNombreLarguisimo_SeRecorta()
    {
        var largo = new string('a', 500);

        var receta = LectorDeRecetaEnMicrodatos.Leer(
            $"""
             <div itemscope itemtype="https://schema.org/Recipe">
               <span itemprop="name">{largo}</span>
               <li itemprop="recipeIngredient">1 unidad de algo</li>
             </div>
             """);

        Assert.True(receta!.Nombre.Length <= Receta.LongitudMaximaDelNombre);
    }
}
