using Recetas.Aplicacion.Recetas;
using Recetas.Dominio.Recetas;

namespace Recetas.Aplicacion.Tests.Recetas;

public class LectorDeRecetaEnRdfaTests
{
    private const string RecetaCompleta =
        """
        <!DOCTYPE html>
        <html><body>
        <div vocab="https://schema.org/" typeof="Recipe">
          <h1 property="name">Tortilla de patatas</h1>
          <span property="recipeYield">4 raciones</span>
          <ul>
            <li property="recipeIngredient">6 huevos</li>
            <li property="recipeIngredient">800 g de patatas</li>
            <li property="recipeIngredient">sal al gusto</li>
          </ul>
          <ol>
            <li property="recipeInstructions" typeof="HowToStep">
              <span property="text">Pelar y cortar las patatas.</span>
            </li>
            <li property="recipeInstructions" typeof="HowToStep">
              <span property="text">Freírlas a fuego medio.</span>
            </li>
          </ol>
          <img property="image" src="https://ejemplo.com/foto.jpg" />
        </div>
        </body></html>
        """;

    [Fact]
    public void UnaRecetaCompleta_SeLeeEntera()
    {
        var receta = LectorDeRecetaEnRdfa.Leer(RecetaCompleta);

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
        var receta = LectorDeRecetaEnRdfa.Leer(RecetaCompleta);

        var patatas = receta!.Ingredientes.Single(linea => linea.Nombre == "patatas");

        Assert.Equal(800m, patatas.Cantidad);
        Assert.Equal(Unidad.Gramo, patatas.Unidad);
    }

    [Fact]
    public void UnPasoDeTextoSuelto_TambienSeLee()
    {
        var receta = LectorDeRecetaEnRdfa.Leer(
            """
            <div vocab="https://schema.org/" typeof="Recipe">
              <span property="name">Pan</span>
              <li property="recipeIngredient">500 g de harina</li>
              <p property="recipeInstructions">Amasar y hornear.</p>
            </div>
            """);

        Assert.Equal("Amasar y hornear.", receta!.Elaboracion);
    }

    /// <summary>
    /// Un <c>typeof</c> ajeno a la receta (información nutricional) no debe
    /// prestar su <c>property="name"</c> al nombre de la receta.
    /// </summary>
    [Fact]
    public void UnTypeofAjeno_NoContaminaLosCampos()
    {
        var receta = LectorDeRecetaEnRdfa.Leer(
            """
            <div vocab="https://schema.org/" typeof="Recipe">
              <div property="nutrition" typeof="NutritionInformation">
                <span property="name">Ficha nutricional</span>
                <span property="calories">200 calorías</span>
              </div>
              <span property="name">Con info nutricional</span>
              <li property="recipeIngredient">1 unidad de algo</li>
            </div>
            """);

        // El property="name" ajeno va primero en el documento: si el alcance no
        // filtrara por typeof, "FirstOrDefault" se quedaría con el suyo.
        Assert.Equal("Con info nutricional", receta!.Nombre);
    }

    /// <summary>Con prefijo, en vez del <c>vocab</c> por defecto de <c>schema.org</c>.</summary>
    [Fact]
    public void UnTipoConPrefijo_SeReconoce()
    {
        var receta = LectorDeRecetaEnRdfa.Leer(
            """
            <div prefix="schema: https://schema.org/" typeof="schema:Recipe">
              <span property="schema:name">Gazpacho</span>
              <li property="schema:recipeIngredient">500 g de tomate</li>
            </div>
            """);

        Assert.Equal("Gazpacho", receta!.Nombre);
    }

    [Fact]
    public void UnaPaginaSinRdfa_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnRdfa.Leer("<html><body>Hola</body></html>"));
    }

    [Fact]
    public void UnTypeofDeOtroTipo_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnRdfa.Leer(
            """
            <div vocab="https://schema.org/" typeof="NewsArticle">
              <span property="name">Una noticia</span>
            </div>
            """));
    }

    [Fact]
    public void UnaRecetaSinNombre_NoDevuelveNada()
    {
        Assert.Null(LectorDeRecetaEnRdfa.Leer(
            """
            <div vocab="https://schema.org/" typeof="Recipe">
              <li property="recipeIngredient">300 g de harina</li>
            </div>
            """));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SinHtml_NoDevuelveNada(string html)
    {
        Assert.Null(LectorDeRecetaEnRdfa.Leer(html));
    }

    [Fact]
    public void UnNombreLarguisimo_SeRecorta()
    {
        var largo = new string('a', 500);

        var receta = LectorDeRecetaEnRdfa.Leer(
            $"""
             <div vocab="https://schema.org/" typeof="Recipe">
               <span property="name">{largo}</span>
               <li property="recipeIngredient">1 unidad de algo</li>
             </div>
             """);

        Assert.True(receta!.Nombre.Length <= Receta.LongitudMaximaDelNombre);
    }
}
