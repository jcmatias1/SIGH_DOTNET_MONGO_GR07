using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// CRUD de cargos del personal (opción P002). Cada cargo pertenece a un departamento; su clave es
/// departamento + código. Todas las operaciones quedan auditadas en el módulo PERSONAL.
/// </summary>
public class CargoServicio(CargoRepositorio cargos, DepartamentoRepositorio departamentos,
    EmpleadoRepositorio empleados, AuditoriaServicio auditoria)
{
    /// <summary>Todos los cargos, ordenados por departamento y descripción.</summary>
    public List<CargoDTO> Listar()
    {
        var nombres = departamentos.Todos().ToDictionary(d => d.CodigoDepartamento, d => d.Descripcion);
        return cargos.Todos()
            .Select(c => new CargoDTO(c.Id.CodigoCargo, c.Descripcion, c.Id.CodigoDepartamento,
                nombres.GetValueOrDefault(c.CodigoDepartamento, c.CodigoDepartamento), empleados.ContarPorCargo(c.Id)))
            .OrderBy(c => c.Departamento, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Descripcion, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public List<CatalogoDTO> Departamentos() => departamentos.TodosOrdenados(d => d.Descripcion)
        .ConvertAll(d => new CatalogoDTO(d.CodigoDepartamento, d.Descripcion));

    /// <summary>CREATE: registra un cargo nuevo dentro de un departamento.</summary>
    public CargoDTO Crear(CargoFormDTO datos, string actor, string? ip)
    {
        var codigo = SeguridadUtil.Texto(datos.CodigoCargo).ToUpperInvariant();
        if (!Regex.IsMatch(codigo, "^[A-Z]{3}$"))
        {
            throw new ReglaNegocioException("El código del cargo debe tener exactamente 3 letras. Ejemplo: MED.");
        }
        var codigoDepartamento = SeguridadUtil.Texto(datos.CodigoDepartamento).ToUpperInvariant();
        if (codigoDepartamento == "")
        {
            throw new ReglaNegocioException("Seleccione el departamento del cargo.");
        }
        var departamento = departamentos.BuscarPorId(codigoDepartamento)
            ?? throw new ReglaNegocioException("El departamento seleccionado no existe.");
        var id = new CargoId(codigoDepartamento, codigo);
        if (cargos.ExistePorId(id))
        {
            throw new ReglaNegocioException(
                $"Ya existe el cargo {codigo} en el departamento {departamento.Descripcion}.");
        }
        var descripcion = DepartamentoServicio.ValidarDescripcion(datos.Descripcion, "cargo");
        if (cargos.ExisteDescripcion(codigoDepartamento, descripcion))
        {
            throw new ReglaNegocioException(
                $"Ya existe un cargo llamado «{descripcion}» en el departamento {departamento.Descripcion}.");
        }
        cargos.Insertar(new Cargo { Id = id, CodigoDepartamento = codigoDepartamento, Descripcion = descripcion });
        Auditar(actor, "CREAR CARGO", $"Se creó el cargo {codigoDepartamento}/{codigo} - {descripcion} "
            + $"(departamento {departamento.Descripcion})", ip);
        return new CargoDTO(codigo, descripcion, codigoDepartamento, departamento.Descripcion, 0);
    }

    /// <summary>UPDATE: solo cambia la descripción; departamento y código forman la clave y no cambian.</summary>
    public void Actualizar(string codigoDepartamento, string codigoCargo, CargoFormDTO datos, string actor, string? ip)
    {
        var cargo = Buscar(codigoDepartamento, codigoCargo);
        var id = cargo.Id;
        var descripcion = DepartamentoServicio.ValidarDescripcion(datos.Descripcion, "cargo");
        if (cargos.ExisteDescripcion(id.CodigoDepartamento, descripcion, id.CodigoCargo))
        {
            throw new ReglaNegocioException(
                $"Ya existe otro cargo llamado «{descripcion}» en el departamento {NombreDepartamento(cargo)}.");
        }
        var anterior = cargo.Descripcion;
        cargo.Descripcion = descripcion;
        cargos.Guardar(cargo);
        Auditar(actor, "MODIFICAR CARGO",
            $"Cargo {id.CodigoDepartamento}/{id.CodigoCargo}: «{anterior}» -> «{descripcion}»", ip);
    }

    /// <summary>DELETE: elimina el cargo solo si ningún empleado lo tiene asignado.</summary>
    public void Eliminar(string codigoDepartamento, string codigoCargo, string actor, string? ip)
    {
        var cargo = Buscar(codigoDepartamento, codigoCargo);
        var id = cargo.Id;
        var total = empleados.ContarPorCargo(id);
        if (total > 0)
        {
            throw new ReglaNegocioException($"No se puede eliminar: el cargo está asignado a {total} empleado(s).");
        }
        cargos.Eliminar(cargo);
        Auditar(actor, "ELIMINAR CARGO", $"Se eliminó el cargo {id.CodigoDepartamento}/{id.CodigoCargo} - "
            + $"{cargo.Descripcion} (departamento {NombreDepartamento(cargo)})", ip);
    }

    private string NombreDepartamento(Cargo cargo) =>
        departamentos.BuscarPorId(cargo.CodigoDepartamento)?.Descripcion ?? cargo.CodigoDepartamento;

    private Cargo Buscar(string codigoDepartamento, string codigoCargo) =>
        cargos.BuscarPorId(new CargoId(SeguridadUtil.Texto(codigoDepartamento).ToUpperInvariant(),
            SeguridadUtil.Texto(codigoCargo).ToUpperInvariant()))
        ?? throw new ReglaNegocioException("El cargo no existe.");

    private void Auditar(string actor, string operacion, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Personal, actor, operacion, "EXITOSO", detalle, ip);
}
