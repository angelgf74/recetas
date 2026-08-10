using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Recetas.Api.Endpoints;
using Recetas.Aplicacion;
using Recetas.Aplicacion.Moderacion;
using Recetas.Aplicacion.Salud;
using Recetas.Contratos.Salud;
using Recetas.Dominio.Puertos;
using Recetas.Infraestructura;
using Recetas.Infraestructura.Seguridad;

var constructor = WebApplication.CreateBuilder(args);

// Integración con systemd: la unidad usa Type=notify, así que systemd espera a
// que la aplicación avise de que ya está lista antes de darla por arrancada.
// Sin esto el servicio se quedaría en "activating" hasta agotar el tiempo de
// espera. Fuera de systemd no hace nada, así que no molesta en desarrollo.
constructor.Host.UseSystemd();

constructor.Services.AnadirAplicacion();
constructor.Services.AnadirInfraestructura(constructor.Configuration);
constructor.Services.AnadirLimitesDePeticiones(constructor.Configuration);

// Quién recibe las denuncias y puede retirar contenido publicado. Se registra
// aquí y no en Infraestructura porque el tipo vive en Aplicación, e
// Infraestructura no puede verla: las dependencias apuntan hacia dentro.
//
// Sin este valor la aplicación arranca igual, pero las denuncias no avisan a
// nadie y nadie puede retirar nada. Se avisa al arrancar en vez de fallar: un
// despliegue no debe caerse por esto, pero tampoco pasar desapercibido.
constructor.Services.AddSingleton(new CorreoDelResponsable(
    constructor.Configuration["Moderacion:CorreoDelResponsable"]));

var opcionesDeJwt = new OpcionesDeJwt();
constructor.Configuration.GetSection(OpcionesDeJwt.Seccion).Bind(opcionesDeJwt);
opcionesDeJwt.Validar();

constructor.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcionesDeJwt.Emisor,
            ValidateAudience = true,
            ValidAudience = opcionesDeJwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcionesDeJwt.ClaveDeFirma)),
            ValidateLifetime = true,
            // Sin margen de cortesía: la caducidad significa lo que dice.
            ClockSkew = TimeSpan.Zero
        };

        // 035: la firma y la caducidad no bastan para decidir si la sesión sigue
        // abierta. Se compara la versión de credenciales del token contra la
        // actual en la base de datos — cambiar la contraseña o pulsar "cerrar
        // todas las sesiones" la sube, así que un token anterior deja de valer
        // aquí, no en cada endpoint por separado.
        //
        // No se inyecta por constructor porque AddJwtBearer se configura antes
        // de que exista el contenedor de la petición: se resuelve desde
        // RequestServices, con alcance de petición.
        opciones.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                // El "sub" puede llegar remapeado a ClaimTypes.NameIdentifier según
                // la configuración de mapeo de claims entrantes: mismo fallback que
                // ya usa UsuarioAutenticado.TryObtenerId.
                var idText = contexto.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var versionText = contexto.Principal?.FindFirstValue(ClaimsPropios.VersionDeCredenciales);

                // Sin alguno de los dos claims —incluye todo JWT emitido antes de
                // desplegar esta feature— no hay con qué comparar: se trata como
                // sesión cerrada, no como válida por omisión.
                if (!Guid.TryParse(idText, out var usuarioId)
                    || !int.TryParse(versionText, out var version))
                {
                    contexto.Fail("El token no lleva versión de credenciales.");
                    return;
                }

                var repositorio = contexto.HttpContext.RequestServices
                    .GetRequiredService<IRepositorioDeUsuarios>();

                var versionActual = await repositorio.ObtenerVersionDeCredencialesAsync(
                    usuarioId, contexto.HttpContext.RequestAborted);

                // null: la cuenta ya no existe (016). Distinto de la versión: ambos
                // casos cierran la sesión igual.
                if (versionActual is null || versionActual != version)
                {
                    contexto.Fail("La sesión se ha cerrado.");
                }
            }
        };
    });

