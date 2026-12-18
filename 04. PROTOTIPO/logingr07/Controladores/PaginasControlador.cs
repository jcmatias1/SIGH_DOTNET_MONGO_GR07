using Microsoft.AspNetCore.Mvc;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>
/// Páginas de los sistemas SEGURIDAD y PERSONAL. El permiso de cada una lo verifica el SeguridadMiddleware
/// antes de llegar aquí; los datos los pide cada página a su API.
/// </summary>
public class PaginasControlador : Controller
{
    [HttpGet("/seguridad/usuarios")]
    public IActionResult Usuarios() => View();

    [HttpGet("/seguridad/perfiles")]
    public IActionResult Perfiles() => View();

    [HttpGet("/seguridad/auditoria")]
    public IActionResult Auditoria() => View();

    [HttpGet("/personal/departamentos")]
    public IActionResult Departamentos() => View();

    [HttpGet("/personal/cargos")]
    public IActionResult Cargos() => View();

    [HttpGet("/personal/empleados")]
    public IActionResult Empleados() => View();

    /// <summary>Destino interno del SeguridadMiddleware cuando el perfil no tiene la opción.</summary>
    [Route(SeguridadMiddleware.RutaDenegado)]
    public IActionResult AccesoDenegado()
    {
        if (SeguridadMiddleware.OpcionDenegada(HttpContext) is not { } opcion)
        {
            return Redirect("~/inicio");
        }
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("AccesoDenegado", model: opcion);
    }
}
