using Recetas.Contratos.Recetas;
using Recetas.Contratos.Registro;
using Recetas.Dominio.Recetas;
using Recetas.Dominio.Usuarios;

namespace Recetas.Arquitectura.Tests;

/// <summary>
/// <c>Recetas.Contratos</c> no referencia al dominio a propósito: es el contrato
/// público y no debe arrastrar tipos internos. El precio es que la política de
/// contraseñas está escrita en dos sitios.
/// <para>
/// Estos tests son lo que impide que esos dos sitios se separen. Sin ellos, subir
/// el mínimo en el dominio dejaría a la web validando con el valor antiguo: el
/// usuario recibiría un error del servidor después de que su formulario diera el visto bueno.
/// </para>
/// </summary>
public class CoherenciaDeContratosTests
{
    [Fact]
    public void LaLongitudMinimaDeContrasena_CoincideEnDominioYContratos()
    {
        Assert.Equal(
            Contrasena.LongitudMinima,
            PeticionDeCompletarRegistro.LongitudMinimaDeContrasena);
    }

    [Fact]
    public void LaLongitudMaximaDeContrasena_CoincideEnDominioYContratos()
    {
        Assert.Equal(
            Contrasena.LongitudMaxima,
            PeticionDeCompletarRegistro.LongitudMaximaDeContrasena);
    }

    [Fact]
    public void LasRacionesMinimas_CoincidenEnDominioYContratos()
    {
        Assert.Equal(Receta.RacionesMinimas, PeticionDeReceta.RacionesMinimas);
    }

    [Fact]
    public void LasRacionesMaximas_CoincidenEnDominioYContratos()
    {
        Assert.Equal(Receta.RacionesMaximas, PeticionDeReceta.RacionesMaximas);
    }

    [Fact]
    public void ElTiempoDePreparacionMinimo_CoincideEnDominioYContratos()
    {
        Assert.Equal(Receta.TiempoDePreparacionMinimo, PeticionDeReceta.TiempoDePreparacionMinimo);
    }

    [Fact]
    public void ElTiempoDePreparacionMaximo_CoincideEnDominioYContratos()
    {
        Assert.Equal(Receta.TiempoDePreparacionMaximo, PeticionDeReceta.TiempoDePreparacionMaximo);
    }
}
