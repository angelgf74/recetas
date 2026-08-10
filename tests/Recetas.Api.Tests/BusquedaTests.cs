using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Recetas.Contratos.Recetas;
using Recetas.Contratos.Registro;
using Recetas.Contratos.Sesiones;

namespace Recetas.Api.Tests;

/// <summary>
/// Búsqueda multicriterio contra PostgreSQL real.
/// </summary>
[Trait("Categoria", "Integracion")]
public class BusquedaTests(ApiConPostgresFixture api) : IClassFixture<ApiConPostgresFixture>
{
    private const string Contrasena = "una-contrasena-larga";

    // ------------------------------------------------------------ Criterios

    [Fact]
    public async Task Busca_PorNombreParcial()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Tortilla de patatas", "PlatoPrincipal", ("Patata", "Gramo"));
        await CrearAsync(cliente, "Gazpacho", "PrimerPlato", ("Tomate", "Unidad"));

        var resultado = await BuscarAsync(cliente, "nombre=tortilla");

        Assert.Single(resultado.Resultados);
        Assert.Equal("Tortilla de patatas", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task Busca_SinImportarMayusculasNiAcentos()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Jamón con Pimentón", "Entrante", ("Jamón", "Gramo"));

        // Escrito sin acentos y en mayúsculas, como lo teclea cualquiera.
        var resultado = await BuscarAsync(cliente, "nombre=JAMON");

        Assert.Single(resultado.Resultados);
        // El nombre que se devuelve conserva sus acentos: normalizar es solo para buscar.
        Assert.Equal("Jamón con Pimentón", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task Busca_PorIngredienteSinAcentos()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Patatas bravas", "Entrante", ("Pimentón", "Cucharadita"));
        await CrearAsync(cliente, "Ensaladilla", "Entrante", ("Atún", "Gramo"));

        var resultado = await BuscarAsync(cliente, "ingrediente=pimenton");

        Assert.Single(resultado.Resultados);
        Assert.Equal("Patatas bravas", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task VariosIngredientes_ExigenQueEstenTodos()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Con los dos", "PlatoPrincipal", ("Tomate", "Unidad"), ("Albahaca", "Hoja"));
        await CrearAsync(cliente, "Solo tomate", "PlatoPrincipal", ("Tomate", "Unidad"));

        var resultado = await BuscarAsync(cliente, "ingrediente=tomate&ingrediente=albahaca");

        // Con O saldrían las dos, y cuantos más ingredientes se pidieran más
        // resultados habría: lo contrario de afinar.
        Assert.Single(resultado.Resultados);
        Assert.Equal("Con los dos", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task Busca_PorEtiquetaSinAcentos()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearConEtiquetasAsync(cliente, "Con etiqueta", ["Rápido"]);
        await CrearConEtiquetasAsync(cliente, "Sin ella", ["Lento"]);

        var resultado = await BuscarAsync(cliente, "etiqueta=rapido");

        Assert.Single(resultado.Resultados);
        Assert.Equal("Con etiqueta", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task VariasEtiquetas_ExigenQueEstenTodas()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearConEtiquetasAsync(cliente, "Con las dos", ["Rápido", "Sin gluten"]);
        await CrearConEtiquetasAsync(cliente, "Solo una", ["Rápido"]);

        var resultado = await BuscarAsync(cliente, $"etiqueta=rapido&etiqueta={Uri.EscapeDataString("sin gluten")}");

        Assert.Single(resultado.Resultados);
        Assert.Equal("Con las dos", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task Etiquetas_DeUnaPrivadaAjena_NoFiltranNada()
    {
        // El filtro de visibilidad va antes que el de etiqueta en la misma
        // consulta: buscar por una etiqueta que solo lleva una receta privada
        // ajena no debe encontrarla, o la búsqueda serviría para averiguar qué
        // etiquetas usa otra persona en lo que no comparte.
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();
        var etiquetaUnica = $"secreta-{Guid.NewGuid():N}";

        await CrearConEtiquetasAsync(ana, "Privada de Ana", [etiquetaUnica]);

        var resultado = await BuscarAsync(bruno, $"etiqueta={etiquetaUnica}");

        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public async Task Busca_PorTipoDePlato()
    {
        var cliente = await ClienteAutenticadoAsync();
        var postre = $"Flan {Guid.NewGuid():N}";
        var primero = $"Sopa {Guid.NewGuid():N}";

        await CrearAsync(cliente, postre, "Postre", ("Huevo", "Unidad"));
        await CrearAsync(cliente, primero, "PrimerPlato", ("Fideo", "Gramo"));

        var resultado = await BuscarAsync(cliente, "tipo=Postre");
        var nombres = resultado.Resultados.Select(receta => receta.Nombre).ToList();

        // Se comprueba qué entra y qué no, no cuántos hay: otros tests dejan
        // recetas publicadas, y una receta pública es visible para todos por
        // diseño. Contar sería frágil por una razón que no tiene que ver con el
        // criterio que se está probando.
        Assert.Contains(postre, nombres);
        Assert.DoesNotContain(primero, nombres);
    }

    [Fact]
    public async Task LosCriterios_SeCombinan()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Tarta de queso", "Postre", ("Queso", "Gramo"));
        await CrearAsync(cliente, "Tarta salada", "PlatoPrincipal", ("Queso", "Gramo"));
        await CrearAsync(cliente, "Tarta de manzana", "Postre", ("Manzana", "Unidad"));

        var resultado = await BuscarAsync(cliente, "nombre=tarta&tipo=Postre&ingrediente=queso");

        Assert.Single(resultado.Resultados);
        Assert.Equal("Tarta de queso", resultado.Resultados.Single().Nombre);
    }

    [Fact]
    public async Task TipoDePlatoInexistente_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await cliente.GetAsync("/recetas/busqueda?tipo=Ensalada");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    // ----------------------------------------------------------- Visibilidad

    [Fact]
    public async Task NoEncuentra_LasPrivadasDeOtroUsuario()
    {
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();

        var nombreUnico = $"Secreta {Guid.NewGuid():N}";
        await CrearAsync(ana, nombreUnico, "Postre", ("Azúcar", "Gramo"));

        // Buscando su nombre exacto, que es el peor caso.
        var resultado = await BuscarAsync(bruno, $"nombre={Uri.EscapeDataString(nombreUnico)}");

        Assert.Empty(resultado.Resultados);
    }

    [Fact]
    public async Task Encuentra_LasPublicasDeOtroUsuario()
    {
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();

        var nombreUnico = $"Compartida {Guid.NewGuid():N}";
        var recetaId = await CrearAsync(ana, nombreUnico, "Postre", ("Azúcar", "Gramo"));
        await ana.PostAsync($"/recetas/{recetaId}/publicacion", null);

        var resultado = await BuscarAsync(bruno, $"nombre={Uri.EscapeDataString(nombreUnico)}");

        var encontrada = Assert.Single(resultado.Resultados);
        Assert.Equal(nombreUnico, encontrada.Nombre);
        // Bruno sabe que no es suya, pero no de quién es.
        Assert.False(encontrada.EsMia);
    }

    [Fact]
    public async Task Encuentra_LasPropiasAunqueSeanPrivadas()
    {
        var ana = await ClienteAutenticadoAsync();
        var nombreUnico = $"Mia {Guid.NewGuid():N}";
        await CrearAsync(ana, nombreUnico, "Postre", ("Azúcar", "Gramo"));

        var resultado = await BuscarAsync(ana, $"nombre={Uri.EscapeDataString(nombreUnico)}");

        var encontrada = Assert.Single(resultado.Resultados);
        Assert.True(encontrada.EsMia);
        Assert.Equal("Privada", encontrada.Visibilidad);
    }

    [Fact]
    public async Task Despublicar_LaSacaDeLosResultadosAjenos()
    {
        var ana = await ClienteAutenticadoAsync();
        var bruno = await ClienteAutenticadoAsync();

        var nombreUnico = $"Temporal {Guid.NewGuid():N}";
        var recetaId = await CrearAsync(ana, nombreUnico, "Postre", ("Azúcar", "Gramo"));
        var consulta = $"nombre={Uri.EscapeDataString(nombreUnico)}";

        await ana.PostAsync($"/recetas/{recetaId}/publicacion", null);
        Assert.Single((await BuscarAsync(bruno, consulta)).Resultados);

        await ana.DeleteAsync($"/recetas/{recetaId}/publicacion");
        Assert.Empty((await BuscarAsync(bruno, consulta)).Resultados);
    }

    [Fact]
    public async Task SinToken_Responde401()
    {
        var respuesta = await api.CreateClient().GetAsync("/recetas/busqueda?nombre=tortilla");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // --------------------------------------------------------------- Límites

    [Fact]
    public async Task SinCriterios_DevuelveLoVisibleSinFiltrar()
    {
        var cliente = await ClienteAutenticadoAsync();
        await CrearAsync(cliente, "Una cualquiera", "Postre", ("Azúcar", "Gramo"));

        var resultado = await BuscarAsync(cliente, string.Empty);

        Assert.NotEmpty(resultado.Resultados);
    }

    // ---------------------------------------------------------- Paginación

    [Fact]
    public async Task Desde_SaltaLosYaVistosEnLaPaginaAnterior()
    {
        var cliente = await ClienteAutenticadoAsync();
        var etiquetaUnica = $"pag-{Guid.NewGuid():N}";

        await CrearConEtiquetasAsync(cliente, $"Primera {Guid.NewGuid():N}", [etiquetaUnica]);
        await CrearConEtiquetasAsync(cliente, $"Segunda {Guid.NewGuid():N}", [etiquetaUnica]);
        await CrearConEtiquetasAsync(cliente, $"Tercera {Guid.NewGuid():N}", [etiquetaUnica]);

        var primeraPagina = await BuscarAsync(cliente, $"etiqueta={etiquetaUnica}&desde=0");
        var segundaPagina = await BuscarAsync(cliente, $"etiqueta={etiquetaUnica}&desde=1");

        Assert.Equal(3, primeraPagina.Resultados.Count);
        Assert.Equal(2, segundaPagina.Resultados.Count);

        // Lo primero de la página completa no debe volver a aparecer al saltarlo.
        var primeroDeTodos = primeraPagina.Resultados.First().Nombre;
        Assert.DoesNotContain(segundaPagina.Resultados, receta => receta.Nombre == primeroDeTodos);
    }

    // ---------------------------------------------------- Lo que tienes (038)

    [Fact]
    public async Task Tengo_OrdenaPorMenosFaltantesPrimero()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        // Le falta uno (huevo).
        var conUno = await CrearAsync(cliente, $"{prefijo} con uno", "PlatoPrincipal",
            ("Patata", "Gramo"), ("Huevo", "Unidad"));

        // No le falta nada: los dos ingredientes están en "tengo".
        var conNinguno = await CrearAsync(cliente, $"{prefijo} con ninguno", "PlatoPrincipal",
            ("Patata", "Gramo"), ("Sal", "Pizca"));

        // Le faltan los dos.
        var conDos = await CrearAsync(cliente, $"{prefijo} con dos", "PlatoPrincipal",
            ("Harina", "Gramo"), ("Levadura", "Gramo"));

        var resultado = await BuscarAsync(cliente, $"nombre={prefijo}&tengo=patata&tengo=sal");
        var nombres = resultado.Resultados.Select(r => r.Nombre).ToList();

        Assert.Equal(3, nombres.Count);
        Assert.Equal(
            [$"{prefijo} con ninguno", $"{prefijo} con uno", $"{prefijo} con dos"],
            nombres);

        // Una receta a la que le falta todo sigue apareciendo (no es un filtro).
        Assert.Contains(conDos, resultado.Resultados.Select(r => r.Id));
        Assert.Contains(conUno, resultado.Resultados.Select(r => r.Id));
        Assert.Contains(conNinguno, resultado.Resultados.Select(r => r.Id));
    }

    [Fact]
    public async Task Tengo_DiceCuantosFaltanYElTotal()
    {
        var cliente = await ClienteAutenticadoAsync();
        var nombreUnico = $"Con recuento {Guid.NewGuid():N}";

        await CrearAsync(cliente, nombreUnico, "PlatoPrincipal",
            ("Patata", "Gramo"), ("Huevo", "Unidad"), ("Sal", "Pizca"));

        var resultado = await BuscarAsync(cliente, $"nombre={Uri.EscapeDataString(nombreUnico)}&tengo=patata");
        var encontrada = Assert.Single(resultado.Resultados);

        Assert.Equal(2, encontrada.IngredientesQueFaltan);
        Assert.Equal(3, encontrada.IngredientesTotales);
    }

    [Fact]
    public async Task Tengo_PorSubcadena_TomateEncuentraTomates()
    {
        var cliente = await ClienteAutenticadoAsync();
        var nombreUnico = $"Con plural {Guid.NewGuid():N}";

        await CrearAsync(cliente, nombreUnico, "PlatoPrincipal", ("Tomates", "Unidad"));

        var resultado = await BuscarAsync(cliente, $"nombre={Uri.EscapeDataString(nombreUnico)}&tengo=tomate");
        var encontrada = Assert.Single(resultado.Resultados);

        Assert.Equal(0, encontrada.IngredientesQueFaltan);
    }

    [Fact]
    public async Task SinTengo_LosDosCamposNuevosVienenNulos()
    {
        var cliente = await ClienteAutenticadoAsync();
        var nombreUnico = $"Sin tengo {Guid.NewGuid():N}";

        await CrearAsync(cliente, nombreUnico, "PlatoPrincipal", ("Patata", "Gramo"));

        var resultado = await BuscarAsync(cliente, $"nombre={Uri.EscapeDataString(nombreUnico)}");
        var encontrada = Assert.Single(resultado.Resultados);

        Assert.Null(encontrada.IngredientesQueFaltan);
        Assert.Null(encontrada.IngredientesTotales);
    }

    [Fact]
    public async Task Tengo_SeCombinaConElFiltroYDeIngredientes()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        // Lleva col (exigido) y le falta más que la otra que también la lleva.
        var pocoHecha = await CrearAsync(cliente, $"{prefijo} poco hecha", "PlatoPrincipal",
            ("Col", "Gramo"), ("Nata", "Mililitro"), ("Beicon", "Gramo"));

        var casiHecha = await CrearAsync(cliente, $"{prefijo} casi hecha", "PlatoPrincipal",
            ("Col", "Gramo"), ("Nata", "Mililitro"));

        // Lleva menos ingredientes sin marcar pero no lleva col: el filtro Y la
        // saca antes de que el orden por faltantes pueda colocarla la primera.
        await CrearAsync(cliente, $"{prefijo} sin col", "PlatoPrincipal", ("Nata", "Mililitro"));

        var resultado = await BuscarAsync(
            cliente, $"nombre={prefijo}&ingrediente=col&tengo=col&tengo=nata");
        var nombres = resultado.Resultados.Select(r => r.Nombre).ToList();

        Assert.Equal([$"{prefijo} casi hecha", $"{prefijo} poco hecha"], nombres);
        Assert.DoesNotContain($"{prefijo} sin col", nombres);
    }

    [Fact]
    public async Task Tengo_Paginacion_NoRepiteNiSalta()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        for (var i = 0; i < 3; i++)
        {
            await CrearAsync(cliente, $"{prefijo} {i}", "PlatoPrincipal", ("Patata", "Gramo"));
        }

        var primeraPagina = await BuscarAsync(cliente, $"nombre={prefijo}&tengo=patata&desde=0");
        var segundaPagina = await BuscarAsync(cliente, $"nombre={prefijo}&tengo=patata&desde=1");

        Assert.Equal(3, primeraPagina.Resultados.Count);
        Assert.Equal(2, segundaPagina.Resultados.Count);

        var primeroDeTodos = primeraPagina.Resultados.First().Id;
        Assert.DoesNotContain(segundaPagina.Resultados, r => r.Id == primeroDeTodos);
    }

    // -------------------------------------- Tiempo de preparación (039)

    [Fact]
    public async Task TiempoMaximo_DescartaLoMasLento()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        await CrearConTiempoAsync(cliente, $"{prefijo} rapida", 20);
        await CrearConTiempoAsync(cliente, $"{prefijo} lenta", 90);

        var resultado = await BuscarAsync(cliente, $"nombre={prefijo}&tiempoMaximo=30");
        var nombres = resultado.Resultados.Select(r => r.Nombre).ToList();

        Assert.Contains($"{prefijo} rapida", nombres);
        Assert.DoesNotContain($"{prefijo} lenta", nombres);
    }

    [Fact]
    public async Task TiempoMaximo_DescartaLoQueNoDeclaraTiempo()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        await CrearConTiempoAsync(cliente, $"{prefijo} con tiempo", 20);
        await CrearAsync(cliente, $"{prefijo} sin tiempo", "PlatoPrincipal", ("Patata", "Gramo"));

        var resultado = await BuscarAsync(cliente, $"nombre={prefijo}&tiempoMaximo=30");
        var nombres = resultado.Resultados.Select(r => r.Nombre).ToList();

        Assert.Contains($"{prefijo} con tiempo", nombres);
        Assert.DoesNotContain($"{prefijo} sin tiempo", nombres);
    }

    [Fact]
    public async Task ElResultado_TraeElTiempoDePreparacion()
    {
        var cliente = await ClienteAutenticadoAsync();
        var nombreUnico = $"Con tiempo {Guid.NewGuid():N}";

        await CrearConTiempoAsync(cliente, nombreUnico, 25);

        var resultado = await BuscarAsync(cliente, $"nombre={Uri.EscapeDataString(nombreUnico)}");
        var encontrada = Assert.Single(resultado.Resultados);

        Assert.Equal(25, encontrada.TiempoDePreparacion);
    }

    [Fact]
    public async Task SinTiempoMaximo_MismoComportamientoQueHoy()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        await CrearConTiempoAsync(cliente, $"{prefijo} rapida", 20);
        await CrearConTiempoAsync(cliente, $"{prefijo} lenta", 90);
        await CrearAsync(cliente, $"{prefijo} sin tiempo", "PlatoPrincipal", ("Patata", "Gramo"));

        var resultado = await BuscarAsync(cliente, $"nombre={prefijo}");

        Assert.Equal(3, resultado.Resultados.Count);
    }

    [Fact]
    public async Task TiempoMaximo_SeCombinaConIngredienteYTengo()
    {
        var cliente = await ClienteAutenticadoAsync();
        var prefijo = Guid.NewGuid().ToString("N");

        // Cumple todo: lleva col, rápida, y con "tengo" no le falta nada.
        await CrearConTiempoAsync(cliente, $"{prefijo} cumple todo", 15,
            ("Col", "Gramo"), ("Nata", "Mililitro"));

        // Lleva col (obligatorio) y es rápida, pero además pide harina, que no
        // está en "tengo": le falta un ingrediente.
        await CrearConTiempoAsync(cliente, $"{prefijo} le falta algo", 15, ("Col", "Gramo"), ("Harina", "Gramo"));

        // Lleva col pero es lenta.
        await CrearConTiempoAsync(cliente, $"{prefijo} es lenta", 90, ("Col", "Gramo"));

        var resultado = await BuscarAsync(
            cliente, $"nombre={prefijo}&ingrediente=col&tengo=col&tengo=nata&tiempoMaximo=30");
        var nombres = resultado.Resultados.Select(r => r.Nombre).ToList();

        Assert.Equal(2, nombres.Count);
        Assert.DoesNotContain($"{prefijo} es lenta", nombres);
        // La que cumple todo va primero: no le falta nada.
        Assert.Equal($"{prefijo} cumple todo", nombres[0]);
    }

    [Fact]
    public async Task TiempoMaximoInvalido_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await cliente.GetAsync("/recetas/busqueda?tiempoMaximo=0");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task DesdeNegativo_Responde400()
    {
        var cliente = await ClienteAutenticadoAsync();

        var respuesta = await cliente.GetAsync("/recetas/busqueda?desde=-1");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    // ------------------------------------------------------------- Utilidades

    private static async Task<RespuestaDeBusqueda> BuscarAsync(HttpClient cliente, string consulta)
    {
        var url = consulta.Length > 0 ? $"/recetas/busqueda?{consulta}" : "/recetas/busqueda";
        var respuesta = await cliente.GetFromJsonAsync<RespuestaDeBusqueda>(url);

        return respuesta!;
    }

    private static async Task<Guid> CrearAsync(
        HttpClient cliente,
        string nombre,
        string tipo,
        params (string Nombre, string Unidad)[] ingredientes)
    {
        var respuesta = await cliente.PostAsJsonAsync("/recetas", new PeticionDeReceta
        {
            Nombre = nombre,
            TipoDePlato = tipo,
            Elaboracion = "Pasos de la receta.",
            Ingredientes = ingredientes
                .Select(par => new LineaDeIngredientePeticion(
                    par.Nombre,
                    par.Unidad == "AlGusto" ? null : 1m,
                    par.Unidad))
                .ToList()
        });

        var receta = await respuesta.Content.ReadFromJsonAsync<RespuestaDeReceta>();
        return receta!.Id;
    }

    private static async Task<Guid> CrearConTiempoAsync(
        HttpClient cliente,
        string nombre,
        int tiempoDePreparacion,
        params (string Nombre, string Unidad)[] ingredientes)
    {
        var respuesta = await cliente.PostAsJsonAsync("/recetas", new PeticionDeReceta
        {
            Nombre = nombre,
            TipoDePlato = "PlatoPrincipal",
            Elaboracion = "Pasos de la receta.",
            TiempoDePreparacion = tiempoDePreparacion,
            Ingredientes = (ingredientes.Length > 0 ? ingredientes : [("Patata", "Gramo")])
                .Select(par => new LineaDeIngredientePeticion(
                    par.Nombre,
                    par.Unidad == "AlGusto" ? null : 1m,
                    par.Unidad))
                .ToList()
        });

        var receta = await respuesta.Content.ReadFromJsonAsync<RespuestaDeReceta>();
        return receta!.Id;
    }

    private static async Task<Guid> CrearConEtiquetasAsync(
        HttpClient cliente, string nombre, List<string> etiquetas)
    {
        var respuesta = await cliente.PostAsJsonAsync("/recetas", new PeticionDeReceta
        {
            Nombre = nombre,
            TipoDePlato = "PlatoPrincipal",
            Elaboracion = "Pasos de la receta.",
            Ingredientes = [new LineaDeIngredientePeticion("Patata", 1m, "Unidad")],
            Etiquetas = etiquetas
        });

        var receta = await respuesta.Content.ReadFromJsonAsync<RespuestaDeReceta>();
        return receta!.Id;
    }

    private async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var cliente = api.CreateClient();
        var correo = $"busca-{Guid.NewGuid():N}@ejemplo.com";

        await cliente.PostAsJsonAsync("/registro/solicitudes",
            new PeticionDeSolicitudDeRegistro { Correo = correo });

        await cliente.PostAsJsonAsync("/registro/completar", new PeticionDeCompletarRegistro
        {
            Token = api.Correo.TokenEnviadoA(correo),
            Contrasena = Contrasena
        });

        var sesion = await cliente.PostAsJsonAsync("/sesiones",
            new PeticionDeInicioDeSesion { Correo = correo, Contrasena = Contrasena });

        Assert.True(
            sesion.StatusCode == HttpStatusCode.OK,
            $"No se pudo preparar el usuario de prueba: /sesiones respondió {(int)sesion.StatusCode}.");

        var acceso = await sesion.Content.ReadFromJsonAsync<RespuestaDeInicioDeSesion>();
        Assert.NotNull(acceso);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", acceso.Token);

        return cliente;
    }
}
