namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// Construye el menú del usuario a partir de sus perfiles y opciones (RF-SEG-003) y decide si una URL está
/// permitida. Los permisos se leen de la base en cada solicitud, por eso una revocación se aplica en la
/// siguiente petición del usuario.
/// </summary>
public class MenuServicio(OpcionRepositorio opciones, RepositorioMongo<Sistema> sistemas)
{
    private static readonly Dictionary<string, string> IconosSistema = new()
    {
        ["SEG"] = "bi-shield-lock",
        ["PER"] = "bi-person-badge"
    };

    private static readonly Dictionary<string, string> IconosOpcion = new()
    {
        ["S001"] = "bi-people",
        ["S002"] = "bi-diagram-3",
        ["S003"] = "bi-journal-text",
        ["P001"] = "bi-building",
        ["P002"] = "bi-briefcase",
        ["P003"] = "bi-person-vcard"
    };

    /// <summary>Opciones permitidas agrupadas por sistema, en el orden del menú.</summary>
    public List<MenuSistema> Menu(string codigoUsuario) => opciones.Permitidas(codigoUsuario)
        .GroupBy(o => o.CodigoSistema)
        .Select(grupo => new MenuSistema(grupo.Key,
            sistemas.BuscarPorId(grupo.Key)?.DescripcionSistema ?? grupo.Key,
            IconosSistema.GetValueOrDefault(grupo.Key, "bi-grid"),
            grupo.Select(o => new OpcionMenu(o.CodigoOpcion, o.DescripcionOpcion, o.UrlOpcion,
                IconosOpcion.GetValueOrDefault(o.CodigoOpcion, "bi-box-arrow-in-right"))).ToList()))
        .ToList();

    /// <summary>
    /// Opción que protege una ruta: la de URL más larga que sea prefijo de la ruta pedida.
    /// Ej.: /seguridad/usuarios/api/admin está protegida por S001 (/seguridad/usuarios).
    /// No distingue mayúsculas porque las rutas de ASP.NET Core tampoco lo hacen; si lo hiciera,
    /// /Seguridad/Usuarios saltaría el control de permisos.
    /// </summary>
    public Opcion? OpcionRequerida(PathString ruta) => opciones.Todos()
        .Where(o => !string.IsNullOrWhiteSpace(o.UrlOpcion)
            && ruta.StartsWithSegments(o.UrlOpcion, StringComparison.OrdinalIgnoreCase))
        .MaxBy(o => o.UrlOpcion!.Length);

    public bool TieneOpcion(string codigoUsuario, string codigoOpcion) =>
        opciones.Permitidas(codigoUsuario).Exists(o => o.CodigoOpcion == codigoOpcion);
}
