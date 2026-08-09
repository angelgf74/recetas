using System.Collections.Concurrent;
using Recetas.Dominio.Puertos;
using Recetas.Dominio.Sugerencias;
using Recetas.Dominio.Usuarios;

namespace Recetas.Api.Tests;

/// <summary>
/// Enviador de pruebas: guarda las sugerencias en vez de mandarlas, y puede
/// simular un fallo del gestor externo cuando un test lo pide.
/// </summary>
public sealed class EnviadorDeSugerenciasEspia : IEnviadorDeSugerencias
{
    private readonly ConcurrentQueue<(string Correo, string Texto, TipoDeSugerencia? Tipo)> _enviadas = new();

    public IReadOnlyCollection<(string Correo, string Texto, TipoDeSugerencia? Tipo)> Enviadas => _enviadas;

    /// <summary>Si es distinto de null, la próxima llamada falla con este mensaje.</summary>
    public string? FallarConMensaje { get; set; }

    public Task EnviarAsync(
        CorreoElectronico correo,
        string texto,
        TipoDeSugerencia? tipo,
        CancellationToken cancelacion = default)
    {
        if (FallarConMensaje is { } mensaje)
        {
            throw new InvalidOperationException(mensaje);
        }

        _enviadas.Enqueue((correo.Valor, texto, tipo));
        return Task.CompletedTask;
    }
}
