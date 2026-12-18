using MongoDB.Driver;

namespace Ec.Edu.Monster.G07.Logingr07.Repositorio;

public class DepartamentoRepositorio(MongoContexto mongo) : RepositorioMongo<Departamento>(mongo)
{
    /// <summary>¿Hay otro departamento con esa descripción? «exceptoCodigo» excluye al que se está editando.</summary>
    public bool ExisteDescripcion(string descripcion, string? exceptoCodigo = null) =>
        Coleccion.Find(IgualSinMayusculas(d => d.Descripcion, descripcion)
            & Filtro.Ne(d => d.CodigoDepartamento, exceptoCodigo)).Any();
}

public class CargoRepositorio(MongoContexto mongo) : RepositorioMongo<Cargo>(mongo)
{
    public long ContarPorDepartamento(string codigoDepartamento) =>
        Coleccion.CountDocuments(c => c.Id.CodigoDepartamento == codigoDepartamento);

    /// <summary>Evita dos cargos con el mismo nombre dentro de un departamento.</summary>
    public bool ExisteDescripcion(string codigoDepartamento, string descripcion, string? exceptoCargo = null) =>
        Coleccion.Find(Filtro.Eq(c => c.Id.CodigoDepartamento, codigoDepartamento)
            & IgualSinMayusculas(c => c.Descripcion, descripcion)
            & Filtro.Ne(c => c.Id.CodigoCargo, exceptoCargo)).Any();
}

public class EmpleadoRepositorio(MongoContexto mongo) : RepositorioMongo<Empleado>(mongo)
{
    public long ContarPorDepartamento(string codigoDepartamento) =>
        Coleccion.CountDocuments(e => e.CodigoDepartamento == codigoDepartamento);

    public long ContarPorCargo(CargoId cargo) =>
        Coleccion.CountDocuments(Filtro.Eq(e => e.CodigoDepartamento, cargo.CodigoDepartamento)
            & Filtro.Eq(e => e.CodigoCargo, cargo.CodigoCargo));

    public List<Empleado> TodosPorNombre() =>
        Coleccion.Find(Filtro.Empty).SortBy(e => e.Apellidos).ThenBy(e => e.Nombres).ToList();

    public string? UltimoCodigo() =>
        Coleccion.Find(Filtro.Empty).SortByDescending(e => e.CodigoEmpleado).FirstOrDefault()?.CodigoEmpleado;

    public bool ExisteCedula(string cedula, string exceptoCodigo) =>
        Coleccion.Find(e => e.Cedula == cedula && e.CodigoEmpleado != exceptoCodigo).Any();

    public bool ExisteEmail(string email, string exceptoCodigo) =>
        Coleccion.Find(IgualSinMayusculas(e => e.Email, email) & Filtro.Ne(e => e.CodigoEmpleado, exceptoCodigo)).Any();

    public List<string> CodigosPorEmail(string email) =>
        Coleccion.Find(IgualSinMayusculas(e => e.Email, email)).ToList().ConvertAll(e => e.CodigoEmpleado);
}

public class DatoAcademicoRepositorio(MongoContexto mongo) : RepositorioMongo<DatoAcademico>(mongo)
{
    public void BorrarDeEmpleado(string codigoEmpleado) =>
        Coleccion.DeleteMany(a => a.CodigoEmpleado == codigoEmpleado);
}

public class FamiliarRepositorio(MongoContexto mongo) : RepositorioMongo<Familiar>(mongo)
{
    public void BorrarDeEmpleado(string codigoEmpleado) =>
        Coleccion.DeleteMany(f => f.CodigoEmpleado == codigoEmpleado);
}
