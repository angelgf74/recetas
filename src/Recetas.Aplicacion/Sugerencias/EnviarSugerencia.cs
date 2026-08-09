using Microsoft.Extensions.Logging;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Sugerencias;

namespace Recetas.Aplicacion.Sugerencias;

public enum ResultadoDeSugerencia
{
    Correcto,

    /// <summary>
    /// El gestor de sugerencias no la aceptó. A diferencia de una denuncia, no hay
    /// ningún registro local: quien llama debe avisar de esto a quien la mandó, no
    /// tragárselo, porque tragárselo perdería la sugerencia sin dejar rastro en
    /// ningún sitio.
    /// </summary>
    NoSePudoEnviar
}

/// <summary>
/// Enviar una sugerencia al gestor de sugerencias externo (032).
/// </summary>
/// <remarks>
/// El correo lo resuelve este caso de uso a partir del usuario autenticado, nunca
/// del cuerpo de la petición: mismo criterio que el resto de la API, que no confía
/// en que el cliente diga quién es.
/// </remarks>
public sealed class EnviarSugerencia(
    IRepositorioDeUsuarios usuarios,
    IEnviadorDeSugerencias enviador,
    ILogger<EnviarSugerencia> registro)
{
    public async Task<ResultadoDeSugerencia> EjecutarAsync(
        Guid usuarioId,
        string texto,
        TipoDeSugerencia? tipo,
        CancellationToken cancelacion = default)
    {
        var usuario = await usuarios.BuscarPorIdAsync(usuarioId, cancelacion);

        if (usuario is null)
        {
            return ResultadoDeSugerencia.NoSePudoEnviar;
        }

        try
        {
            await enviador.EnviarAsync(usuario.Correo, texto, tipo, cancelacion);
            return ResultadoDeSugerencia.Correcto;
        }
        catch (Exception excepcion) when (excepcion is not OperationCanceledException)
        {
            registro.LogError(excepcion, "No se pudo enviar la sugerencia de {UsuarioId}.", usuarioId);
            return ResultadoDeSugerencia.NoSePudoEnviar;
        }
    }
}
