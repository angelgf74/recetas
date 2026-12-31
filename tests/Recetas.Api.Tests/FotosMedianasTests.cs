using System.Net;
using System.Net.Http.Json;
using Recetas.Contratos.Recetas;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;

namespace Recetas.Api.Tests;

/// <summary>
/// Foto mediana (050) contra PostgreSQL y disco reales: tamaño, visibilidad
/// heredada, generación perezosa y borrado junto al original.
/// </summary>
[Trait("Categoria", "Integracion")]
public class FotosMedianasTests(ApiConPostgresFixture api) : IClassFixture<ApiConPostgresFixture>
{
    private const string Contrasena = "una-contrasena-larga";

    [Fact]
    public async Task Subir_DejaEnDiscoLaMedianaJuntoAlOriginal()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId);

        Assert.True(File.Exists(Original(foto.Id)));
        Assert.True(File.Exists(Mediana(foto.Id)));
    }

    [Fact]
    public async Task Descargar_DevuelveLaFotoReducidaA960DeAncho()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId, ImagenDePrueba.Jpeg(2400, 1800));

        var respuesta = await cliente.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("image/jpeg", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", respuesta.Headers.CacheControl?.ToString());

        using var mediana = SixLabors.ImageSharp.Image.Load(
            await respuesta.Content.ReadAsByteArrayAsync());

        Assert.Equal(960, mediana.Width);
        Assert.Equal(720, mediana.Height);
    }

    /// <summary>
    /// Una foto ya más estrecha que 960 px no se amplía: pesaría más y se vería
    /// peor.
    /// </summary>
    [Fact]
    public async Task Descargar_UnaFotoEstrecha_NoLaAmplia()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId, ImagenDePrueba.Jpeg(640, 480));

        var respuesta = await cliente.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        using var mediana = SixLabors.ImageSharp.Image.Load(
            await respuesta.Content.ReadAsByteArrayAsync());

        Assert.Equal(640, mediana.Width);
    }

    [Fact]
    public async Task SinToken_Responde401()
    {
        var respuesta = await api.CreateClient()
            .GetAsync($"/recetas/{Guid.NewGuid()}/fotos/{Guid.NewGuid()}/mediana");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task DeUnaFotoQueNoExiste_Responde404()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);

        var respuesta = await cliente.GetAsync($"/recetas/{recetaId}/fotos/{Guid.NewGuid()}/mediana");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    /// <summary>
    /// La puerta que la generación perezosa no puede abrir: pedir la mediana de
    /// una receta privada ajena responde `404` <b>y no deja el archivo en disco</b>.
    /// Se borra antes a mano para que solo pueda aparecer si alguien la genera.
    /// </summary>
    [Fact]
    public async Task DeRecetaPrivadaAjena_Responde404YNoLaGenera()
    {
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();

        var recetaId = await CrearRecetaAsync(ana);
        var foto = await SubirFotoAsync(ana, recetaId);
        File.Delete(Mediana(foto.Id));

        var respuesta = await bruno.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.False(File.Exists(Mediana(foto.Id)), "Se ha generado la mediana de una foto privada ajena.");

        // Y para su dueña funciona: sin esto, el 404 podría venir de que la
        // mediana no existiera en absoluto.
        Assert.Equal(HttpStatusCode.OK,
            (await ana.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana")).StatusCode);
    }

    [Fact]
    public async Task DeRecetaPublicadaAjena_SeSirve()
    {
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();

        var recetaId = await CrearRecetaAsync(ana);
        var foto = await SubirFotoAsync(ana, recetaId);

        Assert.Equal(HttpStatusCode.NoContent,
            (await ana.PostAsync($"/recetas/{recetaId}/publicacion", null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await bruno.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana")).StatusCode);
    }

    /// <summary>
    /// El caso de todas las fotos anteriores a la 050: original y miniatura en
    /// disco, sin mediana.
    /// </summary>
    [Fact]
    public async Task SinMedianaEnDisco_LaGeneraAlPedirla()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId);

        File.Delete(Mediana(foto.Id));

        var respuesta = await cliente.GetAsync($"/recetas/{recetaId}/fotos/{foto.Id}/mediana");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(File.Exists(Mediana(foto.Id)), "La mediana no se ha guardado al generarla.");
    }

    [Fact]
    public async Task BorrarLaFoto_SeLlevaLaMediana()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId);
        Assert.True(File.Exists(Mediana(foto.Id)));

        Assert.Equal(HttpStatusCode.NoContent,
            (await cliente.DeleteAsync($"/recetas/{recetaId}/fotos/{foto.Id}")).StatusCode);

        Assert.False(File.Exists(Mediana(foto.Id)), "La mediana ha sobrevivido a su foto.");
    }

    [Fact]
    public async Task BorrarLaReceta_NoDejaMedianasHuerfanas()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId);
        Assert.True(File.Exists(Mediana(foto.Id)));

        await cliente.DeleteAsync($"/recetas/{recetaId}");

        Assert.False(File.Exists(Mediana(foto.Id)));
    }

    /// <summary>
    /// Darse de baja se lleva los archivos (016): la mediana es uno más, y
    /// dejarla sería conservar una foto de quien pidió que no quedara nada.
    /// </summary>
    [Fact]
    public async Task BorrarLaCuenta_NoDejaMedianasHuerfanas()
    {
        var cliente = await ClienteAutenticadoAsync();
        var recetaId = await CrearRecetaAsync(cliente);
        var foto = await SubirFotoAsync(cliente, recetaId);
        Assert.True(File.Exists(Mediana(foto.Id)));

        var peticion = new HttpRequestMessage(HttpMethod.Delete, "/yo")
        {
            Content = JsonContent.Create(new { Contrasena })
        };

        var respuesta = await cliente.SendAsync(peticion);

        Assert.True(respuesta.IsSuccessStatusCode, $"DELETE /yo respondió {(int)respuesta.StatusCode}.");
        Assert.False(File.Exists(Mediana(foto.Id)));
    }

    // ------------------------------------------------------------ Utilidades

    private string Original(Guid fotoId) => Path.Combine(api.DirectorioDeFotos, $"{fotoId:N}.jpg");

    private string Mediana(Guid fotoId) => Path.Combine(api.DirectorioDeFotos, $"{fotoId:N}-med.jpg");

    private static async Task<FotoRespuesta> SubirFotoAsync(
        HttpClient cliente,
        Guid recetaId,
        byte[]? bytes = null)
    {
        var respuesta = await cliente.PostAsync(
            $"/recetas/{recetaId}/fotos",
            new ByteArrayContent(bytes ?? ImagenDePrueba.Jpeg()));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var foto = await respuesta.Content.ReadFromJsonAsync<FotoRespuesta>();
        Assert.NotNull(foto);

        return foto;
    }

    private static async Task<Guid> CrearRecetaAsync(HttpClient cliente, string nombre = "Tortilla")
    {
        var respuesta = await cliente.PostAsJsonAsync("/recetas", new PeticionDeReceta
        {
            Nombre = nombre,
            TipoDePlato = "PlatoPrincipal",
            Elaboracion = "Batir, freír, cuajar.",
            Ingredientes = [new LineaDeIngredientePeticion("Patata", 500m, "Gramo")]
        });

        var receta = await respuesta.Content.ReadFromJsonAsync<RespuestaDeReceta>();
        return receta!.Id;
    }

    private async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"mediana-{Guid.NewGuid():N}@ejemplo.com";

        await cliente.PostAsJsonAsync("/registro/solicitudes",
            new PeticionDeSolicitudDeRegistro { Correo = correo });

        await cliente.PostAsJsonAsync("/registro/completar", new PeticionDeCompletarRegistro
        {
            Token = api.Correo.TokenEnviadoA(correo),
            Contrasena = Contrasena
        });

        var sesion = await cliente.PostAsJsonAsync("/sesiones",
            new PeticionDeInicioDeSesion { Correo = correo, Contrasena = Contrasena });

        Assert.True(
            sesion.StatusCode == HttpStatusCode.OK,
            $"No se pudo preparar el usuario de prueba: /sesiones respondió {(int)sesion.StatusCode}.");

        var acceso = await sesion.Content.ReadFromJsonAsync<RespuestaDeInicioDeSesion>();
        cliente.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", acceso!.Token);

        return cliente;
    }
}
