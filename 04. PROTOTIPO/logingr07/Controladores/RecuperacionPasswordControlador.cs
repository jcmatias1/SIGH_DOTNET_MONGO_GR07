using Microsoft.AspNetCore.Mvc;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>Flujo alterno RECUPERAR CONTRASEÑA del ECUD1 (RF-SEG-005).</summary>
public class RecuperacionPasswordControlador(RecuperacionPasswordServicio recuperacion) : Controller
{
    [HttpGet("/recuperar-password")]
    public IActionResult MostrarRecuperacion() => View("RecuperarPassword");

    [HttpPost("/recuperar-password")]
    public IActionResult Solicitar([FromForm] string? identificador)
    {
        var urlBase = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var solicitud = recuperacion.Solicitar(identificador, urlBase, SeguridadUtil.IpCliente(HttpContext));
        if (solicitud.Permitida)
        {
            ViewData["Mensaje"] = "Si los datos corresponden a una cuenta habilitada, enviamos un enlace temporal a su "
                + "correo institucional. Revise su bandeja de entrada.";
            ViewData["EnlaceDemo"] = solicitud.EnlaceDemo;
        }
        else
        {
            ViewData["Error"] = "Se enviaron demasiados enlaces de recuperación. Intente nuevamente más tarde.";
        }
        ViewData["Identificador"] = identificador;
        return View("RecuperarPassword");
    }

    [HttpGet("/restablecer-password")]
    public IActionResult MostrarRestablecer([FromQuery] string? token) => VistaRestablecer(token);

    [HttpPost("/restablecer-password")]
    public IActionResult Restablecer([FromForm] string? token, [FromForm] string? password,
        [FromForm] string? confirmacion)
    {
        var error = recuperacion.Restablecer(token, password, confirmacion, SeguridadUtil.IpCliente(HttpContext));
        if (error == null)
        {
            return Redirect("~/login?restablecida");
        }
        ViewData["Error"] = error;
        return VistaRestablecer(token);
    }

    private ViewResult VistaRestablecer(string? token)
    {
        ViewData["Token"] = token;
        ViewData["TokenValido"] = recuperacion.TokenValido(token);
        return View("RestablecerPassword");
    }
}
