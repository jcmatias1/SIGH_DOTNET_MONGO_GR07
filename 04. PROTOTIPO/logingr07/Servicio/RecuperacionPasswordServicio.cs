using System.Net;
using System.Net.Mail;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>Resultado de la solicitud: si se permitió y el enlace (solo para el modo taller).</summary>
public record SolicitudRecuperacion(bool Permitida, string? EnlaceDemo = null);

/// <summary>
/// Flujo RECUPERAR CONTRASEÑA de ECUD1 (RF-SEG-005): genera un enlace temporal de un solo uso, lo envía al
/// correo institucional del empleado y permite fijar una nueva contraseña que cumpla la política.
/// </summary>
public class RecuperacionPasswordServicio(UsuarioRepositorio usuarios, EmpleadoRepositorio empleados,
    TokenRecuperacionRepositorio tokens, AuditoriaServicio auditoria, IConfiguration config,
    ILogger<RecuperacionPasswordServicio> log)
{
    private const int MaxSolicitudes = 5;
    private const int HorasVentana = 5;
    private const string Operacion = "RECUPERAR CONTRASEÑA";

    private readonly int _minutosVigencia = config.GetValue("Sigh:MinutosVigenciaEnlace", 30);
    private readonly bool _mostrarEnlace = config.GetValue("Sigh:MostrarEnlace", false);

    /// <summary>
    /// El usuario ingresa su usuario o su correo institucional. La respuesta en pantalla es la misma exista o no
    /// la cuenta, para no revelar qué cuentas existen.
    /// </summary>
    public SolicitudRecuperacion Solicitar(string? identificador, string urlBase, string? ip)
    {
        var valor = SeguridadUtil.Texto(identificador);
        if (valor == "")
        {
            return new(true);
        }
        var usuario = valor.Contains('@')
            ? usuarios.BuscarPorEmail(valor)
            : usuarios.BuscarPorId(valor.ToLowerInvariant());
        if (usuario == null)
        {
            Auditar(null, Operacion, "FALLIDO", "Identificador no registrado: " + valor, ip);
            return new(true);
        }
        if (usuario.CodigoEstado == EstadoCuenta.Inactivo)
        {
            Auditar(usuario.CodigoUsuario, Operacion, "DENEGADO", "Cuenta desactivada", ip);
            return new(true);
        }
        var ahora = DateTime.Now;
        if (tokens.ContarDesde(usuario.CodigoUsuario, ahora.AddHours(-HorasVentana)) >= MaxSolicitudes)
        {
            Auditar(usuario.CodigoUsuario, Operacion, "DENEGADO",
                $"Se superó el límite de {MaxSolicitudes} enlaces en {HorasVentana} horas", ip);
            return new(false);
        }

        var token = new TokenRecuperacion
        {
            CodigoUsuario = usuario.CodigoUsuario,
            Token = SeguridadUtil.GenerarToken(),
            FechaCreacion = ahora,
            FechaExpiracion = ahora.AddMinutes(_minutosVigencia)
        };
        tokens.Insertar(token);

        var enlace = $"{urlBase}/restablecer-password?token={token.Token}";
        var destino = empleados.BuscarPorId(usuario.CodigoEmpleado)?.Email ?? "";
        var enviado = EnviarCorreo(destino, usuario.CodigoUsuario, enlace);
        Auditar(usuario.CodigoUsuario, Operacion, "SOLICITADO",
            (enviado ? "Enlace enviado a " : "Enlace generado (correo no configurado) para ") + destino, ip);
        return new(true, _mostrarEnlace ? enlace : null);
    }

    public bool TokenValido(string? token) => BuscarTokenValido(token) != null;

    /// <summary>Devuelve null si se cambió la contraseña o el mensaje de error.</summary>
    public string? Restablecer(string? token, string? password, string? confirmacion, string? ip)
    {
        if (BuscarTokenValido(token) is not { } valido)
        {
            return "El enlace no es válido o ya venció. Solicite uno nuevo.";
        }
        if (password == null || password != confirmacion)
        {
            return "Las contraseñas no coinciden.";
        }
        if (SeguridadUtil.ValidarPolitica(password) is { } error)
        {
            return error;
        }
        var (recuperacion, usuario) = valido;
        if (SeguridadUtil.Coincide(password, usuario.Password))
        {
            return "La nueva contraseña debe ser diferente a la anterior.";
        }
        usuario.Password = SeguridadUtil.Sha256(password);
        usuario.FechaModificacion = DateTime.Now;
        usuario.IntentosFallidos = 0;
        usuario.CodigoEstado = EstadoCuenta.Activo; // desbloquea la cuenta si estaba bloqueada
        recuperacion.Usado = true;
        usuarios.Guardar(usuario);
        tokens.Guardar(recuperacion);
        Auditar(usuario.CodigoUsuario, "RESTABLECER CONTRASEÑA", "EXITOSO",
            "Contraseña cambiada con enlace de recuperación", ip);
        return null;
    }

    /// <summary>El enlace sirve si no se usó, no venció y la cuenta no está desactivada.</summary>
    private (TokenRecuperacion Token, Usuario Usuario)? BuscarTokenValido(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)
            || tokens.BuscarPorToken(token.Trim()) is not { Usado: false } encontrado
            || encontrado.FechaExpiracion <= DateTime.Now
            || usuarios.BuscarPorId(encontrado.CodigoUsuario) is not { } usuario
            || usuario.CodigoEstado == EstadoCuenta.Inactivo)
        {
            return null;
        }
        return (encontrado, usuario);
    }

    private bool EnviarCorreo(string destino, string codigoUsuario, string enlace)
    {
        var emisor = config["Correo:Usuario"];
        if (string.IsNullOrWhiteSpace(emisor))
        {
            log.LogInformation("[SIGH] Enlace de recuperación para {Usuario} ({Destino}): {Enlace}", codigoUsuario,
                destino, enlace);
            return false;
        }
        try
        {
            using var cliente = new SmtpClient(config["Correo:Host"], config.GetValue("Correo:Puerto", 587))
            {
                EnableSsl = true,
                Timeout = 15000,
                Credentials = new NetworkCredential(emisor, config["Correo:Password"])
            };
            using var mensaje = new MailMessage(emisor, destino, "SIGH - Restablecer contraseña",
                CorreoHtml(codigoUsuario, enlace)) { IsBodyHtml = true };
            cliente.Send(mensaje);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or FormatException or ArgumentException)
        {
            log.LogWarning("[SIGH] No se pudo enviar el correo ({Error}). Enlace de recuperación para {Usuario}: {Enlace}",
                ex.Message, codigoUsuario, enlace);
            return false;
        }
    }

    private string CorreoHtml(string codigoUsuario, string enlace) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;background:#eef3f9;padding:28px">
          <div style="max-width:560px;margin:auto;background:#fff;border-radius:10px;overflow:hidden;border:1px solid #d6e0ec">
            <div style="background:#0b3d75;color:#fff;padding:20px 26px">
              <div style="font-size:20px;font-weight:700">SIGH · Hospital General Monster Salud</div>
              <div style="font-size:12px;opacity:.8">Sistema Integral de Gestión Hospitalaria</div>
            </div>
            <div style="padding:26px;color:#1f2d3d;line-height:1.6">
              <h2 style="margin-top:0;color:#0b3d75">Restablecer contraseña</h2>
              <p>Se solicitó restablecer la contraseña del usuario <b>{codigoUsuario}</b>.</p>
              <p>El enlace vence en <b>{_minutosVigencia} minutos</b> y solo puede usarse una vez.</p>
              <p style="text-align:center;margin:26px 0">
                <a href="{enlace}" style="background:#0b5cad;color:#fff;padding:12px 22px;border-radius:6px;text-decoration:none;font-weight:600">Restablecer contraseña</a>
              </p>
              <p style="font-size:12px;color:#5b6b7c">Si usted no lo solicitó, ignore este correo. El SIGH nunca le pedirá su contraseña.</p>
            </div>
          </div>
        </div>
        """;

    private void Auditar(string? usuario, string operacion, string resultado, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Seguridad, usuario, operacion, resultado, detalle, ip);
}
