/*
 * SIGH - Hospital General Monster Salud
 * Talleres Login y CRUD MVC en C# (ASP.NET Core) con MongoDB - Grupo GR07
 */
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

MongoContexto.RegistrarConvenciones();

var builder = WebApplication.CreateBuilder(args);
var servicios = builder.Services;

servicios.AddControllersWithViews(o =>
    {
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        o.Conventions.Add(new ConvencionControlador());
    })
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = _ =>
        new BadRequestObjectResult(new { mensaje = "Los datos enviados no tienen el formato correcto." }));
servicios.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All)); // deja tildes y ñ legibles en el HTML

// Repositorios y servicios no guardan estado de la petición, por eso son únicos para toda la aplicación
servicios.AddSingleton<MongoContexto>();
servicios.AddSingleton(typeof(RepositorioMongo<>)); // catálogos sin consultas propias
servicios.AddSingleton<DepartamentoRepositorio>();
servicios.AddSingleton<CargoRepositorio>();
servicios.AddSingleton<EmpleadoRepositorio>();
servicios.AddSingleton<DatoAcademicoRepositorio>();
servicios.AddSingleton<FamiliarRepositorio>();
servicios.AddSingleton<UsuarioRepositorio>();
servicios.AddSingleton<PerfilRepositorio>();
servicios.AddSingleton<UsuPerRepositorio>();
servicios.AddSingleton<OpcPerRepositorio>();
servicios.AddSingleton<OpcionRepositorio>();
servicios.AddSingleton<SesionRepositorio>();
servicios.AddSingleton<AuditoriaRepositorio>();
servicios.AddSingleton<TokenRecuperacionRepositorio>();

servicios.AddSingleton<AuditoriaServicio>();
servicios.AddSingleton<AutenticacionServicio>();
servicios.AddSingleton<MenuServicio>();
servicios.AddSingleton<RecuperacionPasswordServicio>();
servicios.AddSingleton<UsuarioServicio>();
servicios.AddSingleton<PerfilServicio>();
servicios.AddSingleton<DepartamentoServicio>();
servicios.AddSingleton<CargoServicio>();
servicios.AddSingleton<EmpleadoServicio>();

servicios.AddSingleton<DatosIniciales>();
servicios.AddSingleton<AlmacenSesiones>();
servicios.AddHostedService(p => p.GetRequiredService<AlmacenSesiones>());

var app = builder.Build();

try
{
    app.Services.GetRequiredService<DatosIniciales>().Cargar();
}
catch (Exception ex) when (ex is TimeoutException or MongoException)
{
    app.Logger.LogCritical("[SIGH] No se pudo usar MongoDB. Verifique que el servidor esté encendido y que "
        + "MongoDB:Uri sea correcta en appsettings.json. Detalle: {Error}", ex.Message);
    return 1;
}

app.UseStaticFiles();
app.UseMiddleware<SeguridadMiddleware>();
app.UseRouting(); // después del control de acceso, que puede cambiar la ruta a «acceso denegado»
app.MapControllers();
app.Run();
return 0;
