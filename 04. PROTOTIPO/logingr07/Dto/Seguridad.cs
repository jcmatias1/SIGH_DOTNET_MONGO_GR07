using System.Globalization;

namespace Ec.Edu.Monster.G07.Logingr07.Dto;

/// <summary>Error de una regla de negocio; su mensaje se muestra al usuario.</summary>
public class ReglaNegocioException(string mensaje) : Exception(mensaje);

public record AuditoriaDTO(long? Codigo, DateTime FechaHora, string? Usuario, string? Modulo,
    string? Operacion, string? Resultado, string? Detalle, string? DireccionIp);

/// <summary>Opción de un sistema y si está asignada (vigente) al perfil.</summary>
public record OpcionPermisoDTO(string CodigoOpcion, string Descripcion, string CodigoSistema,
    string Sistema, string? Url, bool Asignada);

public record PerfilDTO(string CodigoPerfil, string Descripcion, string? Observaciones,
    long UsuariosActivos, long AsignacionesHistoricas, List<OpcionPermisoDTO> Opciones);

public record PerfilFormDTO(string? CodigoPerfil, string? Descripcion, string? Observaciones);

/// <summary>Cuenta de usuario tal como se muestra en el listado. Nunca incluye la contraseña.</summary>
public record UsuarioDTO(string CodigoUsuario, string CodigoEmpleado, string NombreEmpleado, string? Cedula,
    string? Email, string CodigoEstado, string DescripcionEstado, string? CodigoPerfil, string DescripcionPerfil,
    string? PieFirma, int IntentosFallidos, DateTime FechaCreacion, DateTime? UltimoAcceso);

/// <summary>Datos que envía el formulario para crear o modificar una cuenta.</summary>
public record UsuarioFormDTO(string? CodigoUsuario, string? CodigoEmpleado, string? CodigoPerfil, string? PieFirma,
    string? Password);

/// <summary>Asignación de perfil (vigente si FechaRetiro es null).</summary>
public record PerfilHistorial(string CodigoPerfil, string Descripcion, DateTime FechaAsignacion, DateTime? FechaRetiro);

/// <summary>Sesión registrada en XESES_SESIO.</summary>
public record SesionResumen(long? Codigo, DateTime Inicio, DateTime? Fin, string? Ip, string Estado);

public record UsuarioDetalleDTO(UsuarioDTO Cuenta, string? Cargo, string? Departamento, string? Telefono,
    string? RegistroProfesional, DateTime? FechaModificacion, List<PerfilHistorial> Perfiles,
    List<SesionResumen> Sesiones);

public record OpcionMenu(string Codigo, string Descripcion, string? Url, string Icono);

/// <summary>Grupo del menú: un sistema con las opciones permitidas al usuario.</summary>
public record MenuSistema(string Codigo, string Descripcion, string Icono, List<OpcionMenu> Opciones);

/// <summary>Datos del usuario autenticado que se guardan en la sesión.</summary>
public record UsuarioSesion(string CodigoUsuario, string NombreCompleto, string Iniciales, string? PieFirma,
    List<string> Perfiles, long CodigoSesion, DateTime InicioSesion, DateTime? UltimoAccesoAnterior, string? DireccionIp)
{
    private const string Formato = "dd'/'MM'/'yyyy HH':'mm";

    public string PerfilesTexto => string.Join(", ", Perfiles);
    public string InicioSesionTexto => Texto(InicioSesion);
    public string UltimoAccesoTexto => UltimoAccesoAnterior is { } fecha ? Texto(fecha) : "Primer acceso";

    public static string Texto(DateTime fecha) => fecha.ToString(Formato, CultureInfo.InvariantCulture);
}

/// <summary>Fila de «Últimas sesiones» en la página de inicio.</summary>
public record SesionFila(string Inicio, string Fin, string Ip, string Estado, bool Actual);
