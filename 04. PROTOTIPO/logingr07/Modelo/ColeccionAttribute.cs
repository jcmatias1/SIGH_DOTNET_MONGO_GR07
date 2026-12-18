namespace Ec.Edu.Monster.G07.Logingr07.Modelo;

/// <summary>Nombre de la colección de MongoDB (equivale a @Document(collection = "...") de Spring Data).</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ColeccionAttribute(string nombre) : Attribute
{
    public string Nombre { get; } = nombre;
}

/// <summary>
/// Documento cuyo _id es un número consecutivo (equivale al AUTO_INCREMENT de MySQL).
/// El repositorio le asigna el siguiente valor antes de guardarlo por primera vez.
/// </summary>
public interface ISecuencial
{
    bool TieneId { get; }
    void AsignarId(long valor);
}
