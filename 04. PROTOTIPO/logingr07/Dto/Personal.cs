namespace Ec.Edu.Monster.G07.Logingr07.Dto;

/// <summary>Elemento de un combo (género, estado civil, departamento...).</summary>
public record CatalogoDTO(string Codigo, string Descripcion);

/// <summary>Fila del listado de departamentos.</summary>
public record DepartamentoFilaDTO(string Codigo, string Descripcion, long Cargos, long Empleados);

public record DepartamentoFormDTO(string? CodigoDepartamento, string? Descripcion);

/// <summary>Fila del listado de cargos.</summary>
public record CargoDTO(string CodigoCargo, string Descripcion, string CodigoDepartamento, string Departamento,
    long Empleados);

public record CargoFormDTO(string? CodigoCargo, string? Descripcion, string? CodigoDepartamento);

/// <summary>Fila de la grilla de datos académicos.</summary>
public record AcademicoDTO(string? CodigoNivel, string? Nivel, string? Institucion, string? Titulo);

/// <summary>Fila de la grilla de datos familiares.</summary>
public record FamiliarDTO(string? CodigoParentesco, string? Parentesco, string? Apellidos, string? Nombres,
    string? FechaNacimiento);

/// <summary>Empleado activo sin cuenta, para el combo de «Nuevo usuario».</summary>
public record EmpleadoDTO(string CodigoEmpleado, string NombreCompleto, string Cedula, string Email, string Cargo);

/// <summary>Ficha completa del empleado con las descripciones de sus códigos.</summary>
public record EmpleadoFichaDTO(string CodigoEmpleado, string Cedula, string Apellidos, string Nombres,
    DateOnly FechaNacimiento, string? CodigoGenero, string? Genero, string? CodigoEstadoCivil, string? EstadoCivil,
    string? CodigoTipoSangre, decimal? Peso, decimal? Estatura,
    string? RegistroProfesional, string Estado, string CodigoDepartamento, string Departamento,
    string CodigoCargo, string Cargo, string? Direccion, string? Telefono, string Email, bool TieneUsuario,
    List<AcademicoDTO> Academicos, List<FamiliarDTO> Familiares);

/// <summary>Datos que envía el formulario de empleados (todos como texto; los valida el servicio).</summary>
public record EmpleadoFormDTO(string? Cedula, string? Apellidos, string? Nombres, string? FechaNacimiento,
    string? CodigoGenero, string? CodigoEstadoCivil, string? CodigoTipoSangre, string? Peso, string? Estatura,
    string? RegistroProfesional, string? Estado, string? CodigoDepartamento, string? CodigoCargo,
    string? Direccion, string? Telefono, string? Email, List<AcademicoDTO>? Academicos,
    List<FamiliarDTO>? Familiares);
