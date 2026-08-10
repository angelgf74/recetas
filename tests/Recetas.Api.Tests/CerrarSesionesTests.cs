using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Recetas.Contratos.Contrasenas;
using Recetas.Contratos.Cuentas;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;

namespace Recetas.Api.Tests;

/// <summary>
/// Cambiar/restablecer la contraseña y el botón manual cierran las sesiones
/// abiertas (035): un JWT emitido antes deja de valer en la siguiente petición.
/// </summary>
[Trait("Categoria", "Integracion")]
public class CerrarSesionesTests(ApiConPostgresFixture api) : IClassFixture<ApiConPostgresFixture>
{
    private const string ContrasenaActual = "una-contrasena-larga";
    private const string ContrasenaNueva = "otra-contrasena-larga-y-distinta";

    /// <summary>Misma clave que fija <see cref="ApiConPostgresFixture.ConfigureWebHost"/>.</summary>
    private const string ClaveDeFirmaDePruebas = "clave-de-pruebas-suficientemente-larga-para-hmac-sha256";

    [Fact]
    public async Task CambiarContrasena_InvalidaElTokenAnterior()
    {
        var (cliente, _) = await CuentaAsync();

        await cliente.PutAsJsonAsync("/yo/contrasena", new PeticionDeCambioDeContrasena
        {
            ContrasenaActual = ContrasenaActual,
            ContrasenaNueva = ContrasenaNueva
        });

        var respuesta = await cliente.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task DespuesDeCambiar_UnTokenNuevoSigueValiendo()
    {
        var (cliente, correo) = await CuentaAsync();

        await cliente.PutAsJsonAsync("/yo/contrasena", new PeticionDeCambioDeContrasena
        {
            ContrasenaActual = ContrasenaActual,
            ContrasenaNueva = ContrasenaNueva
        });

        var sesion = await api.CreateClient().PostAsJsonAsync("/sesiones",
            new PeticionDeInicioDeSesion { Correo = correo, Contrasena = ContrasenaNueva });
        var acceso = await sesion.Content.ReadFromJsonAsync<RespuestaDeInicioDeSesion>();
        Assert.NotNull(acceso);

        using var nuevoCliente = api.CreateClient();
        nuevoCliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", acceso.Token);

        var respuesta = await nuevoCliente.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task RestablecerContrasena_InvalidaElTokenAnterior()
    {
        var (cliente, correo) = await CuentaAsync();

        await api.CreateClient().PostAsJsonAsync("/contrasena/solicitudes",
            new PeticionDeSolicitudDeContrasena { Correo = correo });

        await api.CreateClient().PostAsJsonAsync("/contrasena/restablecer", new PeticionDeRestablecerContrasena
        {
            Token = api.Correo.TokenDeContrasenaEnviadoA(correo),
            Contrasena = ContrasenaNueva
        });

        var respuesta = await cliente.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task CerrarTodasLasSesiones_InvalidaElPropioToken()
    {
        var (cliente, _) = await CuentaAsync();

        var respuestaDeCierre = await cliente.PostAsync("/yo/sesiones/cerrar", null);
        Assert.Equal(HttpStatusCode.NoContent, respuestaDeCierre.StatusCode);

        var respuesta = await cliente.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task CerrarTodasLasSesiones_SinSesion_DevuelveNoAutorizado()
    {
        var anonimo = api.CreateClient();

        var respuesta = await anonimo.PostAsync("/yo/sesiones/cerrar", null);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task UsuarioBorrado_NoPuedeSeguirUsandoSuToken()
    {
        var (cliente, _) = await CuentaAsync();

        var borrado = await cliente.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/yo")
        {
            Content = JsonContent.Create(new PeticionDeBaja { Contrasena = ContrasenaActual })
        });
        Assert.Equal(HttpStatusCode.NoContent, borrado.StatusCode);

        var respuesta = await cliente.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    /// <summary>
    /// Un JWT emitido antes de desplegar esta feature no lleva el claim nuevo.
    /// Falla cerrado, no se trata como válido por omisión (spec.md, "Efecto del
    /// despliegue").
    /// </summary>
    [Fact]
    public async Task UnTokenSinLaVersionDeCredenciales_NoVale()
    {
        var (cliente, _) = await CuentaAsync();

        var identidad = await cliente.GetFromJsonAsync<RespuestaDeIdentidad>("/yo");
        Assert.NotNull(identidad);

        var tokenAntiguo = CrearTokenSinVersionDeCredenciales(identidad.Id, identidad.Correo);

        using var clienteAntiguo = api.CreateClient();
        clienteAntiguo.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAntiguo);

        var respuesta = await clienteAntiguo.GetAsync("/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    private static string CrearTokenSinVersionDeCredenciales(Guid usuarioId, string correo)
    {
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ClaveDeFirmaDePruebas));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = "recetas",
            Audience = "recetas",
            Expires = DateTime.UtcNow.AddDays(7),
            Subject = new System.Security.Claims.ClaimsIdentity(
            [
                new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new System.Security.Claims.Claim(JwtRegisteredClaimNames.Email, correo)
                // Deliberadamente sin el claim de versión de credenciales: así era
                // un JWT emitido antes de la 035.
            ]),
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    // ------------------------------------------------------------- Auxiliares

    private async Task<(HttpClient Cliente, string Correo)> CuentaAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"cerrar-sesiones-{Guid.NewGuid():N}@ejemplo.com";

        await cliente.PostAsJsonAsync("/registro/solicitudes",
            new PeticionDeSolicitudDeRegistro { Correo = correo });

        await cliente.PostAsJsonAsync("/registro/completar", new PeticionDeCompletarRegistro
        {
            Token = api.Correo.TokenEnviadoA(correo),
            Contrasena = ContrasenaActual
        });

        var sesion = await cliente.PostAsJsonAsync("/sesiones",
            new PeticionDeInicioDeSesion { Correo = correo, Contrasena = ContrasenaActual });

        var acceso = await sesion.Content.ReadFromJsonAsync<RespuestaDeInicioDeSesion>();
        Assert.NotNull(acceso);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", acceso.Token);

        return (cliente, correo);
    }
}
