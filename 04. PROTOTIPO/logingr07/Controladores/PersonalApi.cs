using Microsoft.AspNetCore.Mvc;

namespace Ec.Edu.Monster.G07.Logingr07.Controladores;

/// <summary>API de Departamentos.cshtml (opción P001).</summary>
[Route("/personal/departamentos/api")]
public class DepartamentoApiControlador(DepartamentoServicio departamentos) : ApiControladorBase
{
    [HttpGet]
    public List<DepartamentoFilaDTO> Listar() => departamentos.Listar();

    [HttpPost]
    public IActionResult Crear(DepartamentoFormDTO datos) => Creado(departamentos.Crear(datos, Actor, Ip));

    [HttpPut("{codigo}")]
    public object Actualizar(string codigo, DepartamentoFormDTO datos)
    {
        departamentos.Actualizar(codigo, datos, Actor, Ip);
        return Mensaje("Departamento actualizado");
    }

    [HttpDelete("{codigo}")]
    public object Eliminar(string codigo)
    {
        departamentos.Eliminar(codigo, Actor, Ip);
        return Mensaje("Departamento eliminado");
    }
}

/// <summary>API de Cargos.cshtml (opción P002): CRUD de cargos y combo de departamentos.</summary>
[Route("/personal/cargos/api")]
public class CargoApiControlador(CargoServicio cargos) : ApiControladorBase
{
    [HttpGet]
    public List<CargoDTO> Listar() => cargos.Listar();

    [HttpGet("departamentos")]
    public List<CatalogoDTO> Departamentos() => cargos.Departamentos();

    [HttpPost]
    public IActionResult Crear(CargoFormDTO datos) => Creado(cargos.Crear(datos, Actor, Ip));

    [HttpPut("{departamento}/{cargo}")]
    public object Actualizar(string departamento, string cargo, CargoFormDTO datos)
    {
        cargos.Actualizar(departamento, cargo, datos, Actor, Ip);
        return Mensaje("Cargo actualizado");
    }

    [HttpDelete("{departamento}/{cargo}")]
    public object Eliminar(string departamento, string cargo)
    {
        cargos.Eliminar(departamento, cargo, Actor, Ip);
        return Mensaje("Cargo eliminado");
    }
}

/// <summary>API de Empleados.cshtml (opción P003). DELETE hace borrado lógico.</summary>
[Route("/personal/empleados/api")]
public class EmpleadoApiControlador(EmpleadoServicio empleados, CargoServicio cargos) : ApiControladorBase
{
    [HttpGet]
    public List<EmpleadoFichaDTO> Listar() => empleados.Listar();

    /// <summary>Combos del formulario y el código que tendrá el próximo empleado.</summary>
    [HttpGet("catalogos")]
    public object Catalogos() => new
    {
        generos = empleados.Generos(),
        estadosCiviles = empleados.EstadosCiviles(),
        tiposSangre = empleados.TiposSangre(),
        niveles = empleados.Niveles(),
        parentescos = empleados.Parentescos(),
        cargos = cargos.Listar(),
        siguienteCodigo = empleados.SiguienteCodigo()
    };

    [HttpPost]
    public IActionResult Crear(EmpleadoFormDTO datos) => Creado(empleados.Crear(datos, Actor, Ip));

    [HttpPut("{codigo}")]
    public object Actualizar(string codigo, EmpleadoFormDTO datos)
    {
        empleados.Actualizar(codigo, datos, Actor, Ip);
        return Mensaje("Empleado actualizado");
    }

    [HttpDelete("{codigo}")]
    public object Borrar(string codigo)
    {
        empleados.Borrar(codigo, Actor, Ip);
        return Mensaje("Empleado desactivado");
    }
}
