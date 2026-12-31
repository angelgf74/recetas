using Bunit;
using Recetas.Contratos.Recetas;
using Recetas.Web.Pages;
using Recetas.Web.Tests.Dobles;

namespace Recetas.Web.Tests.Paginas;

/// <summary>
/// Qué acciones ofrece la ficha según de quién sea la receta y quién mire.
/// </summary>
/// <remarks>
/// Esta clase existe por un fallo concreto. En la feature 015 se implementó la
/// retirada por moderación con todos sus tests en verde <b>y sin ningún botón que
/// la invocara</b>: los tests comprobaban que el endpoint autorizaba bien, no que
/// hubiera manera de llegar a él.
/// <para>
/// Por eso se afirma sobre <b>texto visible</b> y no sobre clases CSS: lo que
/// importa es si el usuario tiene forma de hacer algo.
/// </para>
/// </remarks>
public class FichaDeRecetaTests : ContextoDeWeb
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void RecetaPropia_OfreceLasAccionesDeAutor_YNoOfreceDenunciar()
    {
        var pantalla = Pintar(Receta(esMia: true));

        // Texto visible, no `title` ni `aria-label` (050): antes eran iconos
        // solos, y había que pasar el ratón para saber qué hacía cada uno.
        var acciones = TextosDeLosControles(pantalla);

        Assert.Contains("Editar", acciones);
        Assert.Contains("Añadir foto", acciones);
        Assert.Contains("Compartir", acciones);
        Assert.Contains("Borrar", acciones);

        Assert.DoesNotContain("Denunciar esta receta", pantalla.Markup);
    }

    [Fact]
    public void RecetaAjena_OfreceDenunciar_YNoOfreceLasAccionesDeAutor()
    {
        var pantalla = Pintar(Receta(esMia: false));

        Assert.Contains("Denunciar esta receta", pantalla.Markup);

        var acciones = TextosDeLosControles(pantalla);

        Assert.DoesNotContain("Editar", acciones);
        Assert.DoesNotContain("Añadir foto", acciones);
        Assert.DoesNotContain("Compartir", acciones);
        Assert.DoesNotContain("Borrar", acciones);
    }

    [Fact]
    public void RecetaAjena_ConPermisoDeRetirada_OfreceRetirarla()
    {
        // ESTE es el test que faltaba en la 015. Sin él, el endpoint de retirada
        // pasó a producción sin que hubiera forma de invocarlo desde la interfaz.
        var pantalla = Pintar(Receta(esMia: false, puedoRetirarla: true));

        Assert.Contains("Retirar de la parte pública", pantalla.Markup);
    }

    [Fact]
    public void RecetaAjena_SinPermisoDeRetirada_NoLaOfrece()
    {
        var pantalla = Pintar(Receta(esMia: false, puedoRetirarla: false));

        Assert.DoesNotContain("Retirar de la parte pública", pantalla.Markup);
    }

    [Fact]
    public void RecetaPropia_NuncaOfreceRetirarla()
    {
        // Sobre lo propio ya están las acciones de autor: ofrecer además la
        // retirada por moderación sería confundir dos cosas distintas.
        var pantalla = Pintar(Receta(esMia: true, puedoRetirarla: true));

        Assert.DoesNotContain("Retirar de la parte pública", pantalla.Markup);
    }

    [Fact]
    public void RecetaAjena_TrasDenunciarla_DejaDeOfrecerlo()
    {
        Respuestas.Para($"recetas/{Id}/denuncias", System.Net.HttpStatusCode.NoContent);

        var pantalla = Pintar(Receta(esMia: false));

        pantalla.FindAll("button").First(b => b.TextContent.Contains("Denunciar esta receta")).Click();
        pantalla.FindAll("button").First(b => b.TextContent.Contains("Enviar denuncia")).Click();

        pantalla.WaitForAssertion(() =>
            Assert.Contains("Hemos recibido tu aviso", pantalla.Markup));

        Assert.DoesNotContain("Denunciar esta receta", pantalla.Markup);
    }

    [Fact]
    public void SinMarcar_OfreceGuardarEnFavoritos()
    {
        var pantalla = Pintar(Receta(esMia: false, esFavorita: false));

        Assert.Contains("Guardar en favoritos", pantalla.Markup);
        Assert.DoesNotContain("Quitar de favoritos", pantalla.Markup);
    }

    [Fact]
    public void Marcada_OfreceQuitarla()
    {
        var pantalla = Pintar(Receta(esMia: false, esFavorita: true));

        Assert.Contains("Quitar de favoritos", pantalla.Markup);
        Assert.DoesNotContain("Guardar en favoritos", pantalla.Markup);
    }

    [Fact]
    public void RecetaPropia_TambienSePuedeGuardar()
    {
        // La regla es "lo que puedas ver". Si el botón desapareciera sobre lo
        // propio, la interfaz tendría una excepción que la API no tiene.
        var pantalla = Pintar(Receta(esMia: true));

        Assert.Contains("Guardar en favoritos", pantalla.Markup);
    }

    [Fact]
    public void ConFotos_LaPortadaSePideMediana_YNuncaElArchivoCompleto()
    {
        // La razón de ser de la 022 sigue en pie con la portada grande (050): la
        // ficha no descarga el archivo entero —y en base64, un 33 % más— solo
        // para enseñar la receta. Para eso existe el tamaño mediano.
        var foto = Foto(1, esPortada: true);
        PrepararFotos(foto);

        var pantalla = Pintar(Receta(esMia: true, fotos: [foto]));

        pantalla.WaitForAssertion(() =>
            Assert.Contains($"recetas/{Id}/fotos/{foto.Id}/mediana", Respuestas.Peticiones));

        Assert.DoesNotContain($"recetas/{Id}/fotos/{foto.Id}", Respuestas.Peticiones);
    }

    [Fact]
    public void ConVariasFotos_LaTiraPideMiniaturas_YNuncaLosArchivosCompletos()
    {
        var primera = Foto(1, esPortada: true);
        var segunda = Foto(2);
        PrepararFotos(primera, segunda);

        var pantalla = Pintar(Receta(esMia: true, fotos: [primera, segunda]));

        pantalla.WaitForAssertion(() =>
        {
            Assert.Contains($"recetas/{Id}/fotos/{primera.Id}/miniatura", Respuestas.Peticiones);
            Assert.Contains($"recetas/{Id}/fotos/{segunda.Id}/miniatura", Respuestas.Peticiones);
        });

        Assert.DoesNotContain($"recetas/{Id}/fotos/{primera.Id}", Respuestas.Peticiones);
        Assert.DoesNotContain($"recetas/{Id}/fotos/{segunda.Id}", Respuestas.Peticiones);
    }

    /// <summary>
    /// Con una sola foto, la tira repetiría debajo lo mismo que ya se ve en
    /// grande.
    /// </summary>
    [Fact]
    public void ConUnaSolaFoto_NoHayTira_SoloLaPortada()
    {
        var foto = Foto(1, esPortada: true);
        PrepararFotos(foto);

        var pantalla = Pintar(Receta(esMia: true, fotos: [foto]));

        Assert.Single(BotonesDeVerFoto(pantalla));
        Assert.DoesNotContain($"recetas/{Id}/fotos/{foto.Id}/miniatura", Respuestas.Peticiones);
    }

    [Fact]
    public void ConFotos_OfreceAbrirlasATamanoCompleto()
    {
        var foto = Foto(1, esPortada: true);
        PrepararFotos(foto);

        var pantalla = Pintar(Receta(esMia: true, fotos: [foto]));

        // Sin este botón la foto completa sería inalcanzable: el endpoint exige
        // cabecera y no se puede enlazar.
        pantalla.Find("button[aria-label='Ver la foto 1 a tamaño completo']").Click();

        pantalla.WaitForAssertion(() => Assert.Contains("Foto 1 de 1", pantalla.Markup));
    }

    /// <summary>
    /// La portada no es siempre la primera (025): el visor tiene que abrirse en
    /// la foto que se ha pulsado, no en la que encabeza la lista.
    /// </summary>
    [Fact]
    public void LaPortada_AbreElVisorEnEsaFoto_AunqueNoSeaLaPrimera()
    {
        var primera = Foto(1);
        var segunda = Foto(2, esPortada: true);
        PrepararFotos(primera, segunda);

        var pantalla = Pintar(Receta(esMia: true, fotos: [primera, segunda]));

        pantalla.WaitForAssertion(() =>
            Assert.Contains($"recetas/{Id}/fotos/{segunda.Id}/mediana", Respuestas.Peticiones));

        // El primero de la página es la portada; los de la tira van después.
        BotonesDeVerFoto(pantalla)[0].Click();

        pantalla.WaitForAssertion(() => Assert.Contains("Foto 2 de 2", pantalla.Markup));
    }

    /// <summary>
    /// `tech-stack.md`: la ficha se ve igual de terminada sin ninguna foto. Ni
    /// portada, ni hueco donde iría, ni peticiones de imagen.
    /// </summary>
    [Fact]
    public void SinFotos_NoHayPortadaNiHuecoNiPeticionesDeImagen()
    {
        var pantalla = Pintar(Receta(esMia: true));

        Assert.Empty(BotonesDeVerFoto(pantalla));
        Assert.Empty(pantalla.FindAll("img"));
        Assert.Empty(pantalla.FindAll(".foto"));
        Assert.DoesNotContain(Respuestas.Peticiones, ruta => ruta.Contains("/fotos/"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SiempreOfreceImprimir(bool esMia)
    {
        // Disponible para cualquiera que pueda ver la receta, no solo para su
        // autor: imprimir no es una acción de autoría.
        var pantalla = Pintar(Receta(esMia));

        Assert.Contains("Imprimir", TextosDeLosControles(pantalla));
    }

    // ----------------------------------------------------------- Datos clave

    [Fact]
    public void ConTiempoYRaciones_ElBloqueDeDatosEnsenaLosTres()
    {
        var pantalla = Pintar(Receta(esMia: true, raciones: 4, minutos: 45));

        Assert.Equal(
            [("Tiempo", "45 min"), ("Raciones", "4"), ("Ingredientes", "2")],
            Datos(pantalla));
    }

    /// <summary>
    /// Tiempo y raciones son opcionales. Sin ellos no se pinta un «—»: un dato
    /// que no existe no ocupa sitio.
    /// </summary>
    [Fact]
    public void SinTiempoNiRaciones_ElBloqueSoloCuentaLosIngredientes()
    {
        var pantalla = Pintar(Receta(esMia: true));

        Assert.Equal([("Ingredientes", "2")], Datos(pantalla));
    }

    // -------------------------------------------------------------- Raciones

    [Fact]
    public void ElBotonDeMas_PideAlServidorUnaRacionMas()
    {
        Respuestas.Para($"recetas/{Id}?raciones=5", Receta(esMia: true, raciones: 4, mostradas: 5));

        var pantalla = Pintar(Receta(esMia: true, raciones: 4, mostradas: 4));

        pantalla.Find("button[aria-label='Una ración más']").Click();

        pantalla.WaitForAssertion(() =>
            Assert.Equal("5", pantalla.Find("#comensales").GetAttribute("value")));

        // El cálculo es del servidor: redondear a cantidades medibles es regla
        // de negocio y no se repite en el navegador.
        Assert.Contains($"recetas/{Id}?raciones=5", Respuestas.Peticiones);
    }

    [Fact]
    public void ElBotonDeMenos_PideAlServidorUnaRacionMenos()
    {
        Respuestas.Para($"recetas/{Id}?raciones=3", Receta(esMia: true, raciones: 4, mostradas: 3));

        var pantalla = Pintar(Receta(esMia: true, raciones: 4, mostradas: 4));

        pantalla.Find("button[aria-label='Una ración menos']").Click();

        pantalla.WaitForAssertion(() =>
            Assert.Equal("3", pantalla.Find("#comensales").GetAttribute("value")));
    }

    [Fact]
    public void ConUnaRacion_NoSePuedeBajarMas()
    {
        var pantalla = Pintar(Receta(esMia: true, raciones: 1, mostradas: 1));

        Assert.True(pantalla.Find("button[aria-label='Una ración menos']").HasAttribute("disabled"));
        Assert.False(pantalla.Find("button[aria-label='Una ración más']").HasAttribute("disabled"));
    }

    [Fact]
    public void ConCienRaciones_NoSePuedeSubirMas()
    {
        var pantalla = Pintar(Receta(esMia: true, raciones: 100, mostradas: 100));

        Assert.True(pantalla.Find("button[aria-label='Una ración más']").HasAttribute("disabled"));
    }

    [Fact]
    public void SeSigueOfreciendoEscribirElNumero()
    {
        // De 4 a 12 raciones son ocho toques y ocho peticiones; escribirlo, una.
        var pantalla = Pintar(Receta(esMia: true, raciones: 4, mostradas: 4));

        Assert.Equal("number", pantalla.Find("#comensales").GetAttribute("type"));
    }

    [Fact]
    public void SinRaciones_NoSeOfreceAjustar()
    {
        var pantalla = Pintar(Receta(esMia: true));

        Assert.Empty(pantalla.FindAll("button[aria-label='Una ración más']"));
        Assert.Empty(pantalla.FindAll("#comensales"));
    }

    // ----------------------------------------------------------- Ingredientes

    [Fact]
    public void CadaIngrediente_TieneSuCasilla_SinMarcarAlEntrar()
    {
        var pantalla = Pintar(Receta(esMia: false));

        Assert.Equal(["Patata", "Huevo"], pantalla.FindAll(".ingredientes-lista label .ingrediente-nombre")
            .Select(nombre => nombre.TextContent.Trim()));

        Assert.All(Casillas(pantalla), casilla => Assert.False(casilla.HasAttribute("checked")));
    }

    [Fact]
    public void MarcarUnIngrediente_LoDejaMarcado_YDesmarcarloLoDevuelve()
    {
        var pantalla = Pintar(Receta(esMia: false));

        Casillas(pantalla)[0].Change(true);

        Assert.True(Casillas(pantalla)[0].HasAttribute("checked"));
        Assert.False(Casillas(pantalla)[1].HasAttribute("checked"));

        Casillas(pantalla)[0].Change(false);

        Assert.False(Casillas(pantalla)[0].HasAttribute("checked"));
    }

    /// <summary>
    /// Cambiar las raciones recarga la receta entera. Si eso borrara las marcas,
    /// ajustar a mitad de cocinar haría perder la cuenta de lo ya echado.
    /// </summary>
    [Fact]
    public void LasMarcas_SobrevivenAUnCambioDeRaciones()
    {
        Respuestas.Para($"recetas/{Id}?raciones=5", Receta(esMia: true, raciones: 4, mostradas: 5));

        var pantalla = Pintar(Receta(esMia: true, raciones: 4, mostradas: 4));

        Casillas(pantalla)[1].Change(true);
        pantalla.Find("button[aria-label='Una ración más']").Click();

        pantalla.WaitForAssertion(() =>
            Assert.Equal("5", pantalla.Find("#comensales").GetAttribute("value")));

        Assert.False(Casillas(pantalla)[0].HasAttribute("checked"));
        Assert.True(Casillas(pantalla)[1].HasAttribute("checked"));
    }

    [Fact]
    public void AlAbrirOtraReceta_LasMarcasNoSeHeredan()
    {
        var otra = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Respuestas.Para($"recetas/{otra}", Receta(esMia: false) with { Id = otra, Nombre = "Gazpacho" });

        var pantalla = Pintar(Receta(esMia: false));
        Casillas(pantalla)[0].Change(true);

        pantalla.SetParametersAndRender(parametros => parametros.Add(p => p.Id, otra));
        pantalla.WaitForAssertion(() => Assert.Contains("Gazpacho", pantalla.Markup));

        Assert.All(Casillas(pantalla), casilla => Assert.False(casilla.HasAttribute("checked")));
    }

    /// <summary>
    /// Tachar es estado de la pantalla: no hay nada que guardar ni endpoint que
    /// lo reciba.
    /// </summary>
    [Fact]
    public void MarcarUnIngrediente_NoLlamaALaApi()
    {
        var pantalla = Pintar(Receta(esMia: false));
        var peticionesAntes = Respuestas.Peticiones.Count;

        Casillas(pantalla)[0].Change(true);

        Assert.Equal(peticionesAntes, Respuestas.Peticiones.Count);
    }

    // ------------------------------------------------------------------ Pasos

    [Fact]
    public void LosPasos_VanEnUnaListaNumerada()
    {
        var pantalla = Pintar(Receta(esMia: false, elaboracion: "Batir los huevos.\nFreír la patata.\nCuajar."));

        Assert.Equal(
            ["Batir los huevos.", "Freír la patata.", "Cuajar."],
            pantalla.FindAll("ol.pasos > li").Select(paso => paso.TextContent.Trim()));
    }

    [Fact]
    public void SiElAutorYaNumeroLosPasos_NoSeNumeranOtraVez()
    {
        var pantalla = Pintar(Receta(esMia: false, elaboracion: "1. Batir los huevos.\n2. Cuajar."));

        Assert.Empty(pantalla.FindAll("ol.pasos"));
        Assert.Contains("1. Batir los huevos.", pantalla.Markup);
        Assert.Contains("2. Cuajar.", pantalla.Markup);
    }

    // ------------------------------------------------------------- Auxiliares

    private IRenderedComponent<FichaDeReceta> Pintar(RespuestaDeReceta receta)
    {
        Respuestas.Para($"recetas/{receta.Id}", receta);

        var pantalla = RenderComponent<FichaDeReceta>(parametros => parametros
            .Add(p => p.Id, receta.Id));

        // La ficha carga la receta al iniciarse; sin esperar, se afirmaría sobre
        // el "Cargando…".
        pantalla.WaitForAssertion(() => Assert.Contains(receta.Nombre, pantalla.Markup));

        return pantalla;
    }

    private static FotoRespuesta Foto(int numero, bool esPortada = false) =>
        new(Guid.Parse($"aaaaaaaa-0000-0000-0000-{numero:D12}"), "Jpeg", 3_000_000, esPortada);

    /// <summary>
    /// Deja servibles los tres tamaños de cada foto. Se preparan todos a
    /// propósito: lo que se afirma es cuál pide la ficha, y si el completo no
    /// estuviera preparado el test fallaría por la ruta que falta y no por la
    /// aserción.
    /// </summary>
    private void PrepararFotos(params FotoRespuesta[] fotos)
    {
        foreach (var foto in fotos)
        {
            Respuestas.Para($"recetas/{Id}/fotos/{foto.Id}", System.Net.HttpStatusCode.OK);
            Respuestas.Para($"recetas/{Id}/fotos/{foto.Id}/mediana", System.Net.HttpStatusCode.OK);
            Respuestas.Para($"recetas/{Id}/fotos/{foto.Id}/miniatura", System.Net.HttpStatusCode.OK);
        }
    }

    private static IReadOnlyList<AngleSharp.Dom.IElement> BotonesDeVerFoto(IRenderedComponent<FichaDeReceta> pantalla) =>
        pantalla.FindAll("button")
            .Where(boton => boton.GetAttribute("aria-label")?.StartsWith("Ver la foto") == true)
            .ToList();

    /// <summary>
    /// Lo que se lee en cada botón, enlace o etiqueta-botón de la ficha. Texto
    /// visible: ni `title` ni `aria-label` cuentan.
    /// </summary>
    private static List<string> TextosDeLosControles(IRenderedComponent<FichaDeReceta> pantalla) =>
        pantalla.FindAll("article button, article a, article label.boton-accion")
            .Select(control => control.TextContent.Trim())
            .Where(texto => texto.Length > 0)
            .ToList();

    private static List<(string Dato, string Valor)> Datos(IRenderedComponent<FichaDeReceta> pantalla) =>
        pantalla.FindAll("dl.datos-de-receta > div")
            .Select(dato => (
                dato.QuerySelector("dt")!.TextContent.Trim(),
                dato.QuerySelector("dd")!.TextContent.Trim()))
            .ToList();

    private static IReadOnlyList<AngleSharp.Dom.IElement> Casillas(IRenderedComponent<FichaDeReceta> pantalla) =>
        // Materializada: el indexador de la colección viva de bUnit falla con
        // la versión de AngleSharp que arrastra el proyecto.
        pantalla.FindAll(".ingredientes-lista input[type='checkbox']").ToList();

    private static RespuestaDeReceta Receta(
        bool esMia,
        bool puedoRetirarla = false,
        bool esFavorita = false,
        IReadOnlyCollection<FotoRespuesta>? fotos = null,
        int? raciones = null,
        int? mostradas = null,
        int? minutos = null,
        string elaboracion = "Batir, freír, cuajar.") =>
        new(
            Id,
            "Tortilla de patatas",
            "PlatoPrincipal",
            elaboracion,
            esMia || !puedoRetirarla ? "Privada" : "Publica",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            [
                new LineaDeIngredienteRespuesta("Patata", 500m, "Gramo"),
                new LineaDeIngredienteRespuesta("Huevo", 4m, "Unidad")
            ],
            fotos ?? [],
            esMia,
            Raciones: raciones,
            RacionesMostradas: mostradas,
            PuedoRetirarla: puedoRetirarla,
            EsFavorita: esFavorita,
            TiempoDePreparacion: minutos);
}
