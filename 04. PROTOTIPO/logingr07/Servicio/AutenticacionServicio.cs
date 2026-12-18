namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>Códigos de XEEST_ESTAD.</summary>
public static class EstadoCuenta
{
    public const string Activo = "A";
    public const string Inactivo = "I";
    public const string Bloqueado = "B";
}

public enum TipoResultado { Exitoso, Credenciales, Bloqueado, Inactivo, SinPerfil }

/// <summary>Resultado del intento de inicio de sesión. Usuario solo tiene valor si fue exitoso.</summary>
public record ResultadoLogin(TipoResultado Tipo, string Mensaje, UsuarioSesion? Usuario = null);

/// <summary>
/// Caso de uso ECUD1 Iniciar sesión (RF-SEG-001, RF-SEG-004, RF-AUD-004): valida credenciales y estado de la
/// cuenta, bloquea tras varios intentos fallidos, crea y cierra las sesiones (XESES_SESIO) y registra cada
/// intento en la auditoría.
/// </summary>
public class AutenticacionServicio(UsuarioRepositorio usuarios, EmpleadoRepositorio empleados,
    PerfilRepositorio perfiles, UsuPerRepositorio usuPer, SesionRepositorio sesiones, AuditoriaServicio auditoria,
    IConfiguration config)
{
    /// <summary>Mensaje genérico: no indica si falló el usuario o la contraseña.</summary>
    private const string MensajeCredenciales = "Usuario o contraseña incorrectos.";

    private const string Operacion = "INICIAR SESION";

    private readonly int _maxIntentos = config.GetValue("Sigh:MaxIntentos", 3);
    private readonly int _minutosBloqueo = config.GetValue("Sigh:MinutosBloqueo", 15);

    public ResultadoLogin Autenticar(string? codigoUsuario, string? password, string? ip)
    {
        var codigo = SeguridadUtil.Texto(codigoUsuario);
        if (codigo == "" || string.IsNullOrEmpty(password))
        {
            return new(TipoResultado.Credenciales, "Ingrese su usuario y contraseña.");
        }
        var usuario = usuarios.BuscarPorId(codigo);
        if (usuario == null)
        {
            Auditar(null, Operacion, "FALLIDO", "Usuario inexistente: " + codigo, ip);
            return new(TipoResultado.Credenciales, MensajeCredenciales);
        }

        if (usuario.CodigoEstado == EstadoCuenta.Inactivo)
        {
            Auditar(codigo, Operacion, "DENEGADO", "Intento de acceso con cuenta desactivada", ip);
            return new(TipoResultado.Inactivo,
                "La cuenta no está habilitada. Comuníquese con el administrador del sistema.");
        }
        if (usuario.CodigoEstado == EstadoCuenta.Bloqueado)
        {
            var minutosRestantes = MinutosRestantesBloqueo(usuario);
            if (minutosRestantes > 0)
            {
                Auditar(codigo, Operacion, "BLOQUEADO", "Intento de acceso con cuenta bloqueada", ip);
                return new(TipoResultado.Bloqueado, "La cuenta está bloqueada temporalmente por intentos fallidos. "
                    + $"Intente nuevamente en {minutosRestantes} minuto(s) o recupere su contraseña.");
            }
            // El tiempo de bloqueo ya terminó: se habilita la cuenta de nuevo.
            usuario.CodigoEstado = EstadoCuenta.Activo;
            usuario.IntentosFallidos = 0;
            Auditar(codigo, "DESBLOQUEO AUTOMATICO", "EXITOSO",
                $"Terminó el tiempo de bloqueo de {_minutosBloqueo} minutos", ip);
        }

        if (!SeguridadUtil.Coincide(password, usuario.Password))
        {
            return RegistrarIntentoFallido(usuario, ip);
        }

        var vigentes = usuPer.VigentesDeUsuario(codigo);
        if (vigentes.Count == 0)
        {
            Auditar(codigo, Operacion, "DENEGADO", "El usuario no tiene un perfil vigente", ip);
            return new(TipoResultado.SinPerfil,
                "Su cuenta no tiene un perfil asignado. Comuníquese con el administrador del sistema.");
        }

        var ahora = DateTime.Now;
        var accesoAnterior = usuario.UltimoAcceso;
        usuario.IntentosFallidos = 0;
        usuario.UltimoAcceso = ahora;
        usuarios.Guardar(usuario);

        var sesion = new Sesion { CodigoUsuario = codigo, FechaInicio = ahora, DireccionIp = ip };
        sesiones.Insertar(sesion);
        Auditar(codigo, Operacion, "EXITOSO", $"Inicio de sesión correcto (sesión {sesion.CodigoSesion})", ip);

        var empleado = empleados.BuscarPorId(usuario.CodigoEmpleado);
        var nombre = (Capitalizar(empleado?.Nombres) + " " + Capitalizar(empleado?.Apellidos)).Trim();
        var iniciales = Inicial(empleado?.Nombres) + Inicial(empleado?.Apellidos);
        var nombresPerfiles = vigentes
            .ConvertAll(up => perfiles.BuscarPorId(up.Id.CodigoPerfil)?.DescripcionPerfil ?? up.Id.CodigoPerfil);
        return new(TipoResultado.Exitoso, "Bienvenido " + nombre, new UsuarioSesion(codigo, nombre, iniciales,
            usuario.PieFirma, nombresPerfiles, sesion.CodigoSesion!.Value, ahora, accesoAnterior, ip));
    }

    /// <summary>
    /// Cierra el registro de la sesión en XESES_SESIO.
    /// estadoFinal: C = cerrada por el usuario, E = expirada por inactividad.
    /// </summary>
    public void CerrarSesion(long codigoSesion, string codigoUsuario, string? ip, string estadoFinal, string detalle)
    {
        var sesion = sesiones.BuscarPorId(codigoSesion);
        if (sesion is not { EstadoSesion: "A" })
        {
            return;
        }
        sesion.FechaFin = DateTime.Now;
        sesion.EstadoSesion = estadoFinal;
        sesiones.Guardar(sesion);
        Auditar(codigoUsuario, estadoFinal == "E" ? "SESION EXPIRADA" : "CERRAR SESION", "EXITOSO", detalle, ip);
    }

    public List<Sesion> UltimasSesiones(string codigoUsuario) => sesiones.Ultimas(codigoUsuario);

    private ResultadoLogin RegistrarIntentoFallido(Usuario usuario, string? ip)
    {
        var intentos = ++usuario.IntentosFallidos;
        if (intentos >= _maxIntentos)
        {
            usuario.CodigoEstado = EstadoCuenta.Bloqueado;
            usuario.FechaModificacion = DateTime.Now;
            usuarios.Guardar(usuario);
            Auditar(usuario.CodigoUsuario, Operacion, "BLOQUEADO",
                $"Cuenta bloqueada tras {intentos} intentos fallidos", ip);
            return new(TipoResultado.Bloqueado, "Se superó el número de intentos permitidos. La cuenta quedó bloqueada "
                + $"{_minutosBloqueo} minutos. Puede recuperar su contraseña.");
        }
        usuarios.Guardar(usuario);
        Auditar(usuario.CodigoUsuario, Operacion, "FALLIDO",
            $"Contraseña incorrecta (intento {intentos} de {_maxIntentos})", ip);
        return new(TipoResultado.Credenciales, MensajeCredenciales);
    }

    private int MinutosRestantesBloqueo(Usuario usuario)
    {
        var hasta = (usuario.FechaModificacion ?? usuario.FechaCreacion).AddMinutes(_minutosBloqueo);
        return Math.Max(0, (int)Math.Ceiling((hasta - DateTime.Now).TotalMinutes));
    }

    private void Auditar(string? usuario, string operacion, string resultado, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Seguridad, usuario, operacion, resultado, detalle, ip);

    private static string Capitalizar(string? texto) => string.Join(' ', SeguridadUtil.Texto(texto).ToLowerInvariant()
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Select(parte => char.ToUpperInvariant(parte[0]) + parte[1..]));

    private static string Inicial(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? "" : texto.Trim()[..1].ToUpperInvariant();
}
