using Microsoft.AspNetCore.Mvc;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>Caso de uso ECUD1: Iniciar sesión, menú principal y Cerrar sesión.</summary>
public class LoginControlador(AutenticacionServicio autenticacion, AlmacenSesiones sesiones) : Controller
{
    [HttpGet("/")]
    public IActionResult Raiz() => Redirect(sesiones.Obtener(HttpContext) != null ? "~/inicio" : "~/login");

    /// <summary>Paso 1: el sistema muestra el formulario con los campos usuario y contraseña.</summary>
    [HttpGet("/login")]
    public IActionResult MostrarLogin()
    {
        if (sesiones.Obtener(HttpContext) != null)
        {
            return Redirect("~/inicio");
        }
        if (Request.Query.ContainsKey("expirada"))
        {
            ViewData["Aviso"] = "Su sesión se cerró por inactividad. Inicie sesión nuevamente.";
        }
        else if (Request.Query.ContainsKey("salir"))
        {
            ViewData["Info"] = "Cerró sesión correctamente.";
        }
        else if (Request.Query.ContainsKey("restablecida"))
        {
            ViewData["Info"] = "Su contraseña fue actualizada. Ya puede iniciar sesión.";
        }
        return View("Login");
    }

    /// <summary>Paso 2: valida credenciales y estado; si es correcto crea la sesión y registra el acceso.</summary>
    [HttpPost("/login")]
    public IActionResult IniciarSesion([FromForm] string? codigoUsuario, [FromForm] string? password)
    {
        var resultado = autenticacion.Autenticar(codigoUsuario, password, SeguridadUtil.IpCliente(HttpContext));
        if (resultado.Usuario == null)
        {
            ViewData["Error"] = resultado.Mensaje;
            ViewData["TipoError"] = resultado.Tipo;
            ViewData["CodigoUsuario"] = codigoUsuario;
            return View("Login");
        }
        sesiones.Iniciar(HttpContext, resultado.Usuario);
        return Redirect("~/bienvenida");
    }

    [HttpGet("/bienvenida")]
    public IActionResult Bienvenida() => View("LoginExitoso", SeguridadMiddleware.Usuario(HttpContext));

    /// <summary>Paso 3: menú con los módulos habilitados para el rol del usuario.</summary>
    [HttpGet("/inicio")]
    public IActionResult Inicio()
    {
        var usuario = SeguridadMiddleware.Usuario(HttpContext);
        return View("Inicio", autenticacion.UltimasSesiones(usuario.CodigoUsuario).ConvertAll(s => new SesionFila(
            UsuarioSesion.Texto(s.FechaInicio),
            s.FechaFin is { } fin ? UsuarioSesion.Texto(fin) : "En curso",
            s.DireccionIp ?? "—", s.EstadoSesion, s.CodigoSesion == usuario.CodigoSesion)));
    }

    /// <summary>CERRAR SESIÓN: finaliza la sesión, registra el evento y vuelve al login.</summary>
    [HttpPost("/logout")]
    public IActionResult CerrarSesion()
    {
        sesiones.Cerrar(HttpContext);
        return Redirect("~/login?salir");
    }

    [HttpGet("/logout")]
    public IActionResult LogoutGet() => Redirect("~/inicio");
}
