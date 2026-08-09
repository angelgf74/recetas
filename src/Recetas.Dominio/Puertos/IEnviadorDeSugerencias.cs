using Recetas.Dominio.Sugerencias;
using Recetas.Dominio.Usuarios;

namespace Recetas.Dominio.Puertos;

/// <summary>
/// Entrega de una sugerencia al gestor de sugerencias externo (032). El dominio
/// no sabe si detrás hay ese servicio, otro, o la consola.
/// </summary>
public interface IEnviadorDeSugerencias
{
    /// <summary>
    /// Lanza si no se ha podido entregar. A diferencia del correo, no hay ningún
    /// registro local de la sugerencia: quien llama debe tratar el fallo como que
    /// la sugerencia no ha llegado a ninguna parte, no como un aviso que se pudo
    /// perder sobre algo que ya está guardado.
    /// </summary>
    Task EnviarAsync(
        CorreoElectronico correo,
        string texto,
        TipoDeSugerencia? tipo,
        CancellationToken cancelacion = default);
}
