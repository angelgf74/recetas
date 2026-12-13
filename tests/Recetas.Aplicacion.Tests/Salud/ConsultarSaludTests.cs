using Recetas.Aplicacion.Salud;
using Recetas.Dominio.Puertos;

namespace Recetas.Aplicacion.Tests.Salud;

/// <summary>
/// El caso de uso se prueba contra dobles de los puertos, sin base de datos ni
/// Docker de por medio.
/// </summary>
public class ConsultarSaludTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    public async Task Estado_EsCorrecto_SoloSiTodasLasPiezasResponden(
        bool baseDeDatos,
        bool almacenamiento,
        bool esperado)
    {
        var casoDeUso = new ConsultarSalud(
            new ComprobadorFalso(baseDeDatos),
            new ComprobadorDeFotosFalso(almacenamiento));

        var estado = await casoDeUso.EjecutarAsync();

        Assert.Equal(esperado, estado.EsCorrecto);
        Assert.Equal(baseDeDatos, estado.BaseDeDatos);
        Assert.Equal(almacenamiento, estado.Almacenamiento);
    }

    [Fact]
    public async Task Estado_DiceQuePiezaFalla_NoSoloQueAlgoFalla()
    {
        // El motivo de que EstadoDeSalud lleve detalle: quien recibe el aviso
        // tiene que saber dónde mirar sin entrar en el servidor.
        var casoDeUso = new ConsultarSalud(
            new ComprobadorFalso(responde: true),
            new ComprobadorDeFotosFalso(acepta: false));

        var estado = await casoDeUso.EjecutarAsync();

        Assert.False(estado.EsCorrecto);
        Assert.True(estado.BaseDeDatos);
        Assert.False(estado.Almacenamiento);
    }

    [Fact]
    public async Task Estado_EsDegradado_SiComprobarLaBaseRevienta()
    {
        // Si la excepción llegara al endpoint, la sonda recibiría un 500 y no
        // sabría si el problema es la dependencia o el propio diagnóstico.
        var casoDeUso = new ConsultarSalud(
            new ComprobadorQueRevienta(),
            new ComprobadorDeFotosFalso(acepta: true));

        var estado = await casoDeUso.EjecutarAsync();

        Assert.False(estado.EsCorrecto);
        Assert.False(estado.BaseDeDatos);
        Assert.True(estado.Almacenamiento);
    }

    [Fact]
    public async Task Estado_EsDegradado_SiComprobarElAlmacenamientoRevienta()
    {
        var casoDeUso = new ConsultarSalud(
            new ComprobadorFalso(responde: true),
            new ComprobadorDeFotosQueRevienta());

        var estado = await casoDeUso.EjecutarAsync();

        Assert.False(estado.EsCorrecto);
        Assert.True(estado.BaseDeDatos);
        Assert.False(estado.Almacenamiento);
    }

    [Fact]
    public async Task Comprobaciones_SeLanzanEnParalelo()
    {
        // Encadenadas, una sonda con la base lenta y el disco lento tardaría la
        // suma de las dos, y las sondas tienen tiempo de espera. Aquí ninguna
        // comprobación termina hasta que el test la suelta: si las dos llegan
        // a estar en marcha a la vez, es que no se espera a una para lanzar la
        // otra. Sin cronómetro a propósito: medir el tiempo real fallaba en un
        // ejecutor de CI cargado aunque el código estuviera bien.
        var baseDeDatos = new ComprobadorRetenido();
        var almacenamiento = new ComprobadorRetenido();
        var casoDeUso = new ConsultarSalud(baseDeDatos, almacenamiento);

        var ejecucion = casoDeUso.EjecutarAsync();
        try
        {
            // El plazo solo se agota si están encadenadas: la segunda no
            // arrancaría nunca, porque la primera sigue retenida.
            var lasDosEnMarcha = Task.WhenAll(baseDeDatos.EnMarcha, almacenamiento.EnMarcha);
            var plazo = Task.Delay(TimeSpan.FromSeconds(5));

            Assert.True(
                await Task.WhenAny(lasDosEnMarcha, plazo) == lasDosEnMarcha,
                "Las comprobaciones parecen encadenadas: una no arranca hasta que termina la otra.");
        }
        finally
        {
            baseDeDatos.Soltar();
            almacenamiento.Soltar();
        }

        var estado = await ejecucion;
        Assert.True(estado.EsCorrecto);
    }

    // ------------------------------------------------------------- Auxiliares

    private sealed class ComprobadorFalso(bool responde) : IComprobadorDeAlmacen
    {
        public Task<bool> RespondeAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(responde);
    }

    private sealed class ComprobadorDeFotosFalso(bool acepta) : IComprobadorDeAlmacenDeFotos
    {
        public Task<bool> AceptaFotosAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(acepta);
    }

    private sealed class ComprobadorQueRevienta : IComprobadorDeAlmacen
    {
        public Task<bool> RespondeAsync(CancellationToken cancelacion = default) =>
            throw new InvalidOperationException("Fallo simulado al comprobar la base.");
    }

    private sealed class ComprobadorDeFotosQueRevienta : IComprobadorDeAlmacenDeFotos
    {
        public Task<bool> AceptaFotosAsync(CancellationToken cancelacion = default) =>
            throw new IOException("Fallo simulado al comprobar el disco.");
    }

    /// <summary>
    /// Avisa de que la comprobación ha arrancado y no responde hasta que el
    /// test la suelta. Vale para los dos puertos: lo que se prueba es el orden
    /// en que se lanzan, no qué comprueba cada uno.
    /// </summary>
    private sealed class ComprobadorRetenido : IComprobadorDeAlmacen, IComprobadorDeAlmacenDeFotos
    {
        private readonly TaskCompletionSource enMarcha =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource<bool> respuesta =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task EnMarcha => enMarcha.Task;

        public void Soltar() => respuesta.TrySetResult(true);

        public Task<bool> RespondeAsync(CancellationToken cancelacion = default) => RetenerAsync();

        public Task<bool> AceptaFotosAsync(CancellationToken cancelacion = default) => RetenerAsync();

        private Task<bool> RetenerAsync()
        {
            enMarcha.TrySetResult();
            return respuesta.Task;
        }
    }
}
