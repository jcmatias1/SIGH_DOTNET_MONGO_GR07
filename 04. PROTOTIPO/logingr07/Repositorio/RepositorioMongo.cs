using System.Linq.Expressions;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Ec.Edu.Monster.G07.Logingr07.Repositorio;

/// <summary>Operaciones comunes de una colección (equivale a MongoRepository de Spring Data).</summary>
public class RepositorioMongo<T>(MongoContexto mongo) where T : class
{
    protected IMongoCollection<T> Coleccion { get; } = mongo.Coleccion<T>();

    protected static FilterDefinitionBuilder<T> Filtro => Builders<T>.Filter;

    public T? BuscarPorId<TId>(TId id) => Coleccion.Find(Filtro.Eq("_id", id)).FirstOrDefault();

    public bool ExistePorId<TId>(TId id) => Coleccion.Find(Filtro.Eq("_id", id)).Any();

    public List<T> Todos() => Coleccion.Find(Filtro.Empty).ToList();

    public List<T> TodosOrdenados(Expression<Func<T, object>> campo) =>
        Coleccion.Find(Filtro.Empty).SortBy(campo).ToList();

    /// <summary>Agrega un documento nuevo; falla si ya existe otro con el mismo _id.</summary>
    public void Insertar(T documento)
    {
        AsignarSecuencia(documento);
        Coleccion.InsertOne(documento);
    }

    /// <summary>Reemplaza el documento con el mismo _id o lo crea si no existe.</summary>
    public void Guardar(T documento)
    {
        AsignarSecuencia(documento);
        Coleccion.ReplaceOne(FiltroDe(documento), documento, new ReplaceOptions { IsUpsert = true });
    }

    /// <summary>Equivale al INSERT IGNORE de MySQL. Devuelve true si agregó el documento.</summary>
    public bool InsertarSiNoExiste(T documento)
    {
        if (Coleccion.Find(FiltroDe(documento)).Any())
        {
            return false;
        }
        Coleccion.InsertOne(documento);
        return true;
    }

    public void Eliminar(T documento) => Coleccion.DeleteOne(FiltroDe(documento));

    /// <summary>Compara un texto completo sin distinguir mayúsculas.</summary>
    protected static FilterDefinition<T> IgualSinMayusculas(Expression<Func<T, object>> campo, string valor) =>
        Filtro.Regex(campo, new BsonRegularExpression("^" + Regex.Escape(valor) + "$", "i"));

    private static FilterDefinition<T> FiltroDe(T documento) =>
        new BsonDocument("_id", documento.ToBsonDocument()["_id"]);

    private void AsignarSecuencia(T documento)
    {
        if (documento is ISecuencial { TieneId: false } secuencial)
        {
            secuencial.AsignarId(mongo.SiguienteSecuencia(MongoContexto.NombreColeccion<T>()));
        }
    }
}
