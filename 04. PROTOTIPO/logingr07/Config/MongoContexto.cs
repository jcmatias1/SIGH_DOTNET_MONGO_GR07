using System.Reflection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Ec.Edu.Monster.G07.Logingr07.Config;

/// <summary>Conexión a MongoDB, colecciones y secuencias numéricas.</summary>
public class MongoContexto
{
    private const string ColeccionSecuencias = "XESEQ_SECUE";

    private readonly IMongoDatabase _base;

    public MongoContexto(IConfiguration config)
    {
        var opciones = MongoClientSettings.FromConnectionString(config["MongoDB:Uri"] ?? "mongodb://localhost:27017");
        opciones.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        _base = new MongoClient(opciones).GetDatabase(config["MongoDB:BaseDatos"] ?? "bd_monster_gr07");
    }

    /// <summary>Reglas de conversión C# - BSON. Se llama una sola vez, antes de usar cualquier colección.</summary>
    public static void RegistrarConvenciones()
    {
        ConventionRegistry.Register("SIGH", new ConventionPack
        {
            new IgnoreExtraElementsConvention(true), // p. ej. _class, que agrega Spring Data
            new IgnoreIfNullConvention(true)
        }, _ => true);
        BsonSerializer.RegisterSerializer(new DateTimeSerializer(DateTimeKind.Local));
        BsonSerializer.RegisterSerializer(new FechaSerializer());
    }

    public IMongoCollection<T> Coleccion<T>() => _base.GetCollection<T>(NombreColeccion<T>());

    public static string NombreColeccion<T>() =>
        typeof(T).GetCustomAttribute<ColeccionAttribute>()?.Nombre
        ?? throw new InvalidOperationException($"{typeof(T).Name} no tiene el atributo [Coleccion].");

    /// <summary>
    /// MongoDB no tiene AUTO_INCREMENT: XESEQ_SECUE guarda un documento por colección con el último número
    /// entregado, y se incrementa de forma atómica. Ej.: { _id: "XEAUD_AUDIT", XESEQ_VALOR: 15 }
    /// </summary>
    public long SiguienteSecuencia(string coleccion)
    {
        var contador = _base.GetCollection<BsonDocument>(ColeccionSecuencias).FindOneAndUpdate(
            Builders<BsonDocument>.Filter.Eq("_id", coleccion),
            Builders<BsonDocument>.Update.Inc("XESEQ_VALOR", 1L),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After });
        return contador["XESEQ_VALOR"].ToInt64();
    }
}

/// <summary>
/// Guarda una fecha sin hora como la medianoche local, igual que LocalDate en Spring Data. Al leer redondea al
/// día más cercano: Java y Windows no coinciden en los horarios de verano antiguos (Ecuador, 1992-1993) y sin el
/// redondeo una fecha de esos meses podría retroceder un día.
/// </summary>
public class FechaSerializer : StructSerializerBase<DateOnly>
{
    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, DateOnly value)
    {
        var medianoche = value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local);
        context.Writer.WriteDateTime(BsonUtils.ToMillisecondsSinceEpoch(medianoche.ToUniversalTime()));
    }

    public override DateOnly Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var utc = BsonUtils.ToDateTimeFromMillisecondsSinceEpoch(context.Reader.ReadDateTime());
        return DateOnly.FromDateTime(utc.ToLocalTime().AddHours(12));
    }
}
