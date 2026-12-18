using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// CRUD de departamentos (opción P001). Los cargos (P002) se crean dentro de un departamento, por eso no se
/// elimina un departamento que tenga cargos o empleados.
/// </summary>
public class DepartamentoServicio(DepartamentoRepositorio departamentos, CargoRepositorio cargos,
    EmpleadoRepositorio empleados, AuditoriaServicio auditoria)
{
    public List<DepartamentoFilaDTO> Listar() => departamentos.TodosOrdenados(d => d.Descripcion)
        .ConvertAll(d => new DepartamentoFilaDTO(d.CodigoDepartamento, d.Descripcion,
            cargos.ContarPorDepartamento(d.CodigoDepartamento),
            empleados.ContarPorDepartamento(d.CodigoDepartamento)));

    /// <summary>CREATE: registra un departamento nuevo.</summary>
    public DepartamentoFilaDTO Crear(DepartamentoFormDTO datos, string actor, string? ip)
    {
        var codigo = SeguridadUtil.Texto(datos.CodigoDepartamento).ToUpperInvariant();
        if (!Regex.IsMatch(codigo, "^[A-Z]{3}$"))
        {
            throw new ReglaNegocioException("El código del departamento debe tener exactamente 3 letras. Ejemplo: LAB.");
        }
        if (departamentos.ExistePorId(codigo))
        {
            throw new ReglaNegocioException($"Ya existe un departamento con el código {codigo}.");
        }
        var descripcion = ValidarDescripcion(datos.Descripcion, "departamento");
        if (departamentos.ExisteDescripcion(descripcion))
        {
            throw new ReglaNegocioException($"Ya existe un departamento llamado «{descripcion}».");
        }
        departamentos.Insertar(new Departamento { CodigoDepartamento = codigo, Descripcion = descripcion });
        Auditar(actor, "CREAR DEPARTAMENTO", $"Se creó el departamento {codigo} - {descripcion}", ip);
        return new DepartamentoFilaDTO(codigo, descripcion, 0, 0);
    }

    /// <summary>UPDATE: solo cambia la descripción; el código es la clave y no cambia.</summary>
    public void Actualizar(string codigoDepartamento, DepartamentoFormDTO datos, string actor, string? ip)
    {
        var departamento = Buscar(codigoDepartamento);
        var descripcion = ValidarDescripcion(datos.Descripcion, "departamento");
        if (departamentos.ExisteDescripcion(descripcion, departamento.CodigoDepartamento))
        {
            throw new ReglaNegocioException($"Ya existe otro departamento llamado «{descripcion}».");
        }
        var anterior = departamento.Descripcion;
        departamento.Descripcion = descripcion;
        departamentos.Guardar(departamento);
        Auditar(actor, "MODIFICAR DEPARTAMENTO",
            $"Departamento {departamento.CodigoDepartamento}: «{anterior}» -> «{descripcion}»", ip);
    }

    /// <summary>DELETE: solo si el departamento no tiene cargos ni empleados.</summary>
    public void Eliminar(string codigoDepartamento, string actor, string? ip)
    {
        var departamento = Buscar(codigoDepartamento);
        var codigo = departamento.CodigoDepartamento;
        var totalCargos = cargos.ContarPorDepartamento(codigo);
        if (totalCargos > 0)
        {
            throw new ReglaNegocioException(
                $"No se puede eliminar: el departamento tiene {totalCargos} cargo(s). Elimine primero sus cargos.");
        }
        var totalEmpleados = empleados.ContarPorDepartamento(codigo);
        if (totalEmpleados > 0)
        {
            throw new ReglaNegocioException(
                $"No se puede eliminar: el departamento tiene {totalEmpleados} empleado(s) asignado(s).");
        }
        departamentos.Eliminar(departamento);
        Auditar(actor, "ELIMINAR DEPARTAMENTO", $"Se eliminó el departamento {codigo} - {departamento.Descripcion}", ip);
    }

    /// <summary>Regla común de las descripciones de departamentos y cargos.</summary>
    internal static string ValidarDescripcion(string? descripcion, string entidad)
    {
        var valor = SeguridadUtil.TextoSimple(descripcion);
        if (valor.Length < 3)
        {
            throw new ReglaNegocioException($"La descripción del {entidad} es obligatoria (mínimo 3 caracteres).");
        }
        if (valor.Length > 60)
        {
            throw new ReglaNegocioException($"La descripción del {entidad} no puede superar 60 caracteres.");
        }
        if (!Regex.IsMatch(valor, @"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ /.\-]+$"))
        {
            throw new ReglaNegocioException(
                $"La descripción del {entidad} solo admite letras, espacios y los signos / . -");
        }
        return valor;
    }

    private Departamento Buscar(string codigo) =>
        departamentos.BuscarPorId(SeguridadUtil.Texto(codigo).ToUpperInvariant())
        ?? throw new ReglaNegocioException("El departamento no existe.");

    private void Auditar(string actor, string operacion, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Personal, actor, operacion, "EXITOSO", detalle, ip);
}
