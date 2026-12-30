using System.Net;
using System.Text.RegularExpressions;

namespace Recetas.Web.Tests.Paginas;

/// <summary>
/// Lo que un buscador lee de la portada (048): el título y la descripción de
/// <c>wwwroot/index.html</c>, que es todo lo que llega antes de que arranque Blazor.
/// </summary>
/// <remarks>
/// Estos tests leen los ficheros del repositorio, no renderizan nada: lo que vigilan
/// es texto estático que ningún componente produce, y que el título de la portada
/// está escrito en dos sitios que deben decir lo mismo.
/// </remarks>
public class PortadaParaBuscadoresTests
{
    private const string PaginaDeEntrada = "src/Recetas.Web/wwwroot/index.html";

    [Fact]
    public void LaPaginaDeEntrada_LlevaUnaDescripcionQueCabeEnUnResultadoDeBusqueda()
    {
        var descripcion = Descripcion(Leer(PaginaDeEntrada));

        Assert.NotNull(descripcion);
        // Menos que esto no describe nada; más, el buscador lo corta.
        Assert.InRange(descripcion.Length, 70, 160);
    }

    [Fact]
    public void ElTituloDeLaPaginaDeEntrada_DiceQueEsYNoSoloComoSeLlama()
    {
        var titulo = Titulo(Leer(PaginaDeEntrada));

        Assert.StartsWith("Recetas: ", titulo);
        Assert.InRange(titulo.Length, 20, 60);
    }

    /// <summary>
    /// <c>HeadOutlet</c> sustituye el título de <c>index.html</c> por el
    /// <c>PageTitle</c> de la página en cuanto arranca Blazor. Si la portada dice
    /// otra cosa, el buscador que ejecuta el código ve un título y el que no, otro.
    /// </summary>
    [Fact]
    public void LaPortada_PoneElMismoTituloQueLaPaginaDeEntrada()
    {
        var deLaPortada = Regex.Match(Leer("src/Recetas.Web/Pages/Home.razor"), "<PageTitle>(.*?)</PageTitle>");

        Assert.True(deLaPortada.Success, "Home.razor ya no declara <PageTitle>.");
        Assert.Equal(Titulo(Leer(PaginaDeEntrada)), WebUtility.HtmlDecode(deLaPortada.Groups[1].Value));
    }

    /// <summary>
    /// Sin el fichero, nginx responde a <c>/robots.txt</c> con la propia portada
    /// (todo lo que no encuentra va a <c>index.html</c>) y con un <c>200</c>.
    /// </summary>
    [Fact]
    public void HayUnRobotsTxtDeVerdad_QueDejaPasarALosBuscadores()
    {
        var robots = Leer("src/Recetas.Web/wwwroot/robots.txt");

        Assert.DoesNotContain("<html", robots, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("User-agent: *", robots);
        Assert.DoesNotMatch(@"(?m)^Disallow:\s*/\s*$", robots);
    }

    private static string Titulo(string html) =>
        WebUtility.HtmlDecode(Regex.Match(html, "<title>(.*?)</title>").Groups[1].Value);

    private static string? Descripcion(string html)
    {
        var etiqueta = Regex.Match(html, "<meta\\s+name=\"description\"\\s+content=\"(.*?)\"\\s*/?>", RegexOptions.Singleline);
        return etiqueta.Success ? WebUtility.HtmlDecode(etiqueta.Groups[1].Value) : null;
    }

    private static string Leer(string ruta)
    {
        var completa = Path.Combine(RaizDelRepositorio(), ruta);
        Assert.True(File.Exists(completa), $"No existe {ruta}.");
        return File.ReadAllText(completa);
    }

    /// <summary>Sube desde el directorio de salida hasta encontrar el archivo de solución.</summary>
    private static string RaizDelRepositorio()
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorio is not null && directorio.GetFiles("*.slnx").Length == 0 && directorio.GetFiles("*.sln").Length == 0)
        {
            directorio = directorio.Parent;
        }

        return directorio?.FullName ?? throw new InvalidOperationException("No se encuentra la raíz del repositorio.");
    }
}
