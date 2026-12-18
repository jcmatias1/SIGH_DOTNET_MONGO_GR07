using System.Globalization;
using System.Text.RegularExpressions;

namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>
/// Mantenimiento de empleados (opción P003). CRUD sobre PEEMP_EMPLE con borrado lógico: «Borrar» no elimina el
/// documento, cambia PEEMP_ESTADO a I (inactivo). Un empleado con cuenta de usuario activa no se puede
/// desactivar hasta que se desactive su cuenta en Seguridad.
/// </summary>
public class EmpleadoServicio(EmpleadoRepositorio empleados, RepositorioMongo<Genero> generos,
    RepositorioMongo<EstadoCivil> estadosCiviles, RepositorioMongo<TipoSangre> tiposSangre,
    RepositorioMongo<NivelEstudio> niveles, RepositorioMongo<Parentesco> parentescos, CargoRepositorio cargos,
    DepartamentoRepositorio departamentos, UsuarioRepositorio usuarios, DatoAcademicoRepositorio datosAcademicos,
    FamiliarRepositorio datosFamiliares, AuditoriaServicio auditoria)
{
    private const string Activo = "A";
    private const string Inactivo = "I";

    /// <summary>LISTAR: todos los empleados (activos e inactivos) con las descripciones de sus códigos.</summary>
    public List<EmpleadoFichaDTO> Listar()
    {
        var nombresGenero = generos.Todos().ToDictionary(g => g.CodigoGenero, g => g.Descripcion);
        var nombresEstado = estadosCiviles.Todos().ToDictionary(e => e.CodigoEstadoCivil, e => e.Descripcion);
        var nombresNivel = niveles.Todos().ToDictionary(n => n.CodigoNivel, n => n.Descripcion);
        var nombresParentesco = parentescos.Todos().ToDictionary(p => p.CodigoParentesco, p => p.Descripcion);
        var nombresDepartamento = departamentos.Todos().ToDictionary(d => d.CodigoDepartamento, d => d.Descripcion);
        var nombresCargo = cargos.Todos().ToDictionary(c => c.Id, c => c.Descripcion);
        var conUsuario = usuarios.Todos().Select(u => u.CodigoEmpleado).ToHashSet();

        var academicos = datosAcademicos.TodosOrdenados(a => a.Codigo!).ToLookup(a => a.CodigoEmpleado,
            a => new AcademicoDTO(a.CodigoNivel, Nombre(nombresNivel, a.CodigoNivel), a.Institucion, a.Titulo));
        var familiares = datosFamiliares.TodosOrdenados(f => f.Codigo!).ToLookup(f => f.CodigoEmpleado,
            f => new FamiliarDTO(f.CodigoParentesco, Nombre(nombresParentesco, f.CodigoParentesco), f.Apellidos,
                f.Nombres, f.FechaNacimiento.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

        return empleados.TodosPorNombre().ConvertAll(e => new EmpleadoFichaDTO(e.CodigoEmpleado, e.Cedula,
            e.Apellidos, e.Nombres, e.FechaNacimiento, e.CodigoGenero, Nombre(nombresGenero, e.CodigoGenero),
            e.CodigoEstadoCivil, Nombre(nombresEstado, e.CodigoEstadoCivil), e.CodigoTipoSangre, e.Peso, e.Estatura,
            e.RegistroProfesional, e.EstadoEmpleado, e.CodigoDepartamento,
            Nombre(nombresDepartamento, e.CodigoDepartamento), e.CodigoCargo,
            nombresCargo.GetValueOrDefault(new CargoId(e.CodigoDepartamento, e.CodigoCargo), e.CodigoCargo),
            e.Direccion, e.Telefono, e.Email, conUsuario.Contains(e.CodigoEmpleado),
            academicos[e.CodigoEmpleado].ToList(), familiares[e.CodigoEmpleado].ToList()));
    }

    public List<CatalogoDTO> Generos() => generos.TodosOrdenados(g => g.Descripcion)
        .ConvertAll(g => new CatalogoDTO(g.CodigoGenero, g.Descripcion));

    public List<CatalogoDTO> EstadosCiviles() => estadosCiviles.TodosOrdenados(e => e.Descripcion)
        .ConvertAll(e => new CatalogoDTO(e.CodigoEstadoCivil, e.Descripcion));

    public List<CatalogoDTO> TiposSangre() => tiposSangre.TodosOrdenados(t => t.CodigoTipoSangre)
        .ConvertAll(t => new CatalogoDTO(t.CodigoTipoSangre, t.Descripcion));

    public List<CatalogoDTO> Niveles() => niveles.TodosOrdenados(n => n.CodigoNivel)
        .ConvertAll(n => new CatalogoDTO(n.CodigoNivel, n.Descripcion));

    public List<CatalogoDTO> Parentescos() => parentescos.TodosOrdenados(p => p.Descripcion)
        .ConvertAll(p => new CatalogoDTO(p.CodigoParentesco, p.Descripcion));

    /// <summary>Código que tendrá el próximo empleado: EMP + 7 dígitos (EMP0000007).</summary>
    public string SiguienteCodigo()
    {
        var digitos = Regex.Replace(empleados.UltimoCodigo() ?? "", "[^0-9]", "");
        var ultimo = digitos == "" ? 0 : int.Parse(digitos, CultureInfo.InvariantCulture);
        return "EMP" + (ultimo + 1).ToString("D7", CultureInfo.InvariantCulture);
    }

    /// <summary>GUARDAR: registra un empleado nuevo (activo).</summary>
    public EmpleadoFichaDTO Crear(EmpleadoFormDTO datos, string actor, string? ip)
    {
        var empleado = new Empleado { CodigoEmpleado = SiguienteCodigo(), EstadoEmpleado = Activo };
        Aplicar(empleado, datos);
        var academicos = ValidarAcademicos(datos.Academicos);
        var familiares = ValidarFamiliares(datos.Familiares);
        empleados.Insertar(empleado);
        GuardarHijos(empleado.CodigoEmpleado, academicos, familiares);
        Auditar(actor, "CREAR EMPLEADO", $"Se registró el empleado {Describir(empleado)} (cédula {empleado.Cedula})", ip);
        return Listar().Single(f => f.CodigoEmpleado == empleado.CodigoEmpleado);
    }

    /// <summary>ACTUALIZAR: modifica todos los datos menos el código; permite reactivar un empleado inactivo.</summary>
    public void Actualizar(string codigoEmpleado, EmpleadoFormDTO datos, string actor, string? ip)
    {
        var empleado = Buscar(codigoEmpleado);
        var estadoAnterior = empleado.EstadoEmpleado;
        Aplicar(empleado, datos);
        var estado = Mayusculas(datos.Estado);
        if (estado is not (Activo or Inactivo))
        {
            throw new ReglaNegocioException("Seleccione el estado del empleado (Activo o Inactivo).");
        }
        if (estado == Inactivo && estadoAnterior == Activo)
        {
            ValidarSinCuentaActiva(empleado);
        }
        empleado.EstadoEmpleado = estado;
        var academicos = ValidarAcademicos(datos.Academicos);
        var familiares = ValidarFamiliares(datos.Familiares);
        empleados.Guardar(empleado);
        GuardarHijos(empleado.CodigoEmpleado, academicos, familiares);
        var cambioEstado = estado == estadoAnterior ? ""
            : $" Estado: {NombreEstado(estadoAnterior)} -> {NombreEstado(estado)}.";
        Auditar(actor, "MODIFICAR EMPLEADO",
            $"Se actualizaron los datos del empleado {Describir(empleado)}.{cambioEstado}", ip);
    }

    /// <summary>BORRAR: borrado lógico, el empleado pasa a Inactivo y se conserva su historial.</summary>
    public void Borrar(string codigoEmpleado, string actor, string? ip)
    {
        var empleado = Buscar(codigoEmpleado);
        if (empleado.EstadoEmpleado == Inactivo)
        {
            throw new ReglaNegocioException($"El empleado {empleado.CodigoEmpleado} ya está inactivo.");
        }
        ValidarSinCuentaActiva(empleado);
        empleado.EstadoEmpleado = Inactivo;
        empleados.Guardar(empleado);
        Auditar(actor, "BORRAR EMPLEADO", $"Borrado lógico del empleado {Describir(empleado)} (estado: Inactivo)", ip);
    }

    private void ValidarSinCuentaActiva(Empleado empleado)
    {
        if (usuarios.ExisteDeEmpleadoConEstadoDistinto(empleado.CodigoEmpleado, EstadoCuenta.Inactivo))
        {
            throw new ReglaNegocioException($"El empleado {empleado.CodigoEmpleado} tiene una cuenta de usuario activa. "
                + "Desactive primero su cuenta en Seguridad > Administrar usuarios.");
        }
    }

    /// <summary>Valida y copia los datos del formulario al empleado.</summary>
    private void Aplicar(Empleado e, EmpleadoFormDTO d)
    {
        var cedula = SeguridadUtil.Texto(d.Cedula);
        // Los registros anteriores pueden tener cédulas de prueba: el dígito verificador solo se valida si cambia
        if ((cedula != e.Cedula || cedula == "") && !CedulaValida(cedula))
        {
            throw new ReglaNegocioException(
                "La cédula no es válida: debe tener 10 dígitos y un dígito verificador correcto.");
        }
        if (empleados.ExisteCedula(cedula, e.CodigoEmpleado))
        {
            throw new ReglaNegocioException($"Ya existe un empleado con la cédula {cedula}.");
        }
        var apellidos = ValidarNombre(d.Apellidos, "Los apellidos");
        var nombres = ValidarNombre(d.Nombres, "Los nombres");
        var fecha = LeerFecha(d.FechaNacimiento) ?? throw new ReglaNegocioException("Ingrese la fecha de nacimiento.");
        var edad = Edad(fecha);
        if (edad is < 18 or > 100)
        {
            throw new ReglaNegocioException(
                "La fecha de nacimiento no es válida: el empleado debe tener entre 18 y 100 años.");
        }
        var genero = Mayusculas(d.CodigoGenero);
        if (!generos.ExistePorId(genero))
        {
            throw new ReglaNegocioException("Seleccione el género.");
        }
        var estadoCivil = Mayusculas(d.CodigoEstadoCivil);
        if (!estadosCiviles.ExistePorId(estadoCivil))
        {
            throw new ReglaNegocioException("Seleccione el estado civil.");
        }
        var tipoSangre = Mayusculas(d.CodigoTipoSangre);
        if (!tiposSangre.ExistePorId(tipoSangre))
        {
            throw new ReglaNegocioException("Seleccione el tipo de sangre.");
        }
        var peso = LeerDecimal(d.Peso, "El peso", 2m, 300m);
        var estatura = LeerDecimal(d.Estatura, "La estatura", 0.40m, 2.50m);
        var registro = Mayusculas(d.RegistroProfesional);
        if (registro.Length > 30 || !Regex.IsMatch(registro, @"^[A-Z0-9\-/.]*$"))
        {
            throw new ReglaNegocioException(
                "El registro profesional admite hasta 30 letras, números y los signos - / .");
        }
        var cargo = new CargoId(Mayusculas(d.CodigoDepartamento), Mayusculas(d.CodigoCargo));
        if (!cargos.ExistePorId(cargo))
        {
            throw new ReglaNegocioException("Seleccione el cargo del empleado.");
        }
        var direccion = SeguridadUtil.TextoSimple(d.Direccion);
        if (direccion.Length > 150)
        {
            throw new ReglaNegocioException("La dirección no puede superar 150 caracteres.");
        }
        var telefono = SeguridadUtil.Texto(d.Telefono);
        if (telefono != "" && !Regex.IsMatch(telefono, "^[0-9]{7,10}$"))
        {
            throw new ReglaNegocioException("El teléfono debe tener entre 7 y 10 dígitos.");
        }
        var email = SeguridadUtil.Texto(d.Email).ToLowerInvariant();
        if (email.Length > 100 || !Regex.IsMatch(email, @"^[a-z0-9._%+\-]+@[a-z0-9.\-]+\.[a-z]{2,}$"))
        {
            throw new ReglaNegocioException("Ingrese un email válido. Ejemplo: nombre@monstersalud.ec");
        }
        if (empleados.ExisteEmail(email, e.CodigoEmpleado))
        {
            throw new ReglaNegocioException($"El email {email} ya pertenece a otro empleado.");
        }

        e.Cedula = cedula;
        e.Apellidos = apellidos;
        e.Nombres = nombres;
        e.FechaNacimiento = fecha;
        e.CodigoGenero = genero;
        e.CodigoEstadoCivil = estadoCivil;
        e.CodigoTipoSangre = tipoSangre;
        e.Peso = peso;
        e.Estatura = estatura;
        e.RegistroProfesional = NullSiVacio(registro);
        e.CodigoDepartamento = cargo.CodigoDepartamento;
        e.CodigoCargo = cargo.CodigoCargo;
        e.Direccion = NullSiVacio(direccion);
        e.Telefono = NullSiVacio(telefono);
        e.Email = email;
    }

    /// <summary>Valida las filas de la grilla de datos académicos.</summary>
    private List<DatoAcademico> ValidarAcademicos(List<AcademicoDTO>? filas) => (filas ?? []).Select((f, i) =>
    {
        var prefijo = $"Datos académicos, fila {i + 1}: ";
        var nivel = SeguridadUtil.Texto(f.CodigoNivel);
        if (!niveles.ExistePorId(nivel))
        {
            throw new ReglaNegocioException(prefijo + "seleccione el nivel de estudio.");
        }
        var institucion = SeguridadUtil.TextoSimple(f.Institucion);
        if (institucion.Length is < 3 or > 100)
        {
            throw new ReglaNegocioException(prefijo + "la institución debe tener de 3 a 100 caracteres.");
        }
        var titulo = SeguridadUtil.TextoSimple(f.Titulo);
        if (titulo.Length is < 3 or > 100)
        {
            throw new ReglaNegocioException(prefijo + "el título debe tener de 3 a 100 caracteres.");
        }
        return new DatoAcademico { CodigoNivel = nivel, Institucion = institucion, Titulo = titulo };
    }).ToList();

    /// <summary>Valida las filas de la grilla de datos familiares.</summary>
    private List<Familiar> ValidarFamiliares(List<FamiliarDTO>? filas) => (filas ?? []).Select((f, i) =>
    {
        var prefijo = $"Datos familiares, fila {i + 1}: ";
        var parentesco = SeguridadUtil.Texto(f.CodigoParentesco);
        if (!parentescos.ExistePorId(parentesco))
        {
            throw new ReglaNegocioException(prefijo + "seleccione el parentesco.");
        }
        var apellidos = ValidarNombre(f.Apellidos, prefijo + "los apellidos");
        var nombres = ValidarNombre(f.Nombres, prefijo + "los nombres");
        var fecha = LeerFecha(f.FechaNacimiento)
            ?? throw new ReglaNegocioException(prefijo + "ingrese la fecha de nacimiento.");
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (fecha > hoy || fecha < hoy.AddYears(-120))
        {
            throw new ReglaNegocioException(prefijo + "la fecha de nacimiento no es válida.");
        }
        return new Familiar
        {
            CodigoParentesco = parentesco, Apellidos = apellidos, Nombres = nombres, FechaNacimiento = fecha
        };
    }).ToList();

    /// <summary>Reemplaza las filas de las grillas del empleado por las que envió el formulario.</summary>
    private void GuardarHijos(string codigoEmpleado, List<DatoAcademico> academicos, List<Familiar> familiares)
    {
        datosAcademicos.BorrarDeEmpleado(codigoEmpleado);
        datosFamiliares.BorrarDeEmpleado(codigoEmpleado);
        foreach (var academico in academicos)
        {
            academico.CodigoEmpleado = codigoEmpleado;
            datosAcademicos.Insertar(academico);
        }
        foreach (var familiar in familiares)
        {
            familiar.CodigoEmpleado = codigoEmpleado;
            datosFamiliares.Insertar(familiar);
        }
    }

    /// <summary>
    /// Cédula ecuatoriana: 10 dígitos, provincia 01-24 o 30, tercer dígito menor a 6 y verificador módulo 10.
    /// </summary>
    private static bool CedulaValida(string cedula)
    {
        if (!Regex.IsMatch(cedula, "^[0-9]{10}$"))
        {
            return false;
        }
        var provincia = int.Parse(cedula[..2], CultureInfo.InvariantCulture);
        if (provincia is (< 1 or > 24) and not 30 || cedula[2] >= '6')
        {
            return false;
        }
        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var digito = (cedula[i] - '0') * (i % 2 == 0 ? 2 : 1);
            suma += digito > 9 ? digito - 9 : digito;
        }
        return (10 - suma % 10) % 10 == cedula[9] - '0';
    }

    private static string ValidarNombre(string? valor, string campo)
    {
        var nombre = SeguridadUtil.TextoSimple(valor).ToUpperInvariant();
        if (nombre.Length is < 2 or > 60)
        {
            throw new ReglaNegocioException(campo + " son obligatorios (de 2 a 60 caracteres).");
        }
        if (!Regex.IsMatch(nombre, "^[A-ZÁÉÍÓÚÜÑ ]+$"))
        {
            throw new ReglaNegocioException(campo + " solo admiten letras y espacios.");
        }
        return nombre;
    }

    /// <summary>Número obligatorio dentro de un rango, con 2 decimales (acepta coma o punto).</summary>
    private static decimal LeerDecimal(string? valor, string campo, decimal minimo, decimal maximo)
    {
        if (!decimal.TryParse(SeguridadUtil.Texto(valor).Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var numero))
        {
            throw new ReglaNegocioException(campo + " es obligatorio y debe ser un número.");
        }
        if (numero < minimo || numero > maximo)
        {
            throw new ReglaNegocioException(FormattableString.Invariant(
                $"{campo} debe estar entre {minimo} y {maximo}."));
        }
        return Math.Round(numero, 2, MidpointRounding.AwayFromZero) + 0.00m; // + 0.00m conserva siempre 2 decimales
    }

    private static DateOnly? LeerFecha(string? valor) => DateOnly.TryParseExact(SeguridadUtil.Texto(valor),
        "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;

    private static int Edad(DateOnly nacimiento)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var edad = hoy.Year - nacimiento.Year;
        return (hoy.Month, hoy.Day).CompareTo((nacimiento.Month, nacimiento.Day)) < 0 ? edad - 1 : edad;
    }

    private Empleado Buscar(string codigoEmpleado) => empleados.BuscarPorId(Mayusculas(codigoEmpleado))
        ?? throw new ReglaNegocioException("El empleado no existe.");

    private void Auditar(string actor, string operacion, string detalle, string? ip) =>
        auditoria.Registrar(AuditoriaServicio.Personal, actor, operacion, "EXITOSO", detalle, ip);

    private static string Nombre(Dictionary<string, string> nombres, string? codigo) =>
        codigo == null ? "" : nombres.GetValueOrDefault(codigo, codigo);

    private static string Describir(Empleado e) => $"{e.CodigoEmpleado} - {e.Apellidos} {e.Nombres}";

    private static string NombreEstado(string estado) => estado == Activo ? "Activo" : "Inactivo";

    private static string Mayusculas(string? valor) => SeguridadUtil.Texto(valor).ToUpperInvariant();

    private static string? NullSiVacio(string valor) => valor == "" ? null : valor;
}
