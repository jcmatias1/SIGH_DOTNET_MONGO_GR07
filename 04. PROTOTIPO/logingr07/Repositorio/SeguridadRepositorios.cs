using MongoDB.Driver;

namespace Ec.Edu.Monster.G07.Logingr07.Repositorio;

public class UsuarioRepositorio(MongoContexto mongo, EmpleadoRepositorio empleados) : RepositorioMongo<Usuario>(mongo)
{
    public bool ExisteDeEmpleado(string codigoEmpleado) =>
        Coleccion.Find(u => u.CodigoEmpleado == codigoEmpleado).Any();

    /// <summary>¿El empleado tiene una cuenta en un estado distinto al indicado?</summary>
    public bool ExisteDeEmpleadoConEstadoDistinto(string codigoEmpleado, string codigoEstado) =>
        Coleccion.Find(u => u.CodigoEmpleado == codigoEmpleado && u.CodigoEstado != codigoEstado).Any();

    /// <summary>Usuario cuyo empleado tiene ese correo (recuperación de contraseña).</summary>
    public Usuario? BuscarPorEmail(string email) =>
        Coleccion.Find(Filtro.In(u => u.CodigoEmpleado, empleados.CodigosPorEmail(email))).FirstOrDefault();
}

public class PerfilRepositorio(MongoContexto mongo) : RepositorioMongo<Perfil>(mongo)
{
    public bool ExisteDescripcion(string descripcion, string? exceptoCodigo = null) =>
        Coleccion.Find(IgualSinMayusculas(p => p.DescripcionPerfil, descripcion)
            & Filtro.Ne(p => p.CodigoPerfil, exceptoCodigo)).Any();
}

public class UsuPerRepositorio(MongoContexto mongo) : RepositorioMongo<UsuPer>(mongo)
{
    public List<UsuPer> DeUsuario(string codigoUsuario) =>
        Coleccion.Find(up => up.Id.CodigoUsuario == codigoUsuario).ToList();

    /// <summary>Perfiles vigentes (sin fecha de retiro) de un usuario.</summary>
    public List<UsuPer> VigentesDeUsuario(string codigoUsuario) =>
        Coleccion.Find(up => up.Id.CodigoUsuario == codigoUsuario && up.FechaRetiro == null).ToList();

    /// <summary>Asignaciones (vigentes o históricas) de un perfil.</summary>
    public List<UsuPer> DePerfil(string codigoPerfil) =>
        Coleccion.Find(up => up.Id.CodigoPerfil == codigoPerfil).ToList();
}

public class OpcPerRepositorio(MongoContexto mongo) : RepositorioMongo<OpcPer>(mongo)
{
    public List<OpcPer> VigentesDePerfiles(IEnumerable<string> codigosPerfil) =>
        Coleccion.Find(Filtro.In(op => op.Id.CodigoPerfil, codigosPerfil)
            & Filtro.Eq(op => op.FechaRetiro, null)).ToList();

    /// <summary>Quita la configuración de opciones de un perfil antes de eliminarlo.</summary>
    public void BorrarDePerfil(string codigoPerfil) => Coleccion.DeleteMany(op => op.Id.CodigoPerfil == codigoPerfil);
}

public class OpcionRepositorio(MongoContexto mongo, UsuPerRepositorio usuPer, OpcPerRepositorio opcPer)
    : RepositorioMongo<Opcion>(mongo)
{
    /// <summary>Opciones vigentes de los perfiles vigentes del usuario, ordenadas por sistema y opción.</summary>
    public List<Opcion> Permitidas(string codigoUsuario)
    {
        var perfiles = usuPer.VigentesDeUsuario(codigoUsuario).Select(up => up.Id.CodigoPerfil);
        var opciones = opcPer.VigentesDePerfiles(perfiles).Select(op => op.Id.CodigoOpcion).Distinct();
        return Coleccion.Find(Filtro.In(o => o.CodigoOpcion, opciones))
            .SortBy(o => o.CodigoSistema).ThenBy(o => o.CodigoOpcion).ToList();
    }
}

public class SesionRepositorio(MongoContexto mongo) : RepositorioMongo<Sesion>(mongo)
{
    /// <summary>Las 5 sesiones más recientes del usuario.</summary>
    public List<Sesion> Ultimas(string codigoUsuario) =>
        Coleccion.Find(s => s.CodigoUsuario == codigoUsuario).SortByDescending(s => s.FechaInicio).Limit(5).ToList();
}

public class AuditoriaRepositorio(MongoContexto mongo) : RepositorioMongo<Auditoria>(mongo)
{
    public List<Auditoria> Recientes(int maximo) =>
        Coleccion.Find(Filtro.Empty).SortByDescending(a => a.FechaHora).Limit(maximo).ToList();
}

public class TokenRecuperacionRepositorio(MongoContexto mongo) : RepositorioMongo<TokenRecuperacion>(mongo)
{
    /// <summary>Índice único del token (equivale a UNIQUE KEY AK_XEREC_TOKEN).</summary>
    public void CrearIndice() => Coleccion.Indexes.CreateOne(new CreateIndexModel<TokenRecuperacion>(
        Builders<TokenRecuperacion>.IndexKeys.Ascending(t => t.Token),
        new CreateIndexOptions { Unique = true, Name = "AK_XEREC_TOKEN" }));

    public TokenRecuperacion? BuscarPorToken(string token) => Coleccion.Find(t => t.Token == token).FirstOrDefault();

    /// <summary>Enlaces pedidos por el usuario después de la fecha indicada.</summary>
    public long ContarDesde(string codigoUsuario, DateTime fecha) =>
        Coleccion.CountDocuments(t => t.CodigoUsuario == codigoUsuario && t.FechaCreacion > fecha);
}
