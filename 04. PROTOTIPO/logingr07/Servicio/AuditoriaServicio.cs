namespace Ec.Edu.Monster.G07.Logingr07.Servicio;

/// <summary>Registro y consulta de la auditoría (RF-AUD-001, RF-AUD-004).</summary>
public class AuditoriaServicio(AuditoriaRepositorio auditorias, UsuarioRepositorio usuarios)
{
    public const string Seguridad = "SEGURIDAD";
    public const string Personal = "PERSONAL";

    public void Registrar(string modulo, string? codigoUsuario, string operacion, string resultado, string detalle,
        string? ip)
    {
        auditorias.Insertar(new Auditoria
        {
            CodigoUsuario = codigoUsuario != null && usuarios.ExistePorId(codigoUsuario) ? codigoUsuario : null,
            FechaHora = DateTime.Now,
            Modulo = modulo,
            Operacion = operacion,
            Resultado = resultado,
            Detalle = detalle.Length > 500 ? detalle[..500] : detalle,
            DireccionIp = ip
        });
    }

    /// <summary>Últimos 300 eventos, del más reciente al más antiguo (RF-AUD-002).</summary>
    public List<AuditoriaDTO> ListarRecientes() => auditorias.Recientes(300).ConvertAll(a => new AuditoriaDTO(
        a.CodigoEvento, a.FechaHora, a.CodigoUsuario, a.Modulo, a.Operacion, a.Resultado, a.Detalle, a.DireccionIp));
}
