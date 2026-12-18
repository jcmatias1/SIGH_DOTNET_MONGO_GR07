using System.Globalization;

namespace Ec.Edu.Monster.G07.Logingr07.Config;

/// <summary>
/// Carga los datos base del SIGH al arrancar. En MongoDB no existe CREATE TABLE: la base y cada colección
/// (PEDEP_DEPAR, XEUSU_USUAR, ...) se crean solas al guardar el primer documento, así que basta con tener
/// MongoDB encendido. Cada documento se inserta solo si su _id no existe (INSERT IGNORE), por eso se puede
/// ejecutar en cada arranque sin duplicar ni sobrescribir datos.
/// Contraseña de los usuarios de prueba: Monster2026 (SHA-256).
/// </summary>
public class DatosIniciales(MongoContexto mongo, TokenRecuperacionRepositorio tokens, ILogger<DatosIniciales> log)
{
    private const string HashMonster2026 = "eae5f19894f1c02d982e2df6434b2dcbf4844a6afa52b96bd2fac1dc6c6ede38";

    private int _total;

    public void Cargar()
    {
        var ahora = DateTime.Now;

        // ---------- Catálogos ----------
        Insertar(
            new Estado { CodigoEstado = "A", DescripcionEstado = "ACTIVO" },
            new Estado { CodigoEstado = "I", DescripcionEstado = "INACTIVO" },
            new Estado { CodigoEstado = "B", DescripcionEstado = "BLOQUEADO" });
        Insertar(
            new Genero { CodigoGenero = "M", Descripcion = "Masculino" },
            new Genero { CodigoGenero = "F", Descripcion = "Femenino" });
        Insertar(
            new EstadoCivil { CodigoEstadoCivil = "S", Descripcion = "Soltero/a" },
            new EstadoCivil { CodigoEstadoCivil = "C", Descripcion = "Casado/a" },
            new EstadoCivil { CodigoEstadoCivil = "D", Descripcion = "Divorciado/a" },
            new EstadoCivil { CodigoEstadoCivil = "V", Descripcion = "Viudo/a" },
            new EstadoCivil { CodigoEstadoCivil = "U", Descripcion = "Unión de hecho" });
        string[] tipos = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];
        Insertar([.. tipos.Select(t => new TipoSangre { CodigoTipoSangre = t, Descripcion = t })]);
        Insertar(
            new NivelEstudio { CodigoNivel = "1", Descripcion = "Bachillerato" },
            new NivelEstudio { CodigoNivel = "2", Descripcion = "Técnico / Tecnológico" },
            new NivelEstudio { CodigoNivel = "3", Descripcion = "Tercer nivel" },
            new NivelEstudio { CodigoNivel = "4", Descripcion = "Cuarto nivel" });
        Insertar(
            new Parentesco { CodigoParentesco = "P", Descripcion = "Padre" },
            new Parentesco { CodigoParentesco = "M", Descripcion = "Madre" },
            new Parentesco { CodigoParentesco = "C", Descripcion = "Cónyuge" },
            new Parentesco { CodigoParentesco = "H", Descripcion = "Hijo/a" },
            new Parentesco { CodigoParentesco = "E", Descripcion = "Hermano/a" },
            new Parentesco { CodigoParentesco = "O", Descripcion = "Otro" });

        // ---------- Departamentos y cargos ----------
        Insertar(
            new Departamento { CodigoDepartamento = "ADM", Descripcion = "Administración" },
            new Departamento { CodigoDepartamento = "CEX", Descripcion = "Consulta externa" },
            new Departamento { CodigoDepartamento = "EME", Descripcion = "Emergencia" },
            new Departamento { CodigoDepartamento = "HOS", Descripcion = "Hospitalización" },
            new Departamento { CodigoDepartamento = "LAB", Descripcion = "Laboratorio" },
            new Departamento { CodigoDepartamento = "IMA", Descripcion = "Imagenología" },
            new Departamento { CodigoDepartamento = "FAR", Descripcion = "Farmacia" },
            new Departamento { CodigoDepartamento = "QUI", Descripcion = "Quirófano" },
            new Departamento { CodigoDepartamento = "FAC", Descripcion = "Facturación" });
        Insertar(
            Cargo("ADM", "ADS", "Administrador de sistemas"),
            Cargo("CEX", "MED", "Médico"),
            Cargo("HOS", "ENF", "Enfermero/a"),
            Cargo("FAR", "FAR", "Farmacéutico/a"));

        // ---------- Empleados (los dos últimos, sin cuenta, para probar «Nuevo usuario») ----------
        Insertar(
            Empleado("EMP0000001", "M", "C", "ADM", "ADS", "1712345678", "PEREZ LOPEZ", "JUAN CARLOS", "1988-04-12",
                "jperez@monstersalud.ec", "0991234567", "Av. Amazonas N24-15, Quito", null),
            Empleado("EMP0000002", "F", "S", "CEX", "MED", "1723456789", "TORRES VACA", "MARIA JOSE", "1990-09-03",
                "mtorres@monstersalud.ec", "0987654321", "Calle Rio Coca E5-20, Quito", "MSP-17-04521"),
            Empleado("EMP0000003", "F", "C", "HOS", "ENF", "1734567890", "GUERRERO PAZ", "ANA LUCIA", "1993-01-25",
                "aguerrero@monstersalud.ec", "0976543210", "Av. 6 de Diciembre, Quito", "MSP-17-08830"),
            Empleado("EMP0000004", "M", "S", "FAR", "FAR", "1745678901", "ANDRADE SALAZAR", "LUIS FERNANDO",
                "1985-11-30", "landrade@monstersalud.ec", "0965432109", "Sangolqui, Pichincha", "MSP-17-01177"),
            Empleado("EMP0000005", "F", "S", "CEX", "MED", "1756789012", "MORALES CEVALLOS", "DIANA CAROLINA",
                "1991-06-14", "dmorales@monstersalud.ec", "0954321098", "Cumbaya, Quito", "MSP-17-06612"),
            Empleado("EMP0000006", "M", "C", "HOS", "ENF", "1767890123", "CHAVEZ ORTIZ", "PABLO ANDRES", "1995-02-08",
                "pchavez@monstersalud.ec", "0943210987", "Conocoto, Quito", "MSP-17-09105"));

