using Bunit;
using Recetas.Contratos.Recetas;
using Recetas.Web.Pages;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Paginas;

/// <summary>
/// El recetario (050): tarjetas que llevan a la ficha y filtro por tipo de plato.
/// </summary>
/// <remarks>
/// El filtro trabaja sobre lo ya cargado. Lo que se vigila es que ofrezca solo
/// lo que sirve —los tipos que hay— y que no esconda recetas sin forma de
/// volver a verlas.
/// </remarks>
public class MisRecetasTests : ContextoDeWeb
{
    [Fact]
    public void CadaReceta_EsUnEnlaceASuFicha()
    {
        var tortilla = Resumen("Tortilla de patatas", "PlatoPrincipal");
        var pantalla = Pintar(tortilla);

        var enlace = pantalla.FindAll("a").Single(a => a.TextContent.Contains("Tortilla de patatas"));

        Assert.Equal($"/recetas/{tortilla.Id}", enlace.GetAttribute("href"));
    }

    [Fact]
    public void LaTarjeta_DiceElTipoElTiempoYSiEstaPublicada()
    {
        var pantalla = Pintar(
            Resumen("Tarta de queso", "Postre", minutos: 60, visibilidad: "Publica"));

        var tarjeta = pantalla.FindAll("a").Single(a => a.TextContent.Contains("Tarta de queso"));

        Assert.Contains("Postre", tarjeta.TextContent);
        Assert.Contains("60 min", tarjeta.TextContent);
        Assert.Contains("Publicada", tarjeta.TextContent);
    }

    [Fact]
    public void ConVariosTipos_OfreceTodasYUnBotonPorCadaTipoQueHay()
    {
        var pantalla = Pintar(
            Resumen("Tortilla", "PlatoPrincipal"),
            Resumen("Flan", "Postre"),
            Resumen("Pollo al ajillo", "PlatoPrincipal"));

        Assert.Equal(["Todas", "Plato principal", "Postre"], BotonesDelFiltro(pantalla));
    }

    /// <summary>
    /// El orden es el del menú —entrante antes que postre—, no el de llegada de
    /// las recetas, que es por fecha y cambiaría el filtro de sitio cada vez que
    /// se edita una.
    /// </summary>
    [Fact]
    public void LosTipos_SalenEnElOrdenDelMenu()
    {
        var pantalla = Pintar(
            Resumen("Flan", "Postre"),
            Resumen("Gazpacho", "Entrante"),
            Resumen("Lentejas", "PrimerPlato"));

        Assert.Equal(["Todas", "Entrante", "Primer plato", "Postre"], BotonesDelFiltro(pantalla));
    }

    [Fact]
    public void AlEntrar_EstaMarcadoTodas_YSeVenTodasLasRecetas()
    {
        var pantalla = Pintar(Resumen("Tortilla", "PlatoPrincipal"), Resumen("Flan", "Postre"));

        Assert.Equal("true", Boton(pantalla, "Todas").GetAttribute("aria-pressed"));
        Assert.Equal("false", Boton(pantalla, "Postre").GetAttribute("aria-pressed"));
        Assert.Equal(["Tortilla", "Flan"], Nombres(pantalla));
    }

    [Fact]
    public void AlPulsarUnTipo_QuedanSoloSusRecetas_SinPedirNadaALaApi()
    {
        var pantalla = Pintar(
            Resumen("Tortilla", "PlatoPrincipal"),
            Resumen("Flan", "Postre"),
            Resumen("Natillas", "Postre"));

        var peticionesAntes = Respuestas.Peticiones.Count;

        Boton(pantalla, "Postre").Click();

        Assert.Equal(["Flan", "Natillas"], Nombres(pantalla));
        Assert.Equal("true", Boton(pantalla, "Postre").GetAttribute("aria-pressed"));
        Assert.Equal("false", Boton(pantalla, "Todas").GetAttribute("aria-pressed"));
        Assert.Equal(peticionesAntes, Respuestas.Peticiones.Count);
    }

    [Fact]
    public void AlPulsarTodas_VuelvenTodas()
    {
        var pantalla = Pintar(Resumen("Tortilla", "PlatoPrincipal"), Resumen("Flan", "Postre"));

        Boton(pantalla, "Postre").Click();
        Boton(pantalla, "Todas").Click();

        Assert.Equal(["Tortilla", "Flan"], Nombres(pantalla));
    }

    /// <summary>
    /// Con un solo tipo el filtro no puede cambiar nada: sería una fila de
    /// botones que no hace nada.
    /// </summary>
    [Fact]
    public void ConUnSoloTipo_NoHayFiltro()
    {
        var pantalla = Pintar(Resumen("Tortilla", "PlatoPrincipal"), Resumen("Pollo", "PlatoPrincipal"));

        Assert.Empty(BotonesDelFiltro(pantalla));
    }

    [Fact]
    public void ConElRecetarioVacio_NoHayFiltro_YSeExplicaQueHacer()
    {
        var pantalla = Pintar();

        Assert.Empty(BotonesDelFiltro(pantalla));
        Assert.Contains("Todavía no has guardado ninguna receta", pantalla.Markup);
    }

    // ------------------------------------------------------------- Auxiliares

    private IRenderedComponent<MisRecetas> Pintar(params ResumenDeReceta[] recetas)
    {
        Respuestas.Para("recetas", recetas.ToList());

        var pantalla = RenderComponent<MisRecetas>();

        pantalla.WaitForAssertion(() => Assert.DoesNotContain("Cargando…", pantalla.Markup));

        return pantalla;
    }

    /// <summary>Los botones con estado pulsado: el filtro, y nada más en esta página.</summary>
    private static List<string> BotonesDelFiltro(IRenderedComponent<MisRecetas> pantalla) =>
        pantalla.FindAll("button[aria-pressed]").Select(boton => boton.TextContent.Trim()).ToList();

    private static AngleSharp.Dom.IElement Boton(IRenderedComponent<MisRecetas> pantalla, string texto) =>
        pantalla.FindAll("button[aria-pressed]").Single(boton => boton.TextContent.Trim() == texto);

    private static List<string> Nombres(IRenderedComponent<MisRecetas> pantalla) =>
        pantalla.FindAll(".nombre").Select(nombre => nombre.TextContent.Trim()).ToList();

    private static ResumenDeReceta Resumen(
        string nombre,
        string tipo,
        int? minutos = null,
        string visibilidad = "Privada") =>
        new(Guid.NewGuid(), nombre, tipo, visibilidad, DateTimeOffset.UtcNow, true, null,
            TiempoDePreparacion: minutos);
}
