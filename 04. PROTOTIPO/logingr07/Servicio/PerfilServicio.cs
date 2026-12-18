using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// CRUD de perfiles (roles) y gestión de permisos (ECUD2, RF-SEG-003, RF-CAT-001). Asignar o revocar una opción
/// actualiza XEOXP_OPCPE (la revocación solo pone fecha de retiro).
/// </summary>
public class PerfilServicio(PerfilRepositorio perfiles, OpcionRepositorio opciones,
    RepositorioMongo<Sistema> sistemas, OpcPerRepositorio opcPer, UsuPerRepositorio usuPer,
    AuditoriaServicio auditoria)
{
    private const string Administrador = "ADM";

    /// <summary>Opciones que el perfil administrador no puede perder (dejaría el sistema sin administrador).</summary>
    private static readonly HashSet<string> OpcionesCriticas = ["S001", "S002"];

    public List<PerfilDTO> Listar()
    {
        var nombresSistema = sistemas.Todos().ToDictionary(s => s.CodigoSistema, s => s.DescripcionSistema);
        var todas = opciones.Todos()
            .OrderBy(o => o.CodigoSistema, StringComparer.Ordinal)
            .ThenBy(o => o.CodigoOpcion, StringComparer.Ordinal)
            .ToList();
        return perfiles.TodosOrdenados(p => p.CodigoPerfil).ConvertAll(perfil =>
        {
            var vigentes = opcPer.VigentesDePerfiles([perfil.CodigoPerfil])
                .Select(op => op.Id.CodigoOpcion).ToHashSet();
            var asignaciones = usuPer.DePerfil(perfil.CodigoPerfil);
            return new PerfilDTO(perfil.CodigoPerfil, perfil.DescripcionPerfil, perfil.Observaciones,
                asignaciones.Count(up => up.FechaRetiro == null), asignaciones.Count,
                todas.ConvertAll(o => new OpcionPermisoDTO(o.CodigoOpcion, o.DescripcionOpcion, o.CodigoSistema,
                    nombresSistema.GetValueOrDefault(o.CodigoSistema, o.CodigoSistema), o.UrlOpcion,
                    vigentes.Contains(o.CodigoOpcion))));
        });
    }

    /// <summary>CREATE: registra un perfil nuevo sin opciones; luego se le asignan con los interruptores.</summary>
    public PerfilDTO Crear(PerfilFormDTO datos, string actor, string? ip)
    {
        var codigo = SeguridadUtil.Texto(datos.CodigoPerfil).ToUpperInvariant();
        if (!Regex.IsMatch(codigo, "^[A-Z]{3}$"))
        {
            throw new ReglaNegocioException("El código del perfil debe tener exactamente 3 letras. Ejemplo: LAB.");
        }
        if (perfiles.ExistePorId(codigo))
        {
            throw new ReglaNegocioException($"Ya existe un perfil con el código {codigo}.");
        }
        var descripcion = ValidarDescripcion(datos.Descripcion);
        if (perfiles.ExisteDescripcion(descripcion))
        {
            throw new ReglaNegocioException($"Ya existe un perfil llamado «{descripcion}».");
        }
        var perfil = new Perfil
        {
            CodigoPerfil = codigo,
            DescripcionPerfil = descripcion,
            Observaciones = ValidarObservaciones(datos.Observaciones)
        };
        perfiles.Insertar(perfil);
        Auditar(actor, "CREAR PERFIL", $"Se creó el perfil {codigo} - {descripcion}", ip);
        return new PerfilDTO(codigo, descripcion, perfil.Observaciones, 0, 0, []);
    }

    /// <summary>UPDATE: modifica el nombre y las observaciones; el código es la clave y no cambia.</summary>
    public void Actualizar(string codigoPerfil, PerfilFormDTO datos, string actor, string? ip)
    {
        var perfil = Buscar(codigoPerfil);
        var descripcion = ValidarDescripcion(datos.Descripcion);
        if (perfiles.ExisteDescripcion(descripcion, perfil.CodigoPerfil))
        {
            throw new ReglaNegocioException($"Ya existe otro perfil llamado «{descripcion}».");
        }
        var observaciones = ValidarObservaciones(datos.Observaciones);
        var anterior = perfil.DescripcionPerfil;
        perfil.DescripcionPerfil = descripcion;
        perfil.Observaciones = observaciones;
        perfiles.Guardar(perfil);
        Auditar(actor, "MODIFICAR PERFIL", $"Perfil {perfil.CodigoPerfil}: «{anterior}» -> «{descripcion}»", ip);
    }

    /// <summary>
    /// DELETE: elimina físicamente el perfil y su configuración de opciones, solo si nunca se asignó a un
    /// usuario (así no se pierde el historial de XEUXP_USUPE).
    /// </summary>
    public void Eliminar(string codigoPerfil, string actor, string? ip)
    {
        var perfil = Buscar(codigoPerfil);
        if (perfil.CodigoPerfil == Administrador)
        {
            throw new ReglaNegocioException("El perfil Administrador no se puede eliminar.");
        }
        var asignaciones = usuPer.DePerfil(perfil.CodigoPerfil);
        var vigentes = asignaciones.Count(up => up.FechaRetiro == null);
        if (vigentes > 0)
        {
            throw new ReglaNegocioException($"No se puede eliminar: el perfil está asignado a {vigentes} usuario(s). "
                + "Cambie primero el perfil de esos usuarios.");
        }
        if (asignaciones.Count > 0)
        {
            throw new ReglaNegocioException($"No se puede eliminar: el perfil tiene {asignaciones.Count} asignación(es) "
                + "en el historial de usuarios. Para conservar ese historial, retire sus opciones.");
        }
        opcPer.BorrarDePerfil(perfil.CodigoPerfil);
        perfiles.Eliminar(perfil);
        Auditar(actor, "ELIMINAR PERFIL", $"Se eliminó el perfil {perfil.CodigoPerfil} - {perfil.DescripcionPerfil}", ip);
    }

    public void Asignar(string codigoPerfil, string codigoOpcion, string actor, string? ip)
    {
        if (!perfiles.ExistePorId(codigoPerfil))
        {
            throw new ReglaNegocioException("El perfil no existe.");
        }
        var opcion = opciones.BuscarPorId(codigoOpcion) ?? throw new ReglaNegocioException("La opción no existe.");
        var id = new OpcPerId(codigoPerfil, codigoOpcion);
        if (opcPer.BuscarPorId(id) is { FechaRetiro: null })
        {
            throw new ReglaNegocioException("La opción ya está asignada a este perfil.");
        }
        opcPer.Guardar(new OpcPer
        {
            Id = id, CodigoPerfil = codigoPerfil, CodigoOpcion = codigoOpcion, FechaAsignacion = DateTime.Now
        });
        Auditar(actor, "ASIGNAR PERMISO",
            $"Perfil {codigoPerfil} recibe la opción {codigoOpcion} ({opcion.DescripcionOpcion})", ip);
    }

    public void Revocar(string codigoPerfil, string codigoOpcion, string actor, string? ip)
    {
        if (codigoPerfil == Administrador && OpcionesCriticas.Contains(codigoOpcion))
        {
            throw new ReglaNegocioException("No se puede quitar esta opción al Administrador: el sistema quedaría sin "
                + "quien administre usuarios y permisos.");
        }
        var asignacion = opcPer.BuscarPorId(new OpcPerId(codigoPerfil, codigoOpcion));
        if (asignacion is not { FechaRetiro: null })
        {
            throw new ReglaNegocioException("La opción no está asignada a este perfil.");
        }
        asignacion.FechaRetiro = DateTime.Now;
        opcPer.Guardar(asignacion);
        Auditar(actor, "REVOCAR PERMISO", $"Perfil {codigoPerfil} pierde la opción {codigoOpcion}", ip);
    }

    private Perfil Buscar(string codigoPerfil) =>
        perfiles.BuscarPorId(SeguridadUtil.Texto(codigoPerfil).ToUpperInvariant())
        ?? throw new ReglaNegocioException("El perfil no existe.");

    private static string ValidarDescripcion(string? descripcion)
    {
        var valor = SeguridadUtil.TextoSimple(descripcion).ToUpperInvariant();
        if (valor.Length < 3)
        {
            throw new ReglaNegocioException("El nombre del perfil es obligatorio (mínimo 3 caracteres).");
        }
        if (valor.Length > 60)
        {
            throw new ReglaNegocioException("El nombre del perfil no puede superar 60 caracteres.");
        }
        if (!Regex.IsMatch(valor, "^[A-ZÁÉÍÓÚÑÜ ]+$"))
        {
            throw new ReglaNegocioException("El nombre del perfil solo admite letras y espacios.");
        }
        return valor;
    }

    private static string? ValidarObservaciones(string? observaciones)
    {
        var valor = SeguridadUtil.Texto(observaciones);
        if (valor.Length > 200)
        {
            throw new ReglaNegocioException("Las observaciones no pueden superar 200 caracteres.");
        }
        return valor == "" ? null : valor;
    }

    private void Auditar(string actor, string operacion, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Seguridad, actor, operacion, "EXITOSO", detalle, ip);
}
