using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Recetas.Contratos.Recetas;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;
using Recetas.Dominio.Puertos;

namespace Recetas.Api.Tests;

/// <summary>
/// Motor de OCR de pruebas: devuelve el texto que se le ponga, sin cargar
/// ningún modelo de verdad. Ningún test de esta clase debe pagar el coste de
/// PaddleOCR real.
/// </summary>
public sealed class ReconocedorDeTextoEspia : IReconocedorDeTextoEnImagen
{
    public string? Texto { get; set; }

    public Task<string?> ReconocerAsync(byte[] imagen, CancellationToken cancelacion = default) =>
        Task.FromResult(Texto);
}

public sealed class ApiConReconocedorEspiaFixture : ApiConPostgresFixture
{
    public ReconocedorDeTextoEspia Reconocedor { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder constructor)
    {
        base.ConfigureWebHost(constructor);

        constructor.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IReconocedorDeTextoEnImagen>();
            servicios.AddSingleton<IReconocedorDeTextoEnImagen>(Reconocedor);
        });
    }
}

[Trait("Categoria", "Integracion")]
public class ImportacionDeFotoTests(ApiConReconocedorEspiaFixture api)
    : IClassFixture<ApiConReconocedorEspiaFixture>
{
    private const string Contrasena = "una-contrasena-larga";

    private const string TextoConReceta =
        """
        Fabada asturiana
        Ingredientes
        500 g de fabes
        2 chorizos
        Elaboración
        Cocer todo a fuego lento.
        """;

    [Fact]
    public async Task ConUnaFotoLegible_DevuelveElBorrador()
    {
        var cliente = await ClienteAutenticadoAsync();
        api.Reconocedor.Texto = TextoConReceta;

        var respuesta = await ImportarAsync(cliente, ImagenDePrueba.Jpeg());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var borrador = await respuesta.Content.ReadFromJsonAsync<RespuestaDeImportacion>();
        Assert.NotNull(borrador);
        Assert.Equal("Fabada asturiana", borrador.Nombre);
        Assert.Equal(2, borrador.Ingredientes.Count);
        Assert.Null(borrador.Origen);
    }

    /// <summary>Mismo criterio central que importar por URL (011): es un borrador, no una receta.</summary>
    [Fact]
    public async Task Importar_NoCreaNingunaReceta()
    {
        var cliente = await ClienteAutenticadoAsync();
        api.Reconocedor.Texto = TextoConReceta;

        var antes = await cliente.GetFromJsonAsync<List<ResumenDeReceta>>("/recetas");

        await ImportarAsync(cliente, ImagenDePrueba.Jpeg());

        var despues = await cliente.GetFromJsonAsync<List<ResumenDeReceta>>("/recetas");

        Assert.Equal(antes!.Count, despues!.Count);
    }

    [Fact]
    public async Task UnArchivoQueNoEsUnaImagen_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await ImportarAsync(cliente, "esto no es una imagen"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    /// <summary>
    /// El motor reconoce algo, pero no queda ninguna línea aprovechable: distinto
    /// de que el motor falle del todo (<see cref="UnaFotoQueElMotorNoPuedeLeer_Responde502"/>).
    /// </summary>
    [Fact]
    public async Task UnaFotoSinTextoReconocible_Responde422()
    {
        var cliente = await ClienteAutenticadoAsync();
        api.Reconocedor.Texto = "   ";

        var respuesta = await ImportarAsync(cliente, ImagenDePrueba.Jpeg());

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
    }

    [Fact]
    public async Task UnaFotoQueElMotorNoPuedeLeer_Responde502()
    {
        var cliente = await ClienteAutenticadoAsync();
        api.Reconocedor.Texto = null;

        var respuesta = await ImportarAsync(cliente, ImagenDePrueba.Jpeg());

        Assert.Equal(HttpStatusCode.BadGateway, respuesta.StatusCode);
    }

    [Fact]
    public async Task SinToken_Responde401()
    {
        var respuesta = await ImportarAsync(api.CreateClient(), ImagenDePrueba.Jpeg());

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // ------------------------------------------------------------ Utilidades

    private static Task<HttpResponseMessage> ImportarAsync(HttpClient cliente, byte[] contenido) =>
        cliente.PostAsync("/recetas/importaciones/foto", new ByteArrayContent(contenido));

    private async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"importar-foto-{Guid.NewGuid():N}@ejemplo.com";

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
