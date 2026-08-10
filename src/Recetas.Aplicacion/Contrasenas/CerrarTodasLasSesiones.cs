using Recetas.Dominio.Puertos;

namespace Recetas.Aplicacion.Contrasenas;

public enum ResultadoDeCerrarTodasLasSesiones
{
    Correcto,
    UsuarioInexistente
}

/// <summary>
/// Cierra todas las sesiones abiertas sin tocar la contraseña (035): el botón
/// manual, para cuando se sospecha que otro dispositivo sigue con la sesión
/// abierta pero no hace falta —o no se quiere— cambiar la contraseña.
/// </summary>
/// <remarks>
/// Mismo mecanismo que <c>Usuario.CambiarContrasena</c>: sube
/// <c>VersionDeCredenciales</c>, así que cualquier JWT emitido antes —incluido
/// el que se usó para llamar a este mismo endpoint— deja de valer en la
/// siguiente petición.
/// </remarks>
public sealed class CerrarTodasLasSesiones(IRepositorioDeUsuarios usuarios)
{
    public async Task<ResultadoDeCerrarTodasLasSesiones> EjecutarAsync(
        Guid usuarioId, CancellationToken cancelacion = default)
    {
        var usuario = await usuarios.BuscarPorIdAsync(usuarioId, cancelacion);

        if (usuario is null)
        {
            return ResultadoDeCerrarTodasLasSesiones.UsuarioInexistente;
        }

        usuario.InvalidarSesiones();
        await usuarios.ActualizarAsync(usuario, cancelacion);

        return ResultadoDeCerrarTodasLasSesiones.Correcto;
    }
}
