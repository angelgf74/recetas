namespace Recetas.Dominio.Usuarios;

/// <summary>
/// Cuenta de usuario. Solo existe con el alta completa: correo verificado
/// y contraseña puesta. No hay usuarios a medio crear.
/// </summary>
public sealed class Usuario
{
    private Usuario(Guid id, CorreoElectronico correo, string hashDeContrasena, DateTimeOffset fechaDeAlta)
    {
        Id = id;
        Correo = correo;
        HashDeContrasena = hashDeContrasena;
        FechaDeAlta = fechaDeAlta;

        // Nunca 0: así un JWT sin este claim (emitido antes de la 035) o con un
        // valor puesto a mano nunca coincide por accidente con una cuenta real.
        VersionDeCredenciales = 1;
    }

    /// <summary>Constructor para EF Core, que materializa sin pasar por la factoría.</summary>
    private Usuario()
    {
        Correo = null!;
        HashDeContrasena = null!;
    }

    public Guid Id { get; private set; }

    public CorreoElectronico Correo { get; private set; }

    /// <summary>Resultado de derivar la contraseña. Nunca la contraseña en claro.</summary>
    public string HashDeContrasena { get; private set; }

    public DateTimeOffset FechaDeAlta { get; private set; }

    /// <summary>
    /// Sustituye la contraseña. La invocan tanto el restablecimiento por correo
    /// (008) como el cambio con sesión iniciada (023): comparten este único
    /// método, así que cualquier cosa que haga se cubre en los dos sitios sin
    /// tocarlos.
    /// </summary>
    /// <remarks>
    /// Recibe el hash ya calculado: el dominio no sabe derivar contraseñas, eso
    /// es cosa del puerto <c>IHasheadorDeContrasenas</c>.
    /// <para>
    /// Cambiarla <b>invalida las sesiones abiertas</b> (035): sube
    /// <see cref="VersionDeCredenciales"/>, así que cualquier JWT emitido antes
    /// deja de valer en la siguiente petición que haga. Antes de la 035 esto no
    /// ocurría —era una limitación conocida, consecuencia de haber elegido
    /// tokens sin estado en la 002—; quedó anotada en la spec de la 008 hasta
    /// que se decidiera aparte.
    /// </para>
    /// </remarks>
    public void CambiarContrasena(string hashDeContrasena, DateTimeOffset ahora)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hashDeContrasena);

        HashDeContrasena = hashDeContrasena;
        FechaDeCambioDeContrasena = ahora;
        VersionDeCredenciales++;
    }

    /// <summary>Cuándo se cambió la contraseña por última vez. <c>null</c> si nunca.</summary>
    public DateTimeOffset? FechaDeCambioDeContrasena { get; private set; }

    /// <summary>
    /// Se compara contra el claim del mismo nombre en cada JWT (035): si no
    /// coincide, la petición se rechaza aunque la firma y la caducidad sean
    /// válidas. Sube en <see cref="CambiarContrasena"/> y en
    /// <see cref="InvalidarSesiones"/>, los dos únicos sitios que "cierran
    /// sesiones" en este dominio.
    /// </summary>
    public int VersionDeCredenciales { get; private set; }

    /// <summary>
    /// Cierra todas las sesiones abiertas sin tocar la contraseña: el botón
    /// manual "Cerrar todas las sesiones" (035), para cuando se sospecha que
    /// otro dispositivo sigue con la sesión abierta pero no hace falta —o no se
    /// quiere— cambiar la contraseña.
    /// </summary>
    public void InvalidarSesiones() => VersionDeCredenciales++;

    public static Usuario Crear(CorreoElectronico correo, string hashDeContrasena, DateTimeOffset ahora)
    {
        ArgumentNullException.ThrowIfNull(correo);
        ArgumentException.ThrowIfNullOrWhiteSpace(hashDeContrasena);

        return new Usuario(Guid.NewGuid(), correo, hashDeContrasena, ahora);
    }
}
