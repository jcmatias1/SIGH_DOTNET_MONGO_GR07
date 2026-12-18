using Microsoft.AspNetCore.Mvc;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>API de Usuarios.cshtml (ECUD2). Solo responde a perfiles con la opción S001.</summary>
[Route("/seguridad/usuarios/api")]
public class UsuarioApiControlador(UsuarioServicio usuarios) : ApiControladorBase
{
    [HttpGet]
    public List<UsuarioDTO> Listar() => usuarios.Listar();

    [HttpGet("{codigo}")]
    public UsuarioDetalleDTO Detalle(string codigo) => usuarios.Detalle(codigo);

    [HttpGet("empleados")]
    public List<EmpleadoDTO> EmpleadosSinCuenta() => usuarios.EmpleadosSinCuenta();

    [HttpGet("perfiles")]
    public List<CatalogoDTO> Perfiles() => usuarios.Perfiles();

    [HttpPost]
    public IActionResult Crear(UsuarioFormDTO datos) => Creado(usuarios.Crear(datos, Actor, Ip));

    [HttpPut("{codigo}")]
    public UsuarioDTO Actualizar(string codigo, UsuarioFormDTO datos) => usuarios.Actualizar(codigo, datos, Actor, Ip);

    /// <summary>accion: desactivar | activar | desbloquear</summary>
    [HttpPatch("{codigo}/{accion}")]
    public UsuarioDTO CambiarEstado(string codigo, string accion) => usuarios.CambiarEstado(codigo, accion, Actor, Ip);
}

/// <summary>API de Perfiles.cshtml (opción S002): CRUD de perfiles y asignación o retiro de sus opciones.</summary>
[Route("/seguridad/perfiles/api")]
public class PerfilApiControlador(PerfilServicio perfiles) : ApiControladorBase
{
    [HttpGet]
    public List<PerfilDTO> Listar() => perfiles.Listar();

    [HttpPost]
    public IActionResult Crear(PerfilFormDTO datos) => Creado(perfiles.Crear(datos, Actor, Ip));

    [HttpPut("{perfil}")]
    public object Actualizar(string perfil, PerfilFormDTO datos)
    {
        perfiles.Actualizar(perfil, datos, Actor, Ip);
        return Mensaje("Perfil actualizado");
    }

    [HttpDelete("{perfil}")]
    public object Eliminar(string perfil)
    {
        perfiles.Eliminar(perfil, Actor, Ip);
        return Mensaje("Perfil eliminado");
    }

    [HttpPost("{perfil}/opciones/{opcion}")]
    public object Asignar(string perfil, string opcion)
    {
        perfiles.Asignar(perfil, opcion, Actor, Ip);
        return Mensaje("Opción asignada");
    }

    [HttpDelete("{perfil}/opciones/{opcion}")]
    public object Revocar(string perfil, string opcion)
    {
        perfiles.Revocar(perfil, opcion, Actor, Ip);
        return Mensaje("Opción revocada");
    }
}

/// <summary>API de Auditoria.cshtml (opción S003). Solo lectura (RF-AUD-003).</summary>
[Route("/seguridad/auditoria/api")]
public class AuditoriaApiControlador(AuditoriaServicio auditoria) : ApiControladorBase
{
    [HttpGet]
    public List<AuditoriaDTO> Listar() => auditoria.ListarRecientes();
}
