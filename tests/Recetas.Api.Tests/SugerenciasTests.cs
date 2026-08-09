using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;
using Recetas.Contratos.Sugerencias;

namespace Recetas.Api.Tests;

/// <summary>
/// Enviar una sugerencia (032): quién puede, qué le llega al gestor externo y qué
/// pasa cuando ese gestor falla.
/// </summary>
[Trait("Categoria", "Integracion")]
public class SugerenciasTests(ApiConPostgresFixture api) : IClassFixture<ApiConPostgresFixture>
{
    private const string Contrasena = "una-contrasena-larga";

    [Fact]
    public async Task SinSesion_Responde401()
    {
        var respuesta = await api.CreateClient().PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = "Una idea." });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task TextoVacio_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await cliente.PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = "" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task TextoDemasiadoLargo_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();
        var textoLargo = new string('a', PeticionDeSugerencia.LongitudMaxima + 1);

        var respuesta = await cliente.PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = textoLargo });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Correcto_Responde204YLlegaConElCorreoDeLaCuenta()
    {
        var (cliente, correo) = await CuentaAsync();

        var respuesta = await cliente.PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = "Sería genial poder ordenar el recetario." });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);

        var enviada = api.Sugerencias.Enviadas.Last(envio => envio.Correo == correo);
        Assert.Equal("Sería genial poder ordenar el recetario.", enviada.Texto);
    }

    [Fact]
    public async Task ElCorreoLoDecideElServidor_NoElCuerpoDeLaPeticion()
    {
        // La petición no tiene ningún campo de correo: PeticionDeSugerencia solo
        // lleva el texto. Este test deja constancia de esa decisión, no de un
        // ataque real: no hay forma de mandar un correo distinto al de la cuenta.
        var (cliente, correo) = await CuentaAsync();

        await cliente.PostAsJsonAsync("/sugerencias", new PeticionDeSugerencia { Texto = "Otra idea." });

        Assert.Contains(api.Sugerencias.Enviadas, envio => envio.Correo == correo);
    }

    [Fact]
    public async Task ConTipo_LoTraduceYLoManda()
    {
        var (cliente, correo) = await CuentaAsync();

        var respuesta = await cliente.PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = "Un tipo de plato nuevo.", Tipo = "NuevaFuncionalidad" });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);

        var enviada = api.Sugerencias.Enviadas.Last(envio => envio.Correo == correo);
        Assert.Equal(Recetas.Dominio.Sugerencias.TipoDeSugerencia.NuevaFuncionalidad, enviada.Tipo);
    }

    [Fact]
    public async Task SinTipo_LoManda_Null()
    {
        var (cliente, correo) = await CuentaAsync();

        await cliente.PostAsJsonAsync("/sugerencias", new PeticionDeSugerencia { Texto = "Sin clasificar." });

        var enviada = api.Sugerencias.Enviadas.Last(envio => envio.Correo == correo);
        Assert.Null(enviada.Tipo);
    }

    [Fact]
    public async Task TipoInexistente_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await cliente.PostAsJsonAsync(
            "/sugerencias", new PeticionDeSugerencia { Texto = "Algo.", Tipo = "NoExiste" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task FalloDelGestorExterno_Responde502YNoOculta400()
    {
        var cliente = await ClienteAutenticadoAsync();
        api.Sugerencias.FallarConMensaje = "el gestor de pruebas está caído";

        try
        {
            var respuesta = await cliente.PostAsJsonAsync(
                "/sugerencias", new PeticionDeSugerencia { Texto = "Esta no debería llegar nunca." });

            Assert.Equal(HttpStatusCode.BadGateway, respuesta.StatusCode);

            var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaDeError>();
            Assert.False(string.IsNullOrWhiteSpace(cuerpo?.Mensaje));
        }
        finally
        {
            // El espía es compartido por todo el fixture: dejarlo fallando
            // rompería cualquier test que se ejecute después.
            api.Sugerencias.FallarConMensaje = null;
        }
    }

    // ------------------------------------------------------------- Utilidades

    private async Task<HttpClient> ClienteAutenticadoAsync() => (await CuentaAsync()).Cliente;

    private async Task<(HttpClient Cliente, string Correo)> CuentaAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"sugiere-{Guid.NewGuid():N}@ejemplo.com";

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

        return (cliente, correo);
    }
}
