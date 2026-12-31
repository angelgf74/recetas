using System.Net;
using Bunit;
using Recetas.Web.Componentes;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Componentes;

/// <summary>
/// El hueco de la foto en las tarjetas de un listado (051).
/// </summary>
/// <remarks>
/// En un listado la foto es adorno: si no hay o no llega, quien mira no puede
/// hacer nada distinto en un caso que en otro. Lo que se vigila es que una
/// descarga fallida no deje un rectángulo en blanco, que parece un fallo de la
/// página, y que ese repliegue no se cuele en la ficha, donde sí hay que decir
/// que la foto no ha cargado.
/// </remarks>
public class PortadaDeRecetaTests : ContextoDeWeb
{
    private static readonly Guid Receta = Guid.NewGuid();
    private static readonly Guid Foto = Guid.NewGuid();

    [Fact]
    public void SiLaFotoNoSePuedeDescargar_PintaLoMismoQueUnaRecetaSinFoto()
    {
        Respuestas.Para($"recetas/{Receta}/fotos/{Foto}/miniatura", HttpStatusCode.NotFound);

        var sinFoto = RenderComponent<PortadaDeReceta>(parametros => parametros
            .Add(p => p.RecetaId, Receta));

        var conFotoRota = RenderComponent<PortadaDeReceta>(parametros => parametros
            .Add(p => p.RecetaId, Receta)
            .Add(p => p.FotoId, Foto));

        conFotoRota.WaitForAssertion(() => conFotoRota.MarkupMatches(sinFoto.Markup));
    }

    /// <summary>
    /// La tira de miniaturas de la ficha usa <see cref="FotoDeReceta"/> a
    /// secas. Allí un icono de «sin foto» mentiría: la foto existe.
    /// </summary>
    [Fact]
    public void FueraDeUnListado_UnaMiniaturaQueFalla_LoSigueDiciendo()
    {
        Respuestas.Para($"recetas/{Receta}/fotos/{Foto}/miniatura", HttpStatusCode.NotFound);

        var foto = RenderComponent<FotoDeReceta>(parametros => parametros
            .Add(p => p.RecetaId, Receta)
            .Add(p => p.FotoId, Foto)
            .Add(p => p.Tamano, TamanoDeFoto.Miniatura));

        foto.WaitForAssertion(() => Assert.Equal(
            "La foto no se ha podido cargar",
            foto.Find("[role=img]").GetAttribute("aria-label")));
    }
}
