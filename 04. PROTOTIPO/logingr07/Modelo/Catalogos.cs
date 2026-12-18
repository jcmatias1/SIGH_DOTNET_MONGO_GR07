using MongoDB.Bson.Serialization.Attributes;

namespace Ec.Edu.Monster.G07.Logingr07.Modelo;

/// <summary>Estado de la cuenta: A activo, I inactivo, B bloqueado.</summary>
[Coleccion("XEEST_ESTAD")]
public class Estado
{
    [BsonId] public string CodigoEstado { get; set; } = "";
    [BsonElement("XEEST_DESCRI")] public string DescripcionEstado { get; set; } = "";
}

[Coleccion("PEGEN_GENER")]
public class Genero
{
    [BsonId] public string CodigoGenero { get; set; } = "";
    [BsonElement("PEGEN_DESCRI")] public string Descripcion { get; set; } = "";
}

[Coleccion("PEESC_ESTCI")]
public class EstadoCivil
{
    [BsonId] public string CodigoEstadoCivil { get; set; } = "";
    [BsonElement("PEESC_DESCRI")] public string Descripcion { get; set; } = "";
}

[Coleccion("PETSA_TIPSA")]
public class TipoSangre
{
    [BsonId] public string CodigoTipoSangre { get; set; } = "";
    [BsonElement("PETSA_DESCRI")] public string Descripcion { get; set; } = "";
}

[Coleccion("PENIV_NIVEL")]
public class NivelEstudio
{
    [BsonId] public string CodigoNivel { get; set; } = "";
    [BsonElement("PENIV_DESCRI")] public string Descripcion { get; set; } = "";
}

[Coleccion("PEPAR_PAREN")]
public class Parentesco
{
    [BsonId] public string CodigoParentesco { get; set; } = "";
    [BsonElement("PEPAR_DESCRI")] public string Descripcion { get; set; } = "";
}
