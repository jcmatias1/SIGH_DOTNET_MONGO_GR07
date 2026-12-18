using MongoDB.Bson.Serialization.Attributes;

namespace Ec.Edu.Monster.G07.Logingr07.Modelo;

/// <summary>Cuenta de acceso de un empleado al SIGH.</summary>
[Coleccion("XEUSU_USUAR")]
public class Usuario
{
    [BsonId] public string CodigoUsuario { get; set; } = "";
    /// <summary>Hash SHA-256 de la contraseña.</summary>
    [BsonElement("XEUSU_PASSWO")] public string Password { get; set; } = "";
    [BsonElement("XEUSU_INTFAL")] public int IntentosFallidos { get; set; }
    [BsonElement("XEUSU_FECCRE")] public DateTime FechaCreacion { get; set; }
    [BsonElement("XEUSU_FECMOD")] public DateTime? FechaModificacion { get; set; }
    [BsonElement("XEUSU_ULTACC")] public DateTime? UltimoAcceso { get; set; }
    [BsonElement("XEUSU_PIEFIR")] public string? PieFirma { get; set; }
    /// <summary>Referencia a PEEMP_EMPLE.</summary>
    [BsonElement("PEEMP_CODIGO")] public string CodigoEmpleado { get; set; } = "";
    /// <summary>Referencia a XEEST_ESTAD.</summary>
    [BsonElement("XEEST_CODIGO")] public string CodigoEstado { get; set; } = "";
}

/// <summary>Perfil o rol del sistema (Administrador, Médico, Enfermero...).</summary>
[Coleccion("XEPER_PERFI")]
public class Perfil
{
    [BsonId] public string CodigoPerfil { get; set; } = "";
    [BsonElement("XEPER_DESCRI")] public string DescripcionPerfil { get; set; } = "";
    [BsonElement("XEPER_OBSERV")] public string? Observaciones { get; set; }
}

/// <summary>Módulo o subsistema del SIGH al que pertenecen las opciones.</summary>
[Coleccion("XESIS_SISTE")]
public class Sistema
{
    [BsonId] public string CodigoSistema { get; set; } = "";
    [BsonElement("XESIS_DESCRI")] public string DescripcionSistema { get; set; } = "";
}

/// <summary>Opción (permiso o pantalla) de un sistema.</summary>
[Coleccion("XEOPC_OPCIO")]
public class Opcion
{
    [BsonId] public string CodigoOpcion { get; set; } = "";
    [BsonElement("XEOPC_DESCRI")] public string DescripcionOpcion { get; set; } = "";
    [BsonElement("XEOPC_URL")] public string? UrlOpcion { get; set; }
    /// <summary>Referencia a XESIS_SISTE.</summary>
    [BsonElement("XESIS_CODIGO")] public string CodigoSistema { get; set; } = "";
}

/// <summary>Clave compuesta de XEUXP_USUPE.</summary>
public record UsuPerId
{
    public UsuPerId() { }

    public UsuPerId(string codigoUsuario, string codigoPerfil)
    {
        CodigoUsuario = codigoUsuario;
        CodigoPerfil = codigoPerfil;
    }

    [BsonElement("XEUSU_CODIGO", Order = 1)] public string CodigoUsuario { get; set; } = "";
    [BsonElement("XEPER_CODIGO", Order = 2)] public string CodigoPerfil { get; set; } = "";
}

/// <summary>Asignación de perfiles a usuarios (relación N:M). Vigente si FechaRetiro es null.</summary>
[Coleccion("XEUXP_USUPE")]
public class UsuPer
{
    [BsonId] public UsuPerId Id { get; set; } = new();
    [BsonElement("XEUSU_CODIGO")] public string CodigoUsuario { get; set; } = "";
    [BsonElement("XEPER_CODIGO")] public string CodigoPerfil { get; set; } = "";
    [BsonElement("XEUXP_FECASI")] public DateTime FechaAsignacion { get; set; }
    [BsonElement("XEUXP_FECRET")] public DateTime? FechaRetiro { get; set; }
}

