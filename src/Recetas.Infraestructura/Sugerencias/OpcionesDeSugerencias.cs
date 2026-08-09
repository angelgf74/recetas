namespace Recetas.Infraestructura.Sugerencias;

/// <summary>Configuración del envío de sugerencias al gestor externo (032).</summary>
public sealed class OpcionesDeSugerencias
{
    public const string Seccion = "Sugerencias";

    /// <summary>
    /// Si es <c>false</c> (valor por defecto), se usa el enviador de consola.
    /// Igual que <c>Correo:UsarBrevo</c>: nadie manda una sugerencia real desde una
    /// máquina de desarrollo sin querer.
    /// </summary>
    public bool UsarServicioReal { get; set; }

    public string UrlBase { get; set; } = "https://gestorsugerencias-api.angelgf.com.es/";

    /// <summary>
    /// Cómo se identifica esta aplicación ante el gestor, que sirve a varias.
    /// </summary>
    public string Aplicacion { get; set; } = "Recetas";

    /// <summary>
    /// Cabecera <c>api-key</c>, si el servicio real la exige. El contrato publicado
    /// hoy (<c>openapi/v1.json</c>) no la pide para <c>POST /api/Sugerencias</c>,
    /// así que por defecto se deja vacía y no se manda ninguna cabecera.
    /// </summary>
    public string ClaveDeApi { get; set; } = string.Empty;

    public void Validar()
    {
        if (!UsarServicioReal)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(UrlBase))
        {
            throw new InvalidOperationException(
                $"'{Seccion}:UsarServicioReal' está activo pero falta '{Seccion}:UrlBase'.");
        }
    }
}