constructor.Services.AddAuthorization();

// La web WebAssembly se sirve desde otro origen, así que necesita CORS explícito.
const string PoliticaDeLaWeb = "web";
var origenesPermitidos = constructor.Configuration
    .GetSection("Cors:Origenes").Get<string[]>() ?? ["http://localhost:5200"];

constructor.Services.AddCors(opciones =>
    opciones.AddPolicy(PoliticaDeLaWeb, politica => politica
        .WithOrigins(origenesPermitidos)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Detrás de nginx y del túnel de Cloudflare, la IP que ve Kestrel es la del
// proxy local. Sin esto, el limitador de peticiones metería a todos los usuarios
// en el mismo cubo y bastaría un visitante activo para bloquear el alta a los
// demás.
constructor.Services.Configure<ForwardedHeadersOptions>(opciones =>
{
    opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    // Un único salto: nginx. Es él quien SOBRESCRIBE X-Forwarded-For con la
    // cabecera de Cloudflare, así que la lista nunca debe tener más de un valor.
    // Aceptar más permitiría a un cliente inyectar entradas falsas por la
    // izquierda y falsear su IP para saltarse el límite de peticiones.
    opciones.ForwardLimit = 1;

    // Solo se confía en el nginx local. Por defecto ASP.NET Core ya restringe a
    // loopback, pero se deja explícito para que quede constancia de la decisión.
    opciones.KnownProxies.Clear();
    opciones.KnownProxies.Add(IPAddress.Loopback);
    opciones.KnownProxies.Add(IPAddress.IPv6Loopback);
});

var aplicacion = constructor.Build();

// Se instancia el almacén de fotos aquí, en el arranque, aunque nadie lo pida
// todavía: su constructor es quien crea el directorio.
//
// Los servicios registrados como singleton se construyen de forma perezosa, en
// la primera resolución. Sin esta línea, la carpeta no existiría hasta que
// alguien subiera o consultara una foto, y `GET /salud` respondería degradado
// desde el arranque hasta ese momento: un falso positivo en cada despliegue,
// que es la mejor forma de que nadie vuelva a leer los avisos del monitor.
aplicacion.Services.GetRequiredService<IAlmacenDeFotos>();

// Lo primero de la cadena: todo lo que venga después (CORS, limitador,
// autenticación, logs) debe ver ya la IP y el esquema reales.
aplicacion.UseForwardedHeaders();

aplicacion.UseCors(PoliticaDeLaWeb);
aplicacion.UseRateLimiter();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();

aplicacion.MapGet("/salud", async (ConsultarSalud consultarSalud, CancellationToken cancelacion) =>
{
    var estado = await consultarSalud.EjecutarAsync(cancelacion);

    var respuesta = new RespuestaDeSalud(
        Estado: estado.EsCorrecto ? "correcto" : "degradado",
        BaseDeDatos: estado.BaseDeDatos,
        Almacenamiento: estado.Almacenamiento);

    // 503 en lugar de 200 cuando alguna dependencia falla: así el túnel, una
    // sonda externa o un despliegue pueden distinguir "vivo" de "operativo".
    // El cuerpo dice cuál de las dos, para no obligar a entrar en el servidor
    // a averiguarlo.
    return estado.EsCorrecto
        ? Results.Ok(respuesta)
        : Results.Json(respuesta, statusCode: StatusCodes.Status503ServiceUnavailable);
});

aplicacion.MapearEndpointsDeRegistro();
aplicacion.MapearEndpointsDeContrasenas();
aplicacion.MapearEndpointsDeSesiones();
aplicacion.MapearEndpointsDeRecetas();
aplicacion.MapearEndpointsDeFotos();
aplicacion.MapearEndpointsDeDenuncias();
aplicacion.MapearEndpointsDeSugerencias();

await aplicacion.RunAsync();

/// <summary>
/// Punto de entrada expuesto para que los tests de integración puedan
/// arrancar la aplicación con <c>WebApplicationFactory</c>.
/// </summary>
public partial class Program;
