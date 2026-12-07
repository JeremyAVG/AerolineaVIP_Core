using System.Security.Claims;
using AerolineaVIP_Core.Controllers;
using AerolineaVIP_Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AerolineaVIP.Pruebas;

public class PruebasUnitarias
{
    [Fact]
    public void PU_01_Capacidad_Rechaza_Ocho_Asientos()
    {
        var avion = EntornoMongo.Aeronave("AV-01");
        Assert.True(avion.PuedeAsignarse());
        avion.asientos.Add(new AsientoAeronave { numeroAsiento = 8 });
        Assert.False(avion.PuedeAsignarse());
    }

    [Fact]
    public void PU_02_Fecha_Debe_Coincidir_Con_Dia_Operacion()
    {
        var martes = EntornoMongo.Proximo(DayOfWeek.Tuesday);
        var ruta = new Ruta { frecuencias = [new FrecuenciaRuta { diaSemana = 2, activa = true }] };
        Assert.True(ruta.OperaEnFecha(martes));
        Assert.False(ruta.OperaEnFecha(martes.AddDays(1)));
    }

    [Fact]
    public void PU_03_Continuidad_Rechaza_Aeropuertos_Distintos()
    {
        var fecha = EntornoMongo.Proximo(DayOfWeek.Sunday);
        var primero = EntornoMongo.CrearVuelo(fecha, "UIO", "GYE");
        var segundo = EntornoMongo.CrearVuelo(fecha, "MEC", "GPS");
        var itinerario = new Itinerario
        {
            tramos = [new() { vueloId = primero._id, orden = 1 }, new() { vueloId = segundo._id, orden = 2 }]
        };
        Assert.False(itinerario.TieneContinuidad(new Dictionary<string, Vuelo>
        {
            [primero._id] = primero, [segundo._id] = segundo
        }));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void PU_04_Valida_Asiento_Existente(int numero, bool esperado) =>
        Assert.Equal(esperado, Asignacion.AsientoValido(numero));

    [Fact]
    public void PU_05_Rechaza_Confirmar_Reserva_Cancelada()
    {
        Assert.False(Reserva.TransicionPermitida("CANCELADA", "CONFIRMADA"));
        Assert.True(Reserva.TransicionPermitida("PENDIENTE", "CONFIRMADA"));
    }

    [Fact]
    public void PU_06_Pago_Rechazado_No_Es_Compra_Pagada()
    {
        var compra = new Compra { estado = "PAGADA", pagos = [new PagoCompra { estado = "RECHAZADO" }] };
        Assert.False(compra.EstaPagada);
        Assert.True(Compra.PagoSimuladoRechazado("0000"));
    }

    [Fact]
    public async Task PU_07_Pasajero_No_Recibe_Permisos_Del_Dashboard()
    {
        await using var servicios = new ServiceCollection().AddLogging().AddAuthorization().BuildServiceProvider();
        await using var ambito = servicios.CreateAsyncScope();
        var proveedor = ambito.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();
        var reglas = typeof(DashboardController).GetCustomAttributes(true).OfType<IAuthorizeData>();
        var politica = await AuthorizationPolicy.CombineAsync(proveedor, reglas);
        Assert.NotNull(politica);
        var autorizacion = ambito.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var pasajero = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, RolesSistema.Pasajero)], "Prueba"));
        var admin = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, RolesSistema.Administrador)], "Prueba"));
        Assert.False((await autorizacion.AuthorizeAsync(pasajero, null, politica)).Succeeded);
        Assert.True((await autorizacion.AuthorizeAsync(admin, null, politica)).Succeeded);

    }

    [Fact]
    public void PU_08_MVC_Lee_La_Metadata_Anidada_Del_Pasajero()
    {
        using var servicios = CrearServiciosMvc();
        var contexto = Validar(servicios, new Pasajero { correo = "sin-arroba" });
        Assert.False(contexto.IsValid);
        Assert.Contains(nameof(Pasajero.numeroDocumento), contexto.Keys);
        Assert.Contains(nameof(Pasajero.nombres), contexto.Keys);
        Assert.Contains(nameof(Pasajero.apellidos), contexto.Keys);
        Assert.Contains(nameof(Pasajero.correo), contexto.Keys);
        Assert.True(Validar(servicios, EntornoMongo.Pasajero()).IsValid);
    }

    internal static ServiceProvider CrearServiciosMvc()
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddControllersWithViews(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
        return servicios.BuildServiceProvider();
    }

    internal static ModelStateDictionary Validar(ServiceProvider servicios, Pasajero pasajero)
    {
        var http = new DefaultHttpContext { RequestServices = servicios };
        var contexto = new ActionContext(http, new RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        servicios.GetRequiredService<IObjectModelValidator>().Validate(contexto, null, "", pasajero);
        return contexto.ModelState;
    }
}
