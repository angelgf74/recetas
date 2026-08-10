using Recetas.Aplicacion.Contrasenas;
using Recetas.Aplicacion.Tests.Dobles;
using Recetas.Dominio.Usuarios;

namespace Recetas.Aplicacion.Tests.Contrasenas;

public class CerrarTodasLasSesionesTests
{
    private readonly RepositorioDeUsuariosEnMemoria _usuarios = new();

    private CerrarTodasLasSesiones CasoDeUso => new(_usuarios);

    [Fact]
    public async Task ConUnUsuarioExistente_SubeLaVersionDeCredenciales()
    {
        var usuario = await DarDeAltaUsuario();
        var versionOriginal = usuario.VersionDeCredenciales;

        var resultado = await CasoDeUso.EjecutarAsync(usuario.Id);

        Assert.Equal(ResultadoDeCerrarTodasLasSesiones.Correcto, resultado);
        Assert.Equal(versionOriginal + 1, usuario.VersionDeCredenciales);
    }

    [Fact]
    public async Task NoTocaLaContrasena()
    {
        var usuario = await DarDeAltaUsuario();
        var hashOriginal = usuario.HashDeContrasena;

        await CasoDeUso.EjecutarAsync(usuario.Id);

        Assert.Equal(hashOriginal, usuario.HashDeContrasena);
    }

    [Fact]
    public async Task UsuarioInexistente_NoRevienta()
    {
        var resultado = await CasoDeUso.EjecutarAsync(Guid.NewGuid());

        Assert.Equal(ResultadoDeCerrarTodasLasSesiones.UsuarioInexistente, resultado);
    }

    private async Task<Usuario> DarDeAltaUsuario()
    {
        var usuario = Usuario.Crear(
            CorreoElectronico.Crear("alguien@ejemplo.com"), "hash-original",
            new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        await _usuarios.AnadirAsync(usuario);

        return usuario;
    }
}
