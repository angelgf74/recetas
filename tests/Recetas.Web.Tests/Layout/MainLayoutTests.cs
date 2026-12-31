using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Recetas.Web.Layout;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Layout;

/// <summary>
/// La navegación (050): en pantallas estrechas, una barra al pie con los cinco
/// destinos siempre a la vista, en lugar de un botón de menú que los escondía.
/// </summary>
/// <remarks>
/// bUnit no ejecuta un navegador de verdad, así que no ve cuál de las dos
/// navegaciones enseña el CSS en cada ancho: eso hay que mirarlo en pantalla.
/// Lo que sí prueba es lo que depende de Blazor: qué destinos se ofrecen, cuál
/// queda señalado y que «Salir» siga existiendo ahora que no cuelga del menú.
/// </remarks>
public class MainLayoutTests : ContextoDeWeb
{
    [Fact]
    public void LaBarraInferior_OfreceLosCincoDestinos_ConSuTexto()
    {
        var pantalla = Pintar();

        var destinos = pantalla.FindAll("nav.barra-inferior a")
            .Select(enlace => (Texto: enlace.TextContent.Trim(), Destino: enlace.GetAttribute("href")))
            .ToList();

        Assert.Equal(
            [
                ("Mi recetario", "/recetas"),
                ("Buscar", "/buscar"),
                ("Nueva", "/recetas/nueva"),
                ("Favoritos", "/favoritos"),
                ("Mi cuenta", "/mi-cuenta")
            ],
            destinos);
    }

    [Fact]
    public void YaNoHayBotonDeMenu()
    {
        var pantalla = Pintar();

        Assert.DoesNotContain(
            pantalla.FindAll("button"),
            boton => boton.GetAttribute("aria-label") is "Abrir menú" or "Cerrar menú");
    }

    [Theory]
    [InlineData("recetas", "Mi recetario")]
    [InlineData("recetas/11111111-1111-1111-1111-111111111111", "Mi recetario")]
    [InlineData("recetas/11111111-1111-1111-1111-111111111111/editar", "Mi recetario")]
    [InlineData("recetas/nueva", "Nueva")]
    [InlineData("buscar", "Buscar")]
    [InlineData("favoritos", "Favoritos")]
    [InlineData("mi-cuenta", "Mi cuenta")]
    public void LaBarraInferior_SenalaSoloElDestinoEnElQueSeEsta(string ruta, string esperado)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(ruta);

        var pantalla = Pintar();

        var senalados = pantalla.FindAll("nav.barra-inferior a[aria-current='page']")
            .Select(enlace => enlace.TextContent.Trim());

        Assert.Equal([esperado], senalados);
    }

    /// <summary>
    /// La cabecera no se vuelve a crear al navegar: si lo señalado solo se
    /// calculara al pintarla, se quedaría marcando la primera página.
    /// </summary>
    [Fact]
    public void AlNavegar_LoSenaladoCambia()
    {
        var navegacion = Services.GetRequiredService<NavigationManager>();
        navegacion.NavigateTo("recetas");
        var pantalla = Pintar();

        navegacion.NavigateTo("favoritos");

        pantalla.WaitForAssertion(() => Assert.Equal(
            ["Favoritos"],
            pantalla.FindAll("nav.barra-inferior a[aria-current='page']").Select(e => e.TextContent.Trim())));
    }

    [Fact]
    public void EnLaPortada_NoSeSenalaNinguno()
    {
        var pantalla = Pintar();

        Assert.Empty(pantalla.FindAll("nav.barra-inferior a[aria-current='page']"));
    }

    /// <summary>
    /// «Salir» vivía dentro del menú desplegable. Al quitar el menú no puede
    /// desaparecer con él: en móvil sería una sesión que no se puede cerrar.
    /// </summary>
    [Fact]
    public void Salir_EstaEnLaCabecera_FueraDeCualquierNavegacion_YCierraLaSesion()
    {
        var pantalla = Pintar();

        var salir = pantalla.FindAll("header button").Single(boton => boton.TextContent.Trim() == "Salir");
        Assert.Null(salir.Closest("nav"));

        salir.Click();

        pantalla.WaitForAssertion(() => Assert.Empty(pantalla.FindAll("nav.barra-inferior")));
    }

    [Fact]
    public void LaCabecera_SigueOfreciendoLaNavegacion_ParaPantallasAnchas()
    {
        var pantalla = Pintar();

        var enlaces = pantalla.FindAll("header nav a").Select(enlace => enlace.TextContent.Trim());

        Assert.Equal(["Mi recetario", "Favoritos", "Buscar", "Mi cuenta"], enlaces);
    }

    [Fact]
    public void ConSesion_MuestraElBotonDeAyuda()
    {
        var pantalla = Pintar();

        Assert.NotNull(pantalla.Find("button.enlace-ayuda"));
    }

    private IRenderedComponent<MainLayout> Pintar()
    {
        var pantalla = RenderComponent<MainLayout>();

        // La sesión se lee de forma asíncrona al iniciarse el componente.
        pantalla.WaitForAssertion(() => Assert.NotEmpty(pantalla.FindAll("header nav")));

        return pantalla;
    }
}

/// <summary>
/// El botón de ayuda (043) tiene que verse también sin sesión: cubre el alta
/// y el inicio de sesión, así que no puede depender de <c>RutaProtegida</c>.
/// </summary>
public class MainLayoutSinSesionTests : ContextoDeWeb
{
    public MainLayoutSinSesionTests() : base(conSesion: false)
    {
    }

    [Fact]
    public void SinSesion_MuestraLaAyuda_YNiBarraNiNavegacionNiSalir()
    {
        var pantalla = RenderComponent<MainLayout>();

        Assert.NotNull(pantalla.Find("button.enlace-ayuda"));
        Assert.Empty(pantalla.FindAll("nav"));
        Assert.DoesNotContain(pantalla.FindAll("button"), boton => boton.TextContent.Trim() == "Salir");
    }
}