        // ---------- Seguridad: perfiles, usuarios, sistemas, opciones y permisos ----------
        Insertar(
            Perfil("ADM", "ADMINISTRADOR DEL SISTEMA", "Gestiona usuarios, perfiles, opciones y auditoría"),
            Perfil("MED", "MEDICO", "Atiende consultas, emite recetas y ordena exámenes"),
            Perfil("ENF", "ENFERMERO", "Registra signos vitales y apoya la atención"),
            Perfil("FAR", "FARMACEUTICO", "Dispensa recetas y controla inventario"));
        Insertar(
            Usuario("admin", "EMP0000001", "Administrador del SIGH", ahora),
            Usuario("mtorres", "EMP0000002", "Dra. María José Torres - Medicina General", ahora),
            Usuario("aguerrero", "EMP0000003", "Lcda. Ana Guerrero - Enfermería", ahora),
            Usuario("landrade", "EMP0000004", "Q.F. Luis Andrade - Farmacia", ahora));
        Insertar(
            UsuPer("admin", "ADM", ahora),
            UsuPer("mtorres", "MED", ahora),
            UsuPer("aguerrero", "ENF", ahora),
            UsuPer("landrade", "FAR", ahora));
        Insertar(
            new Sistema { CodigoSistema = "SEG", DescripcionSistema = "SEGURIDAD" },
            new Sistema { CodigoSistema = "PER", DescripcionSistema = "PERSONAL" });
        Opcion[] opciones =
        [
            Opcion("S001", "SEG", "Administrar usuarios", "/seguridad/usuarios"),
            Opcion("S002", "SEG", "Administrar perfiles", "/seguridad/perfiles"),
            Opcion("S003", "SEG", "Consultar auditoría", "/seguridad/auditoria"),
            Opcion("P001", "PER", "Administrar departamentos", "/personal/departamentos"),
            Opcion("P002", "PER", "Administrar cargos", "/personal/cargos"),
            Opcion("P003", "PER", "Mantenimiento de empleados", "/personal/empleados")
        ];
        Insertar(opciones);
        Insertar([.. opciones.Select(o => new OpcPer
        {
            Id = new OpcPerId("ADM", o.CodigoOpcion),
            CodigoPerfil = "ADM",
            CodigoOpcion = o.CodigoOpcion,
            FechaAsignacion = ahora
        })]);

        tokens.CrearIndice();

        if (_total > 0)
        {
            log.LogInformation("[SIGH] Datos iniciales cargados en MongoDB: {Total} documentos nuevos", _total);
        }
        else
        {
            log.LogInformation("[SIGH] Datos iniciales ya presentes en MongoDB, no se agregó nada");
        }
    }

    private void Insertar<T>(params T[] documentos) where T : class
    {
        var repositorio = new RepositorioMongo<T>(mongo);
        _total += documentos.Count(repositorio.InsertarSiNoExiste);
    }

    private static Cargo Cargo(string departamento, string codigo, string descripcion) => new()
    {
        Id = new CargoId(departamento, codigo), CodigoDepartamento = departamento, Descripcion = descripcion
    };

    private static Empleado Empleado(string codigo, string genero, string estadoCivil, string departamento,
        string cargo, string cedula, string apellidos, string nombres, string fechaNacimiento, string email,
        string telefono, string direccion, string? registroProfesional) => new()
    {
        CodigoEmpleado = codigo,
        CodigoGenero = genero,
        CodigoEstadoCivil = estadoCivil,
        CodigoDepartamento = departamento,
        CodigoCargo = cargo,
        Cedula = cedula,
        Apellidos = apellidos,
        Nombres = nombres,
        FechaNacimiento = DateOnly.ParseExact(fechaNacimiento, "yyyy-MM-dd", CultureInfo.InvariantCulture),
        Email = email,
        Telefono = telefono,
        Direccion = direccion,
        RegistroProfesional = registroProfesional
    };

    private static Perfil Perfil(string codigo, string descripcion, string observaciones) => new()
    {
        CodigoPerfil = codigo, DescripcionPerfil = descripcion, Observaciones = observaciones
    };

    private static Usuario Usuario(string codigo, string empleado, string pieFirma, DateTime ahora) => new()
    {
        CodigoUsuario = codigo,
        CodigoEmpleado = empleado,
        CodigoEstado = EstadoCuenta.Activo,
        Password = HashMonster2026,
        FechaCreacion = ahora,
        PieFirma = pieFirma
    };

    private static UsuPer UsuPer(string usuario, string perfil, DateTime ahora) => new()
    {
        Id = new UsuPerId(usuario, perfil), CodigoUsuario = usuario, CodigoPerfil = perfil, FechaAsignacion = ahora
    };

    private static Opcion Opcion(string codigo, string sistema, string descripcion, string url) => new()
    {
        CodigoOpcion = codigo, CodigoSistema = sistema, DescripcionOpcion = descripcion, UrlOpcion = url
    };
}
