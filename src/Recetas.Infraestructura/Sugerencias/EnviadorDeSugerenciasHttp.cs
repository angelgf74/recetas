using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Usuarios;

namespace Recetas.Infraestructura.Sugerencias;

/// <summary>
/// Entrega por la API HTTP del gestor de sugerencias externo
/// (<c>gestorsugerencias-api.angelgf.com.es</c>), el mismo que usan otras
/// aplicaciones de este autor.
/// </summary>
public sealed class EnviadorDeSugerenciasHttp(
    HttpClient cliente,
    IOptions<OpcionesDeSugerencias> opciones,
    ILogger<EnviadorDeSugerenciasHttp> registro) : IEnviadorDeSugerencias
{
    private readonly OpcionesDeSugerencias _opciones = opciones.Value;

    public async Task EnviarAsync(
        CorreoElectronico correo,
        string texto,
        CancellationToken cancelacion = default)
    {
        var peticion = new
        {
            aplicacion = _opciones.Aplicacion,
            email = correo.Valor,
            texto
        };

        var respuesta = await cliente.PostAsJsonAsync("api/Sugerencias", peticion, cancelacion);

        if (respuesta.IsSuccessStatusCode)
        {
            return;
        }

        var detalle = await respuesta.Content.ReadAsStringAsync(cancelacion);

        registro.LogError(
            "El gestor de sugerencias rechazó el envío. Estado {Estado}. Detalle: {Detalle}",
            (int)respuesta.StatusCode,
            detalle);

        throw new InvalidOperationException(
            $"No se pudo enviar la sugerencia (el gestor respondió {(int)respuesta.StatusCode}).");
    }
}
