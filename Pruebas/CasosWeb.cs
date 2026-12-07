using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace AerolineaVIP.Pruebas;

public class CasosWeb(EntornoMongo mongo) : IClassFixture<EntornoMongo>
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private const string Login = "/Identity/Account/Login";
    private const string Registro = "/Identity/Account/Register";
    private static string? SqlPruebas => Environment.GetEnvironmentVariable("AEROLINEAVIP_SQL_PRUEBAS");
    public static bool HaySqlAislado => !string.IsNullOrWhiteSpace(SqlPruebas);

    private WebApplicationFactory<CuentaService> Aplicacion(bool conSql = false)
    {
        var sql = "Server=tcp:127.0.0.1,54988;Database=AerolineaVIP_Pruebas_SinIdentity;Integrated Security=True;Encrypt=False;Connect Timeout=1;ConnectRetryCount=0";
        if (conSql)
        {
            var aislada = new SqlConnectionStringBuilder(SqlPruebas);
            Assert.StartsWith("AerolineaVIP_Pruebas_", aislada.InitialCatalog);
            sql = aislada.ConnectionString;
        }

        // Program lee la conexión antes de construir el host. Aplicar la configuración antes de iniciarlo.
        var configuracion = new Dictionary<string, string>
        {
            ["DOTNET_ENVIRONMENT"] = "Testing",
            ["ASPNETCORE_ENVIRONMENT"] = "Testing",
            ["ConnectionStrings__DefaultConnection"] = sql,
            ["MongoDb__ConnectionString"] = mongo.Conexion,
            ["MongoDb__DatabaseName"] = mongo.Nombre
        };
        var anterior = configuracion.Keys.ToDictionary(clave => clave, clave => Environment.GetEnvironmentVariable(clave));
        var aplicacion = new WebApplicationFactory<CuentaService>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.ConfigureLogging(o => o.ClearProviders());
            host.ConfigureServices(s => s.AddDataProtection().UseEphemeralDataProtectionProvider());
        });

        try
        {
            foreach (var (clave, valor) in configuracion) Environment.SetEnvironmentVariable(clave, valor);
            using var alcance = aplicacion.Services.CreateScope();
            var identidad = alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(new SqlConnectionStringBuilder(sql).InitialCatalog, identidad.Database.GetDbConnection().Database);
            Assert.Equal(mongo.Nombre, alcance.ServiceProvider.GetRequiredService<AerolineaMongoContext>().Database.DatabaseNamespace.DatabaseName);
            return aplicacion;
        }
        catch
        {
            aplicacion.Dispose();
            throw;
        }
        finally
        {
            foreach (var (clave, valor) in anterior) Environment.SetEnvironmentVariable(clave, valor);
        }
    }

    private static HttpClient Cliente(WebApplicationFactory<CuentaService> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static async Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string pagina, string accion,
        Dictionary<string, string> campos)
    {
        using var formulario = await cliente.GetAsync(pagina, Cancelacion);
        formulario.EnsureSuccessStatusCode();
        var html = await formulario.Content.ReadAsStringAsync(Cancelacion);
        var token = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        Assert.True(token.Success, "Falta el token antifalsificación de la página " + pagina);
        campos["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        using var cuerpo = new FormUrlEncodedContent(campos);
        return await cliente.PostAsync(accion, cuerpo, Cancelacion);
    }

    private static string ClaveFicticia() => "Pruebas!7aZ" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

    private static async Task<(string Usuario, string Clave)> UsuarioAsync(WebApplicationFactory<CuentaService> app, string rol)
    {
        await using var ambito = app.Services.CreateAsyncScope();
        var gestor = ambito.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var cuenta = new IdentityUser
        {
            UserName = "prueba" + EntornoMongo.Id()[^12..], Email = EntornoMongo.Id() + "@example.invalid", EmailConfirmed = true
        };
        var clave = ClaveFicticia();
        var registro = await gestor.CreateAsync(cuenta, clave);
        Assert.True(registro.Succeeded, string.Join(", ", registro.Errors.Select(x => x.Code)));
        Assert.True((await gestor.AddToRoleAsync(cuenta, rol)).Succeeded);
        return (cuenta.UserName, clave);
    }

    private static Task<HttpResponseMessage> IngresarAsync(HttpClient cliente, string usuario, string clave) =>
        EnviarAsync(cliente, Login, Login, new Dictionary<string, string>
        {
            ["Input.UserName"] = usuario, ["Input.Password"] = clave
        });

    [Fact(Skip = "Se requiere SQL Server aislado para comprobar el registro real.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_001_Registro_Valido_Crea_Solo_Pasajero()
    {
        await using var app = Aplicacion(true);
        using var cliente = Cliente(app);
        var nombre = "registro" + EntornoMongo.Id()[^10..];
        var clave = ClaveFicticia();
        var campos = new Dictionary<string, string>
        {
            ["Input.UserName"] = nombre, ["Input.Email"] = nombre + "@example.invalid",
            ["Input.Password"] = clave, ["Input.ConfirmPassword"] = clave, ["Input.Rol"] = RolesSistema.Superusuario
        };
        using var rechazado = await EnviarAsync(cliente, Registro, Registro, campos);
        Assert.Equal(HttpStatusCode.OK, rechazado.StatusCode);

        campos["Input.Rol"] = RolesSistema.Pasajero;
        using var registro = await EnviarAsync(cliente, Registro, Registro, campos);
        Assert.Equal(HttpStatusCode.Redirect, registro.StatusCode);
        await using var ambito = app.Services.CreateAsyncScope();
        var gestor = ambito.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var cuenta = await gestor.FindByNameAsync(nombre);
        Assert.NotNull(cuenta);
        Assert.Equal(RolesSistema.Pasajero, Assert.Single(await gestor.GetRolesAsync(cuenta)));
    }

    [Fact(Skip = "Se requiere SQL Server aislado para iniciar sesión con Identity.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_002_Login_Valido_Permite_Acceso_Al_Area_Autorizada()
    {
        await using var app = Aplicacion(true);
        foreach (var rol in RolesSistema.Todos)
        {
            using var cliente = Cliente(app);
            var (usuario, clave) = await UsuarioAsync(app, rol);
            using var ingreso = await IngresarAsync(cliente, usuario, clave);
            Assert.Equal(HttpStatusCode.Redirect, ingreso.StatusCode);
            using var area = await cliente.GetAsync(rol is RolesSistema.Superusuario or RolesSistema.Administrador ? "/Dashboard" : "/Reservas", Cancelacion);
            Assert.Equal(HttpStatusCode.OK, area.StatusCode);
        }
    }

    [Fact(Skip = "Se requiere una cuenta real en SQL Server aislado.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_003_Credenciales_Incorrectas_Denegadas()
    {
        await using var app = Aplicacion(true);
        using var cliente = Cliente(app);
        var (usuario, _) = await UsuarioAsync(app, RolesSistema.Pasajero);
        using var ingreso = await IngresarAsync(cliente, usuario, "Incorrecta#789");
        Assert.Equal(HttpStatusCode.OK, ingreso.StatusCode);
        var html = await ingreso.Content.ReadAsStringAsync(Cancelacion);
        Assert.DoesNotContain("SqlException", html);
        Assert.DoesNotContain("Incorrecta#789", html);
        using var area = await cliente.GetAsync("/Reservas", Cancelacion);
        Assert.Equal(HttpStatusCode.Redirect, area.StatusCode);
        Assert.Contains("/Identity/Account/Login", area.Headers.Location!.ToString());
    }

    [Fact(Skip = "Se requiere una sesión de pasajero real en SQL Server aislado.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_004_Pasajero_No_Abre_El_Dashboard()
    {
        await using var app = Aplicacion(true);
        using var cliente = Cliente(app);
        var (usuario, clave) = await UsuarioAsync(app, RolesSistema.Pasajero);
        using var ingreso = await IngresarAsync(cliente, usuario, clave);
        Assert.Equal(HttpStatusCode.Redirect, ingreso.StatusCode);
        using var area = await cliente.GetAsync("/Dashboard", Cancelacion);
        Assert.Equal(HttpStatusCode.Redirect, area.StatusCode);
        Assert.Contains("AccessDenied", area.Headers.Location!.ToString());
    }

    [Fact(Skip = "Se requiere Counter y cliente autenticados contra SQL Server aislado.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_023_Counter_Reserva_Para_Un_Pasajero_Y_Se_Registra()
    {
        await using var app = Aplicacion(true);
        using var cliente = Cliente(app);
        var (counter, clave) = await UsuarioAsync(app, RolesSistema.Counter);
        var (titular, _) = await UsuarioAsync(app, RolesSistema.Pasajero);
        using var ingreso = await IngresarAsync(cliente, counter, clave);
        Assert.Equal(HttpStatusCode.Redirect, ingreso.StatusCode);
        var vuelo = await mongo.VueloAsync();
        var pasajero = EntornoMongo.Pasajero();
        using var respuesta = await EnviarAsync(cliente, "/Reservas/Create?vueloId=" + vuelo._id, "/Reservas/Create",
            new Dictionary<string, string>
            {
                ["vueloId"] = vuelo._id, ["asiento"] = "1", ["cliente"] = titular,
                ["numeroDocumento"] = pasajero.numeroDocumento, ["nombres"] = pasajero.nombres, ["apellidos"] = pasajero.apellidos
            });
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains("/Reservas/Details/", respuesta.Headers.Location!.ToString());
        var id = respuesta.Headers.Location.ToString().Split('/').Last();
        await using var ambito = app.Services.CreateAsyncScope();
        var gestor = ambito.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var cuentaTitular = await gestor.FindByNameAsync(titular);
        var cuentaCounter = await gestor.FindByNameAsync(counter);
        Assert.NotNull(await mongo.Reservas.ObtenerAsync(id, cuentaTitular!.Id, false));
        var evento = await mongo.Datos.Auditoria.Find(a => a.entidadId == id).SingleAsync(Cancelacion);
        Assert.Equal(cuentaCounter!.Id, evento.actorId);
    }

    [Fact(Skip = "Se requiere autenticación real para enviar el formulario protegido de reserva.", SkipUnless = nameof(HaySqlAislado))]
    public async Task CP_027_Post_Invalido_Sin_JavaScript_No_Hace_Cambios()
    {
        await using var app = Aplicacion(true);
        using var cliente = Cliente(app);
        var (usuario, clave) = await UsuarioAsync(app, RolesSistema.Pasajero);
        using var ingreso = await IngresarAsync(cliente, usuario, clave);
        Assert.Equal(HttpStatusCode.Redirect, ingreso.StatusCode);
        var vuelo = await mongo.VueloAsync();
        var pasajero = EntornoMongo.Pasajero();
        using var rechazo = await EnviarAsync(cliente, "/Reservas/Create?vueloId=" + vuelo._id, "/Reservas/Create",
            new Dictionary<string, string>
            {
                ["vueloId"] = vuelo._id, ["asiento"] = "1", ["nombres"] = pasajero.nombres, ["apellidos"] = pasajero.apellidos
            });
        Assert.Equal(HttpStatusCode.OK, rechazo.StatusCode);
        var html = await rechazo.Content.ReadAsStringAsync(Cancelacion);
        Assert.Contains(@"data-valmsg-for=""numeroDocumento""", html);
        Assert.Contains("field-validation-error", html);
        Assert.False(await mongo.Datos.Asignaciones.Find(a => a.vueloId == vuelo._id).AnyAsync(Cancelacion));
    }

    [Fact]
    public async Task CP_029_Salida_Razor_Incluye_Viewport_Y_Navegacion()
    {
        await using var app = Aplicacion();
        using var cliente = Cliente(app);
        var html = await cliente.GetStringAsync("/", Cancelacion);
        Assert.Contains(@"name=""viewport""", html);
        Assert.Contains(@"id=""tituloBusqueda""", html);
        Assert.Contains("navbar-toggler", html);
        using var protegido = await cliente.GetAsync("/Reservas", Cancelacion);
        Assert.Equal(HttpStatusCode.Redirect, protegido.StatusCode);
    }

    [Fact]
    public async Task CP_030_Controles_Con_Etiquetas_Asociadas()
    {
        await using var app = Aplicacion();
        using var cliente = Cliente(app);
        var html = await cliente.GetStringAsync("/", Cancelacion);
        foreach (var campo in new[] { "origen", "destino", "fecha", "pasajeros" })
        {
            Assert.Contains($"for=\"{campo}\"", html);
            Assert.Contains($"id=\"{campo}\"", html);
        }
        Assert.Contains("<html lang=\"es\"", html);
    }
}
