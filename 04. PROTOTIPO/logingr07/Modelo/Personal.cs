using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Ec.Edu.Monster.G07.Logingr07.Modelo;

/// <summary>Departamento o servicio hospitalario.</summary>
[Coleccion("PEDEP_DEPAR")]
public class Departamento
{
    [BsonId] public string CodigoDepartamento { get; set; } = "";
    [BsonElement("PEDEP_DESCRI")] public string Descripcion { get; set; } = "";
}

/// <summary>Clave compuesta de PECAR_CARGO: departamento + código del cargo.</summary>
public record CargoId
{
    public CargoId() { }

    public CargoId(string codigoDepartamento, string codigoCargo)
    {
        CodigoDepartamento = codigoDepartamento;
        CodigoCargo = codigoCargo;
    }

    [BsonElement("PEDEP_CODIGO", Order = 1)] public string CodigoDepartamento { get; set; } = "";
    [BsonElement("PECAR_CODIGO", Order = 2)] public string CodigoCargo { get; set; } = "";
}

/// <summary>Cargo del personal dentro de un departamento.</summary>
[Coleccion("PECAR_CARGO")]
public class Cargo
{
    [BsonId] public CargoId Id { get; set; } = new();
    /// <summary>Referencia a PEDEP_DEPAR.</summary>
    [BsonElement("PEDEP_CODIGO")] public string CodigoDepartamento { get; set; } = "";
    [BsonElement("PECAR_DESCRI")] public string Descripcion { get; set; } = "";
}

/// <summary>Personal del hospital que puede tener una cuenta de usuario.</summary>
[Coleccion("PEEMP_EMPLE")]
public class Empleado
{
    [BsonId] public string CodigoEmpleado { get; set; } = "";
    [BsonElement("PEGEN_CODIGO")] public string? CodigoGenero { get; set; }
    [BsonElement("PEESC_CODIGO")] public string? CodigoEstadoCivil { get; set; }
    [BsonElement("PETSA_CODIGO")] public string? CodigoTipoSangre { get; set; }
    // Spring Data guarda BigDecimal como texto; se mantiene igual para que las dos versiones compartan la base
    [BsonElement("PEEMP_PESO"), BsonRepresentation(BsonType.String)] public decimal? Peso { get; set; }
    [BsonElement("PEEMP_ESTATU"), BsonRepresentation(BsonType.String)] public decimal? Estatura { get; set; }
    [BsonElement("PEDEP_CODIGO")] public string CodigoDepartamento { get; set; } = "";
    [BsonElement("PECAR_CODIGO")] public string CodigoCargo { get; set; } = "";
    [BsonElement("PEEMP_CEDULA")] public string Cedula { get; set; } = "";
    [BsonElement("PEEMP_APELLI")] public string Apellidos { get; set; } = "";
    [BsonElement("PEEMP_NOMBRE")] public string Nombres { get; set; } = "";
    [BsonElement("PEEMP_FECNAC")] public DateOnly FechaNacimiento { get; set; }
    [BsonElement("PEEMP_EMAIL")] public string Email { get; set; } = "";
    [BsonElement("PEEMP_TELEFO")] public string? Telefono { get; set; }
    [BsonElement("PEEMP_DIRECC")] public string? Direccion { get; set; }
    [BsonElement("PEEMP_REGPRO")] public string? RegistroProfesional { get; set; }
    [BsonElement("PEEMP_ESTADO")] public string EstadoEmpleado { get; set; } = "A";

    [BsonIgnore] public string NombreCompleto => Nombres + " " + Apellidos;
}

/// <summary>Fila de la grilla de datos académicos de un empleado.</summary>
[Coleccion("PEACA_ACADE")]
public class DatoAcademico : ISecuencial
{
    [BsonId] public int? Codigo { get; set; }
    [BsonElement("PEEMP_CODIGO")] public string CodigoEmpleado { get; set; } = "";
    [BsonElement("PENIV_CODIGO")] public string CodigoNivel { get; set; } = "";
    [BsonElement("PEACA_INSTIT")] public string Institucion { get; set; } = "";
    [BsonElement("PEACA_TITULO")] public string Titulo { get; set; } = "";

    [BsonIgnore] public bool TieneId => Codigo != null;
    public void AsignarId(long valor) => Codigo = (int)valor;
}

/// <summary>Fila de la grilla de datos familiares de un empleado.</summary>
[Coleccion("PEFAM_FAMIL")]
public class Familiar : ISecuencial
{
    [BsonId] public int? Codigo { get; set; }
    [BsonElement("PEEMP_CODIGO")] public string CodigoEmpleado { get; set; } = "";
    [BsonElement("PEPAR_CODIGO")] public string CodigoParentesco { get; set; } = "";
    [BsonElement("PEFAM_APELLI")] public string Apellidos { get; set; } = "";
    [BsonElement("PEFAM_NOMBRE")] public string Nombres { get; set; } = "";
    [BsonElement("PEFAM_FECNAC")] public DateOnly FechaNacimiento { get; set; }

    [BsonIgnore] public bool TieneId => Codigo != null;
    public void AsignarId(long valor) => Codigo = (int)valor;
}
