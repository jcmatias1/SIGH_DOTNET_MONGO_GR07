namespace Ec.Edu.Monster.G07.Logingr07.Config;

/// <summary>
/// Control de acceso de cada petición (RF-SEG-003, RF-SEG-004, RF-AUD-004):
/// 1) exige una sesión iniciada; si expiró, regresa al login;
/// 2) si la ruta pertenece a una opción (XEOPC_URL), verifica que algún perfil vigente del usuario tenga esa
///    opción. Así, escribir la URL directamente tampoco salta los permisos.
/// </summary>
public class SeguridadMiddleware(RequestDelegate siguiente, MenuServicio menu, AuditoriaServicio auditoria,
    AlmacenSesiones sesiones)
{
    public const string RutaDenegado = "/acceso-denegado";

    private const string ClaveUsuario = "usuarioSesion";
    private const string ClaveOpcion = "opcionDenegada";

    private static readonly HashSet<string> RutasPublicas = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "/", "/login", "/logout", "/recuperar-password", "/restablecer-password", "/error", "/favicon.ico"
    };

    public async Task InvokeAsync(HttpContext contexto)
    {
        var peticion = contexto.Request;
        if (RutasPublicas.Contains(peticion.Path.Value ?? ""))
        {
            await siguiente(contexto);
            return;
        }

        // Las páginas protegidas no se guardan en caché: tras cerrar sesión, «Atrás» no las muestra.
        contexto.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        contexto.Response.Headers.Pragma = "no-cache";
        var esApi = peticion.Path.Value!.Contains("/api", StringComparison.OrdinalIgnoreCase);

        var usuario = sesiones.Obtener(contexto);
        if (usuario == null)
        {
            if (esApi)
            {
                await ResponderJson(contexto, StatusCodes.Status401Unauthorized,
                    "Su sesión terminó. Inicie sesión nuevamente.");
            }
            else
            {
                contexto.Response.Redirect(peticion.PathBase
                    + (AlmacenSesiones.TraeSesion(contexto) ? "/login?expirada" : "/login"));
            }
            return;
        }
        contexto.Items[ClaveUsuario] = usuario;

        var opcion = menu.OpcionRequerida(peticion.Path);
        if (opcion != null && !menu.TieneOpcion(usuario.CodigoUsuario, opcion.CodigoOpcion))
        {
            auditoria.Registrar(AuditoriaServicio.Seguridad, usuario.CodigoUsuario, "ACCESO DENEGADO", "DENEGADO",
                $"{peticion.Method} {peticion.Path} requiere la opción {opcion.CodigoOpcion}",
                SeguridadUtil.IpCliente(contexto));
            if (esApi)
            {
                await ResponderJson(contexto, StatusCodes.Status403Forbidden,
                    "Su perfil no tiene permiso para esta operación.");
                return;
            }
            contexto.Items[ClaveOpcion] = opcion.DescripcionOpcion;
            peticion.Path = RutaDenegado; // muestra la página de acceso denegado sin cambiar la URL
        }
        await siguiente(contexto);
    }

    /// <summary>Usuario autenticado de la petición actual (solo en rutas protegidas).</summary>
    public static UsuarioSesion Usuario(HttpContext contexto) => (UsuarioSesion)contexto.Items[ClaveUsuario]!;

    public static string? OpcionDenegada(HttpContext contexto) => contexto.Items[ClaveOpcion] as string;

    private static Task ResponderJson(HttpContext contexto, int estado, string mensaje)
    {
        contexto.Response.StatusCode = estado;
        return contexto.Response.WriteAsJsonAsync(new { mensaje });
    }
}
