using Bunit;
using Recetas.Contratos.Recetas;
using Recetas.Web.Pages;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Paginas;

/// <summary>
/// "Cargar más" (029): que aparezca solo cuando toca, y que sume a lo que ya
/// se veía en vez de sustituirlo.
/// </summary>
public class BuscarTests : ContextoDeWeb
{
    [Fact]
    public void SinMasResultados_NoOfreceCargarMas()
    {
        Respuestas.Para("recetas/busqueda", new RespuestaDeBusqueda([Resumen("Tortilla")], HayMas: false));

        var pantalla = RenderComponent<Buscar>();
        pantalla.Find("form").Submit();

        pantalla.WaitForAssertion(() => Assert.Contains("Tortilla", pantalla.Markup));
        Assert.DoesNotContain("Cargar más", pantalla.Markup);
    }

    [Fact]
    public void ConMasResultados_OfreceCargarMasYAlPulsarloAcumulaSinSustituir()
    {
        Respuestas.Para("recetas/busqueda",
            new RespuestaDeBusqueda([Resumen("Tortilla"), Resumen("Gazpacho")], HayMas: true));
        Respuestas.Para("recetas/busqueda?desde=2",
            new RespuestaDeBusqueda([Resumen("Lentejas")], HayMas: false));

        var pantalla = RenderComponent<Buscar>();
        pantalla.Find("form").Submit();

        pantalla.WaitForAssertion(() => Assert.Contains("Cargar más", pantalla.Markup));

        pantalla.FindAll("button").First(boton => boton.TextContent.Contains("Cargar más")).Click();

        pantalla.WaitForAssertion(() => Assert.Contains("Lentejas", pantalla.Markup));

        // Lo que ya se veía sigue ahí: "Cargar más" suma, no sustituye.
        Assert.Contains("Tortilla", pantalla.Markup);
        Assert.Contains("Gazpacho", pantalla.Markup);

        // Sin nada más que traer, el botón deja de ofrecerse.
        Assert.DoesNotContain("Cargar más", pantalla.Markup);
    }

    [Fact]
    public void NuevaBusqueda_SustituyeEnVezDeAcumular()
    {
        // Si "Buscar" acumulara igual que "Cargar más", cambiar de criterio
        // dejaría mezclados los resultados del criterio anterior con los nuevos.
        Respuestas.Para("recetas/busqueda",
            new RespuestaDeBusqueda([Resumen("Tortilla")], HayMas: false));
        Respuestas.Para("recetas/busqueda?nombre=gazpacho",
            new RespuestaDeBusqueda([Resumen("Gazpacho")], HayMas: false));

        var pantalla = RenderComponent<Buscar>();
        pantalla.Find("form").Submit();
        pantalla.WaitForAssertion(() => Assert.Contains("Tortilla", pantalla.Markup));

        pantalla.Find("#nombre").Change("gazpacho");
        pantalla.Find("form").Submit();

        pantalla.WaitForAssertion(() => Assert.Contains("Gazpacho", pantalla.Markup));
        Assert.DoesNotContain("Tortilla", pantalla.Markup);
    }

    private static ResumenDeReceta Resumen(string nombre) =>
        new(Guid.NewGuid(), nombre, "PlatoPrincipal", "Privada", DateTimeOffset.UtcNow, true, null);
}
