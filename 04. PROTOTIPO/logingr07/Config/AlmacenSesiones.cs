using System.Collections.Concurrent;

namespace Ec.Edu.Monster.G07.Logingr07.Config;

/// <summary>
/// Sesiones abiertas en memoria (equivale a HttpSession + SesionListener de la versión Java). ASP.NET Core no
/// avisa cuando una sesión expira, y RF-SEG-004 exige cerrarla en XESES_SESIO y auditarla; por eso este servicio
/// revisa periódicamente la inactividad y, al detener el servidor, cierra las que quedaron abiertas.
/// </summary>
public class AlmacenSesiones(AutenticacionServicio autenticacion, IConfiguration config, ILogger<AlmacenSesiones> log)
    : BackgroundService
{
    private const string Cookie = "SIGH_SESION";

    private sealed class Entrada(UsuarioSesion usuario)
    {
        public UsuarioSesion Usuario { get; } = usuario;
        public DateTime UltimoUso { get; set; } = DateTime.UtcNow;
    }

    private readonly ConcurrentDictionary<string, Entrada> _sesiones = new();

    /// <summary>Tiempo máximo de inactividad.</summary>
    public TimeSpan Duracion { get; } = TimeSpan.FromMinutes(config.GetValue("Sigh:MinutosSesion", 15.0));

    /// <summary>Crea la sesión con un identificador nuevo (evita la fijación de sesión).</summary>
    public void Iniciar(HttpContext contexto, UsuarioSesion usuario)
    {
        Cerrar(contexto);
        var id = SeguridadUtil.GenerarToken();
        _sesiones[id] = new Entrada(usuario);
        contexto.Response.Cookies.Append(Cookie, id, new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = contexto.Request.IsHttps, Path = "/"
        });
    }

    /// <summary>Usuario de la petición, o null si no hay sesión o expiró. Renueva el tiempo de inactividad.</summary>
    public UsuarioSesion? Obtener(HttpContext contexto)
    {
        if (contexto.Request.Cookies[Cookie] is not { } id || !_sesiones.TryGetValue(id, out var entrada))
        {
            return null;
        }
        if (Expirada(entrada))
        {
            Expirar(id);
            return null;
        }
        entrada.UltimoUso = DateTime.UtcNow;
        return entrada.Usuario;
    }

    /// <summary>¿El navegador envió una sesión que ya no existe?</summary>
    public static bool TraeSesion(HttpContext contexto) => contexto.Request.Cookies.ContainsKey(Cookie);

    /// <summary>«Cerrar sesión»: la finaliza con estado C y borra la cookie.</summary>
    public void Cerrar(HttpContext contexto)
    {
        if (contexto.Request.Cookies[Cookie] is not { } id)
        {
            return;
        }
        contexto.Response.Cookies.Delete(Cookie);
        if (_sesiones.TryRemove(id, out var entrada))
        {
            var usuario = entrada.Usuario;
            autenticacion.CerrarSesion(usuario.CodigoSesion, usuario.CodigoUsuario, SeguridadUtil.IpCliente(contexto),
                "C", $"Sesión {usuario.CodigoSesion} cerrada por el usuario");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            while (await reloj.WaitForNextTickAsync(stoppingToken))
            {
                foreach (var (id, _) in _sesiones.Where(s => Expirada(s.Value)))
                {
                    Expirar(id);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // el servidor se está deteniendo
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        foreach (var id in _sesiones.Keys)
        {
            Finalizar(id, "finalizada al detener el servidor");
        }
    }

    private bool Expirada(Entrada entrada) => DateTime.UtcNow - entrada.UltimoUso >= Duracion;

    private void Expirar(string id) => Finalizar(id, $"cerrada por {Duracion.TotalMinutes:0} minutos de inactividad");

    private void Finalizar(string id, string motivo)
    {
        if (!_sesiones.TryRemove(id, out var entrada))
        {
            return;
        }
        var usuario = entrada.Usuario;
        try
        {
            autenticacion.CerrarSesion(usuario.CodigoSesion, usuario.CodigoUsuario, usuario.DireccionIp, "E",
                $"Sesión {usuario.CodigoSesion} {motivo}");
        }
        catch (Exception ex)
        {
            log.LogWarning("[SIGH] No se pudo registrar el fin de la sesión {Sesion}: {Error}", usuario.CodigoSesion,
                ex.Message);
        }
    }
}
