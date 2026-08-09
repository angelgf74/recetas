using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Recetas.Aplicacion.Sugerencias;
using Recetas.Contratos.Sesiones;
using Recetas.Contratos.Sugerencias;
using Recetas.Dominio.Sugerencias;

namespace Recetas.Api.Endpoints;

/// <summary>
/// Enviar una sugerencia al gestor de sugerencias externo (032).
/// </summary>
public static class SugerenciasEndpoints
{
    public static void MapearEndpointsDeSugerencias(this IEndpointRouteBuilder rutas)
    {
        rutas.MapPost("/sugerencias", EnviarAsync)
            .RequireAuthorization()
            .RequireRateLimiting(LimitesDePeticiones.Sugerencia)
            .WithTags("Sugerencias");
    }

    private static async Task<IResult> EnviarAsync(
        [FromBody] PeticionDeSugerencia peticion,
        ClaimsPrincipal usuario,
        EnviarSugerencia casoDeUso,
        CancellationToken cancelacion)
    {
        if (!usuario.TryObtenerId(out var usuarioId))
        {
            return Results.Unauthorized();
        }

        // Minimal API no valida las anotaciones de PeticionDeSugerencia por su
        // cuenta —aquí no hay, a diferencia de una receta, ninguna entidad de
        // dominio detrás que lo haga por sí sola al construirse—, así que se
        // comprueba a mano, antes de gastar una llamada al gestor externo.
        if (string.IsNullOrWhiteSpace(peticion.Texto))
        {
            return Results.BadRequest(new RespuestaDeError("Escribe la sugerencia antes de enviarla."));
        }

        if (peticion.Texto.Length > PeticionDeSugerencia.LongitudMaxima)
        {
            return Results.BadRequest(new RespuestaDeError(
                $"La sugerencia no puede pasar de {PeticionDeSugerencia.LongitudMaxima} caracteres."));
        }

        TipoDeSugerencia? tipo = null;

        if (!string.IsNullOrWhiteSpace(peticion.Tipo))
        {
            if (!Enum.TryParse<TipoDeSugerencia>(peticion.Tipo, ignoreCase: true, out var valor)
                || !Enum.IsDefined(valor))
            {
                return Results.BadRequest(new RespuestaDeError("Ese tipo de sugerencia no existe."));
            }

            tipo = valor;
        }

        var resultado = await casoDeUso.EjecutarAsync(usuarioId, peticion.Texto, tipo, cancelacion);

        return resultado switch
        {
            ResultadoDeSugerencia.Correcto => Results.NoContent(),

            // 502: quien ha fallado es el gestor de sugerencias, un servicio del
            // que depende este endpoint, no el propio servidor de Recetas.
            _ => Results.Json(
                new RespuestaDeError(
                    "No se ha podido enviar la sugerencia. Inténtalo de nuevo en unos minutos."),
                statusCode: StatusCodes.Status502BadGateway)
        };
    }
}
