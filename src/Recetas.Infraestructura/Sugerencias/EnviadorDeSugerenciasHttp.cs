using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Sugerencias;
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
        TipoDeSugerencia? tipo,
        CancellationToken cancelacion = default)
    {
        // Diccionario y no un tipo anónimo: así "tipo" se omite del todo cuando no
        // se ha elegido, en vez de viajar como null. El campo es opcional en el
        // contrato del gestor, y omitirlo es más seguro que confiar en que acepte
        // null en un entero que del otro lado puede no ser nullable.
        var peticion = new Dictionary<string, object>
        {
            ["aplicacion"] = _opciones.Aplicacion,
            ["email"] = correo.Valor,
            ["texto"] = texto
        };

        if (tipo is { } valor)
        {
            peticion["tipo"] = (int)valor;
        }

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