/// <summary>Clave compuesta de XEOXP_OPCPE.</summary>
public record OpcPerId
{
    public OpcPerId() { }

    public OpcPerId(string codigoPerfil, string codigoOpcion)
    {
        CodigoPerfil = codigoPerfil;
        CodigoOpcion = codigoOpcion;
    }

    [BsonElement("XEPER_CODIGO", Order = 1)] public string CodigoPerfil { get; set; } = "";
    [BsonElement("XEOPC_CODIGO", Order = 2)] public string CodigoOpcion { get; set; } = "";
}

/// <summary>Asignación de opciones (permisos) a perfiles (relación N:M). Vigente si FechaRetiro es null.</summary>
[Coleccion("XEOXP_OPCPE")]
public class OpcPer
{
    [BsonId] public OpcPerId Id { get; set; } = new();
    [BsonElement("XEPER_CODIGO")] public string CodigoPerfil { get; set; } = "";
    [BsonElement("XEOPC_CODIGO")] public string CodigoOpcion { get; set; } = "";
    [BsonElement("XEOXP_FECASI")] public DateTime FechaAsignacion { get; set; }
    [BsonElement("XEOXP_FECRET")] public DateTime? FechaRetiro { get; set; }
}

/// <summary>Sesión iniciada por un usuario: A abierta, C cerrada, E expirada.</summary>
[Coleccion("XESES_SESIO")]
public class Sesion : ISecuencial
{
    [BsonId] public long? CodigoSesion { get; set; }
    [BsonElement("XESES_FECINI")] public DateTime FechaInicio { get; set; }
    [BsonElement("XESES_FECFIN")] public DateTime? FechaFin { get; set; }
    [BsonElement("XESES_DIRIP")] public string? DireccionIp { get; set; }
    [BsonElement("XESES_ESTADO")] public string EstadoSesion { get; set; } = "A";
    [BsonElement("XEUSU_CODIGO")] public string CodigoUsuario { get; set; } = "";

    [BsonIgnore] public bool TieneId => CodigoSesion != null;
    public void AsignarId(long valor) => CodigoSesion = valor;
}

/// <summary>Evento de auditoría registrado por el sistema.</summary>
[Coleccion("XEAUD_AUDIT")]
public class Auditoria : ISecuencial
{
    [BsonId] public long? CodigoEvento { get; set; }
    [BsonElement("XEAUD_FECHOR")] public DateTime FechaHora { get; set; }
    [BsonElement("XEAUD_MODULO")] public string? Modulo { get; set; }
    [BsonElement("XEAUD_OPERAC")] public string? Operacion { get; set; }
    [BsonElement("XEAUD_RESULT")] public string? Resultado { get; set; }
    [BsonElement("XEAUD_DETALL")] public string? Detalle { get; set; }
    [BsonElement("XEAUD_DIRIP")] public string? DireccionIp { get; set; }
    [BsonElement("XEUSU_CODIGO")] public string? CodigoUsuario { get; set; }

    [BsonIgnore] public bool TieneId => CodigoEvento != null;
    public void AsignarId(long valor) => CodigoEvento = valor;
}

/// <summary>Enlace temporal de un solo uso para restablecer la contraseña (RF-SEG-005).</summary>
[Coleccion("XEREC_RECUP")]
public class TokenRecuperacion : ISecuencial
{
    [BsonId] public long? CodigoToken { get; set; }
    [BsonElement("XEREC_TOKEN")] public string Token { get; set; } = "";
    [BsonElement("XEREC_FECCRE")] public DateTime FechaCreacion { get; set; }
    [BsonElement("XEREC_FECEXP")] public DateTime FechaExpiracion { get; set; }
    [BsonElement("XEREC_USADO")] public bool Usado { get; set; }
    [BsonElement("XEUSU_CODIGO")] public string CodigoUsuario { get; set; } = "";

    [BsonIgnore] public bool TieneId => CodigoToken != null;
    public void AsignarId(long valor) => CodigoToken = valor;
}
