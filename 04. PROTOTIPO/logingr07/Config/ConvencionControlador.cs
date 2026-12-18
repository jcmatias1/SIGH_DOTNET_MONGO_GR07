using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Ec.Edu.Monster.G07.Logingr07.Config;

/// <summary>Quita el sufijo «Controlador» para que LoginControlador busque sus vistas en Views/Login.</summary>
public class ConvencionControlador : IControllerModelConvention
{
    private const string Sufijo = "Controlador";

    public void Apply(ControllerModel controller)
    {
        if (controller.ControllerName.EndsWith(Sufijo, StringComparison.Ordinal))
        {
            controller.ControllerName = controller.ControllerName[..^Sufijo.Length];
        }
    }
}
