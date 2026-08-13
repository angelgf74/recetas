using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Recetas.Web.Componentes;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Componentes;

/// <summary>
/// El modal de ayuda (043): que abra, que cierre de las tres formas
/// previstas y que lleve el contenido mínimo que pide el criterio de
/// aceptación. No comprueba que el texto sea exacto —cambiará con el
/// producto— solo que las secciones clave están presentes.
/// </summary>
public class AyudaTests : ContextoDeWeb
{
    [Fact]
    public void EmpiezaCerrada()
    {
        var componente = RenderComponent<Ayuda>();

        Assert.DoesNotContain("role=\"dialog\"", componente.Markup);
    }

    [Fact]
    public void AlPulsarElBoton_SeAbre()
    {
        var componente = RenderComponent<Ayuda>();

        componente.Find("button.enlace-ayuda").Click();

        Assert.NotNull(componente.Find("div[role='dialog']"));
    }

    [Fact]
    public void AlPulsarCerrar_SeCierra()
    {
        var componente = RenderComponent<Ayuda>();
        componente.Find("button.enlace-ayuda").Click();

        componente.Find("button[aria-label='Cerrar']").Click();

        Assert.DoesNotContain("role=\"dialog\"", componente.Markup);
    }

    [Fact]
    public void AlPulsarEscape_SeCierra()
    {
        var componente = RenderComponent<Ayuda>();
        componente.Find("button.enlace-ayuda").Click();

        componente.Find("div[role='dialog']").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.DoesNotContain("role=\"dialog\"", componente.Markup);
    }

    [Fact]
    public void AlPulsarFuera_SeCierra()
    {
        var componente = RenderComponent<Ayuda>();
        componente.Find("button.enlace-ayuda").Click();

        componente.Find("div[role='dialog']").Click();

        Assert.DoesNotContain("role=\"dialog\"", componente.Markup);
    }

    [Fact]
    public void CubreLasSeccionesMinimas()
    {
        var componente = RenderComponent<Ayuda>();
        componente.Find("button.enlace-ayuda").Click();

        Assert.Contains("Tu cuenta", componente.Markup);
        Assert.Contains("Tu recetario", componente.Markup);
        Assert.Contains("Buscar", componente.Markup);
        Assert.Contains("Ajustar raciones", componente.Markup);
        Assert.Contains("Importar una receta", componente.Markup);
        Assert.Contains("Imprimir y exportar", componente.Markup);
        Assert.Contains("Denunciar", componente.Markup);
    }
}
