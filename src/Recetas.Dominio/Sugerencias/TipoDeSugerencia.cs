namespace Recetas.Dominio.Sugerencias;

/// <summary>
/// Clasificación de una sugerencia (032), tal como la define el gestor externo.
/// </summary>
/// <remarks>
/// Opcional al enviar: sin él, el gestor aplica su propio valor por defecto.
/// <para>
/// Los nombres y el orden salen del formulario propio del gestor de sugerencias
/// —donde aparecen en este mismo orden—, <b>no</b> del contrato OpenAPI publicado:
/// ese solo dice que <c>tipo</c> es un entero, sin nombres de valor. Si el gestor
/// cambiara su enumerado, esto se desincronizaría sin que nada aquí lo avisara.
/// </para>
/// </remarks>
public enum TipoDeSugerencia
{
    Mejora,
    NuevaFuncionalidad,
    ReporteDeError,
    PreguntaDeSoporte,
    OtraConsulta
}
