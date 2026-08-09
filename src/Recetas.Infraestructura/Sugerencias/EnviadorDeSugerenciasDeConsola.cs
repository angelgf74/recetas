using Microsoft.Extensions.Logging;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Sugerencias;
using Recetas.Dominio.Usuarios;

namespace Recetas.Infraestructura.Sugerencias;

/// <summary>
/// Enviador para desarrollo y pruebas: escribe la sugerencia en el log en vez de
/// mandarla. Es el registrado por defecto, mismo criterio que
/// <c>EnviadorDeCorreoDeConsola</c>.
/// </summary>
public sealed class EnviadorDeSugerenciasDeConsola(ILogger<EnviadorDeSugerenciasDeConsola> registro)
    : IEnviadorDeSugerencias
{
    public Task EnviarAsync(
        CorreoElectronico correo,
        string texto,
        TipoDeSugerencia? tipo,
        CancellationToken cancelacion = default)
    {
        registro.LogInformation(
            "[SUGERENCIA SIMULADA] De {Correo} ({Tipo}): {Texto}",
            correo.Valor,
            tipo?.ToString() ?? "sin tipo",
            texto);

        return Task.CompletedTask;
    }
}
