using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Recetas.Contratos.Recetas;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;

namespace Recetas.Api.Tests;

/// <summary>
/// Crear/editar con tiempo de preparación (039), y que la ficha lo devuelva.
/// El filtro de búsqueda por tiempo vive en <see cref="BusquedaTests"/>, junto
/// al resto de criterios.
/// </summary>
[Trait("Categoria", "Integracion")]
public class TiempoDePreparacionTests(ApiConPostgresFixture api) : IClassFixture<ApiConPostgresFixture>
{
    private const string Contrasena = "una-contrasena-larga";

    private static PeticionDeReceta Peticion(int? tiempoDePreparacion) => new()
    {
        Nombre = "Tortitas",
        TipoDePlato = "Postre",
        Elaboracion = "Mezclar y cuajar.",
        Ingredientes = [new LineaDeIngredientePeticion("Harina", 300m, "Gramo")],
        TiempoDePreparacion = tiempoDePreparacion
    };

    [Fact]
    public async Task Crear_ConTiempoValido_LoGuardaYLaFichaLoDevuelve()
    {
        var cliente = await ClienteAutenticadoAsync();

        var creacion = await cliente.PostAsJsonAsync("/recetas", Peticion(30));
        Assert.Equal(HttpStatusCode.Created, creacion.StatusCode);

        var creada = await creacion.Content.ReadFromJsonAsync<RespuestaDeReceta>();
        Assert.Equal(30, creada!.TiempoDePreparacion);

        var leida = await cliente.GetFromJsonAsync<RespuestaDeReceta>($"/recetas/{creada.Id}");
        Assert.Equal(30, leida!.TiempoDePreparacion);
    }

    [Fact]
    public async Task Crear_SinTiempo_QuedaNulo()
    {
        var cliente = await ClienteAutenticadoAsync();

        var creacion = await cliente.PostAsJsonAsync("/recetas", Peticion(null));
        var creada = await creacion.Content.ReadFromJsonAsync<RespuestaDeReceta>();

        Assert.Null(creada!.TiempoDePreparacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(601)]
    public async Task Crear_FueraDeRango_Responde400(int minutos)
    {
        var cliente = await ClienteAutenticadoAsync();

        var creacion = await cliente.PostAsJsonAsync("/recetas", Peticion(minutos));

        Assert.Equal(HttpStatusCode.BadRequest, creacion.StatusCode);
    }

    [Fact]
    public async Task Editar_PuedeCambiarloOQuitarlo()
    {
        var cliente = await ClienteAutenticadoAsync();
        var creacion = await cliente.PostAsJsonAsync("/recetas", Peticion(30));
        var creada = await creacion.Content.ReadFromJsonAsync<RespuestaDeReceta>();

        await cliente.PutAsJsonAsync($"/recetas/{creada!.Id}", Peticion(45));
        var trasCambiar = await cliente.GetFromJsonAsync<RespuestaDeReceta>($"/recetas/{creada.Id}");
        Assert.Equal(45, trasCambiar!.TiempoDePreparacion);

        await cliente.PutAsJsonAsync($"/recetas/{creada.Id}", Peticion(null));
        var trasQuitarlo = await cliente.GetFromJsonAsync<RespuestaDeReceta>($"/recetas/{creada.Id}");
        Assert.Null(trasQuitarlo!.TiempoDePreparacion);
    }

    [Fact]
    public async Task ElRecetario_TambienLoTrae()
    {
        var cliente = await ClienteAutenticadoAsync();
        await cliente.PostAsJsonAsync("/recetas", Peticion(20));

        var recetario = await cliente.GetFromJsonAsync<List<ResumenDeReceta>>("/recetas");

        Assert.Contains(recetario!, r => r.TiempoDePreparacion == 20);
    }

    // ------------------------------------------------------------- Utilidades

    private async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"tiempo-{Guid.NewGuid():N}@ejemplo.com";

        await cliente.PostAsJsonAsync("/registro/solicitudes",
            new PeticionDeSolicitudDeRegistro { Correo = correo });

        await cliente.PostAsJsonAsync("/registro/completar", new PeticionDeCompletarRegistro
        {
            Token = api.Correo.TokenEnviadoA(correo),
            Contrasena = Contrasena
        });

        var sesion = await cliente.PostAsJsonAsync("/sesiones",
            new PeticionDeInicioDeSesion { Correo = correo, Contrasena = Contrasena });

        var acceso = await sesion.Content.ReadFromJsonAsync<RespuestaDeInicioDeSesion>();
        Assert.NotNull(acceso);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", acceso.Token);

        return cliente;
    }
}
