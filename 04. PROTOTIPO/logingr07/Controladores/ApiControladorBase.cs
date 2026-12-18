using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MongoDB.Driver;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>Base de las API JSON: usuario que hace la operación, su IP y respuestas comunes.</summary>
[ApiController]
[ManejadorErrores]
public abstract class ApiControladorBase : ControllerBase
{
    protected string Actor => SeguridadMiddleware.Usuario(HttpContext).CodigoUsuario;

    protected string? Ip => SeguridadUtil.IpCliente(HttpContext);

    protected static object Mensaje(string mensaje) => new { mensaje };

    protected ObjectResult Creado(object datos) => StatusCode(StatusCodes.Status201Created, datos);
}

/// <summary>Convierte los errores de las API en {"mensaje": "..."} para mostrarlos con SweetAlert2.</summary>
public sealed class ManejadorErroresAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        context.Result = context.Exception switch
        {
            ReglaNegocioException ex => new BadRequestObjectResult(new { mensaje = ex.Message }),
            MongoWriteException { WriteError.Category: ServerErrorCategory.DuplicateKey } =>
                new ConflictObjectResult(new { mensaje = "La operación viola una restricción de la base de datos." }),
            _ => null // los demás errores siguen el manejo normal (500)
        };
    }
}
