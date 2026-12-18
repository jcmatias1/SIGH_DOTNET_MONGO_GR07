using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// CRUD de usuarios del caso de uso ECUD2 (RF-SEG-002, RF-SEG-003): crear cuenta, listar y ver detalle,
/// modificar y asignar perfil, y borrado lógico (desactivar). Nunca se borran usuarios físicamente: la
/// desactivación conserva su historial de sesiones y auditoría.
/// </summary>
public class UsuarioServicio(UsuarioRepositorio usuarios, EmpleadoRepositorio empleados,
    RepositorioMongo<Estado> estados, PerfilRepositorio perfiles, UsuPerRepositorio usuPer,
    SesionRepositorio sesiones, CargoRepositorio cargos, DepartamentoRepositorio departamentos,
    AuditoriaServicio auditoria)
{
    public List<UsuarioDTO> Listar() => usuarios.TodosOrdenados(u => u.CodigoUsuario).ConvertAll(ADto);

    /// <summary>READ individual: cuenta, datos del empleado, historial de perfiles y últimas sesiones.</summary>
    public UsuarioDetalleDTO Detalle(string codigoUsuario)
    {
        var usuario = BuscarUsuario(codigoUsuario);
        var empleado = empleados.BuscarPorId(usuario.CodigoEmpleado);
        var historial = usuPer.DeUsuario(usuario.CodigoUsuario)
            .OrderByDescending(up => up.FechaAsignacion)
            .Select(up => new PerfilHistorial(up.Id.CodigoPerfil, NombrePerfil(up.Id.CodigoPerfil), up.FechaAsignacion,
                up.FechaRetiro))
            .ToList();
        var ultimas = sesiones.Ultimas(usuario.CodigoUsuario).ConvertAll(s =>
            new SesionResumen(s.CodigoSesion, s.FechaInicio, s.FechaFin, s.DireccionIp, s.EstadoSesion));
        var departamento = empleado == null ? null
            : departamentos.BuscarPorId(empleado.CodigoDepartamento)?.Descripcion ?? empleado.CodigoDepartamento;
        return new UsuarioDetalleDTO(ADto(usuario), empleado == null ? null : NombreCargo(empleado), departamento,
            empleado?.Telefono, empleado?.RegistroProfesional, usuario.FechaModificacion, historial, ultimas);
    }

    public List<EmpleadoDTO> EmpleadosSinCuenta()
    {
        var conCuenta = usuarios.Todos().Select(u => u.CodigoEmpleado).ToHashSet();
        return empleados.TodosPorNombre()
            .Where(e => e.EstadoEmpleado == "A" && !conCuenta.Contains(e.CodigoEmpleado))
            .Select(e => new EmpleadoDTO(e.CodigoEmpleado, e.NombreCompleto, e.Cedula, e.Email, NombreCargo(e)))
            .ToList();
    }

    public List<CatalogoDTO> Perfiles() => perfiles.TodosOrdenados(p => p.CodigoPerfil)
        .ConvertAll(p => new CatalogoDTO(p.CodigoPerfil, p.DescripcionPerfil));

    /// <summary>CREAR CUENTA DE USUARIO (flujo básico ECUD2).</summary>
    public UsuarioDTO Crear(UsuarioFormDTO datos, string actor, string? ip)
    {
        var codigo = SeguridadUtil.Texto(datos.CodigoUsuario).ToLowerInvariant();
        if (!Regex.IsMatch(codigo, "^[a-z][a-z0-9._]{3,19}$"))
        {
            throw new ReglaNegocioException("El usuario debe tener de 4 a 20 caracteres: letras minúsculas, números, "
                + "punto o guion bajo, y empezar con una letra.");
        }
        if (usuarios.ExistePorId(codigo))
        {
            throw new ReglaNegocioException($"Ya existe una cuenta con el usuario «{codigo}».");
        }
        var empleado = empleados.BuscarPorId(SeguridadUtil.Texto(datos.CodigoEmpleado))
            ?? throw new ReglaNegocioException("Seleccione un empleado válido.");
        if (usuarios.ExisteDeEmpleado(empleado.CodigoEmpleado))
        {
            throw new ReglaNegocioException("El empleado seleccionado ya tiene una cuenta de usuario.");
        }
        var perfil = BuscarPerfil(datos.CodigoPerfil);
        ValidarPassword(datos.Password);

        var ahora = DateTime.Now;
        var usuario = new Usuario
        {
            CodigoUsuario = codigo,
            CodigoEmpleado = empleado.CodigoEmpleado,
            CodigoEstado = EstadoCuenta.Activo,
            Password = SeguridadUtil.Sha256(datos.Password!),
            FechaCreacion = ahora,
            PieFirma = LimpiarPieFirma(datos.PieFirma)
        };
        usuarios.Insertar(usuario);
        AsignarPerfil(codigo, perfil.CodigoPerfil, ahora);
        Auditar(actor, "CREAR USUARIO", $"Se creó el usuario {codigo} con perfil {perfil.CodigoPerfil}", ip);
        return ADto(usuario);
    }

    /// <summary>Modificar pie de firma, perfil (ASIGNAR ROLES Y PERMISOS) y, opcionalmente, la contraseña.</summary>
    public UsuarioDTO Actualizar(string codigoUsuario, UsuarioFormDTO datos, string actor, string? ip)
    {
        var usuario = BuscarUsuario(codigoUsuario);
        var perfil = BuscarPerfil(datos.CodigoPerfil);
        var perfilAnterior = PerfilVigente(usuario.CodigoUsuario) ?? "-";
        var pieFirma = LimpiarPieFirma(datos.PieFirma);
        var cambiaPerfil = perfil.CodigoPerfil != perfilAnterior;
        var cambios = new List<string>();

        // Primero se valida todo y al final se guarda, para no dejar cambios a medias si algo falla
        if (cambiaPerfil)
        {
            if (actor == usuario.CodigoUsuario)
            {
                throw new ReglaNegocioException("No puede cambiar su propio perfil.");
            }
            cambios.Add($"perfil {perfilAnterior} -> {perfil.CodigoPerfil};");
        }
        if (pieFirma != usuario.PieFirma)
        {
            usuario.PieFirma = pieFirma;
            cambios.Add("pie de firma;");
        }
        if (!string.IsNullOrWhiteSpace(datos.Password))
        {
            ValidarPassword(datos.Password);
            usuario.Password = SeguridadUtil.Sha256(datos.Password);
            cambios.Add("contraseña restablecida por el administrador;");
        }
        if (cambios.Count == 0)
        {
            throw new ReglaNegocioException("No hay cambios para guardar.");
        }

        var ahora = DateTime.Now;
        usuario.FechaModificacion = ahora;
        usuarios.Guardar(usuario);
        if (cambiaPerfil)
        {
            AsignarPerfil(usuario.CodigoUsuario, perfil.CodigoPerfil, ahora);
        }
        Auditar(actor, "MODIFICAR USUARIO", $"Usuario {usuario.CodigoUsuario}: {string.Join(' ', cambios)}", ip);
        return ADto(usuario);
    }

    /// <summary>DESACTIVAR CUENTA, activarla de nuevo o desbloquearla.</summary>
    public UsuarioDTO CambiarEstado(string codigoUsuario, string accion, string actor, string? ip)
    {
        var usuario = BuscarUsuario(codigoUsuario);
        var estadoActual = usuario.CodigoEstado;
        string nuevoEstado;
        string operacion;
        switch (accion)
        {
            case "desactivar":
                if (actor == usuario.CodigoUsuario)
                {
                    throw new ReglaNegocioException("No puede desactivar su propia cuenta.");
                }
                if (estadoActual == EstadoCuenta.Inactivo)
                {
                    throw new ReglaNegocioException("La cuenta ya está desactivada.");
                }
                (nuevoEstado, operacion) = (EstadoCuenta.Inactivo, "DESACTIVAR USUARIO");
                break;
            case "activar":
                if (estadoActual != EstadoCuenta.Inactivo)
                {
                    throw new ReglaNegocioException("Solo se pueden activar cuentas desactivadas.");
                }
                (nuevoEstado, operacion) = (EstadoCuenta.Activo, "ACTIVAR USUARIO");
                break;
            case "desbloquear":
                if (estadoActual != EstadoCuenta.Bloqueado)
                {
                    throw new ReglaNegocioException("La cuenta no está bloqueada.");
                }
                (nuevoEstado, operacion) = (EstadoCuenta.Activo, "DESBLOQUEAR USUARIO");
                break;
            default:
                throw new ReglaNegocioException("Acción no válida.");
        }
        usuario.CodigoEstado = nuevoEstado;
        usuario.IntentosFallidos = 0;
        usuario.FechaModificacion = DateTime.Now;
        usuarios.Guardar(usuario);
        Auditar(actor, operacion, $"Usuario {usuario.CodigoUsuario}: estado {estadoActual} -> {nuevoEstado}", ip);
        return ADto(usuario);
    }

    /// <summary>Retira el perfil vigente (fecha de retiro) y asigna el nuevo, conservando el historial.</summary>
    private void AsignarPerfil(string codigoUsuario, string codigoPerfil, DateTime ahora)
    {
        foreach (var vigente in usuPer.VigentesDeUsuario(codigoUsuario))
        {
            vigente.FechaRetiro = ahora;
            usuPer.Guardar(vigente);
        }
        usuPer.Guardar(new UsuPer
        {
            Id = new UsuPerId(codigoUsuario, codigoPerfil),
            CodigoUsuario = codigoUsuario,
            CodigoPerfil = codigoPerfil,
            FechaAsignacion = ahora
        });
    }

    private string? PerfilVigente(string codigoUsuario) =>
        usuPer.VigentesDeUsuario(codigoUsuario).MaxBy(up => up.FechaAsignacion)?.Id.CodigoPerfil;

    private Usuario BuscarUsuario(string codigoUsuario) =>
        usuarios.BuscarPorId(SeguridadUtil.Texto(codigoUsuario))
        ?? throw new ReglaNegocioException("La cuenta no existe.");

    private Perfil BuscarPerfil(string? codigoPerfil) => perfiles.BuscarPorId(SeguridadUtil.Texto(codigoPerfil))
        ?? throw new ReglaNegocioException("Seleccione un perfil válido.");

    private string NombrePerfil(string codigo) => perfiles.BuscarPorId(codigo)?.DescripcionPerfil ?? codigo;

    private string NombreCargo(Empleado e) =>
        cargos.BuscarPorId(new CargoId(e.CodigoDepartamento, e.CodigoCargo))?.Descripcion ?? e.CodigoCargo;

    private UsuarioDTO ADto(Usuario u)
    {
        var empleado = empleados.BuscarPorId(u.CodigoEmpleado);
        var perfil = PerfilVigente(u.CodigoUsuario);
        return new UsuarioDTO(u.CodigoUsuario, u.CodigoEmpleado, empleado?.NombreCompleto ?? u.CodigoEmpleado,
            empleado?.Cedula, empleado?.Email, u.CodigoEstado,
            estados.BuscarPorId(u.CodigoEstado)?.DescripcionEstado ?? u.CodigoEstado,
            perfil, perfil == null ? "Sin perfil" : NombrePerfil(perfil),
            u.PieFirma, u.IntentosFallidos, u.FechaCreacion, u.UltimoAcceso);
    }

    private static void ValidarPassword(string? password)
    {
        if (SeguridadUtil.ValidarPolitica(password) is { } error)
        {
            throw new ReglaNegocioException(error);
        }
    }

    private static string? LimpiarPieFirma(string? pieFirma)
    {
        var valor = SeguridadUtil.Texto(pieFirma);
        if (valor.Length > 100)
        {
            throw new ReglaNegocioException("El pie de firma no puede superar 100 caracteres.");
        }
        return valor == "" ? null : valor;
    }

    private void Auditar(string actor, string operacion, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Seguridad, actor, operacion, "EXITOSO", detalle, ip);
}
