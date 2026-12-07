using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace AerolineaVIP.Pruebas;

public class VerificacionesComplementarias(EntornoMongo entorno) : IClassFixture<EntornoMongo>
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DP_02_Plan_No_Puede_Reutilizar_El_Jet_Sin_Reposicion()
    {
        var martes = EntornoMongo.Proximo(DayOfWeek.Tuesday);
        var primerVuelo = await entorno.VueloAsync(martes);
        var jet = await entorno.Administracion.AeronaveAsync(primerVuelo.aeronave!.aeronaveId);
        Assert.NotNull(jet);
        var segundoVuelo = EntornoMongo.CrearVuelo(martes, "UIO", "GYE", "14:00:00", "15:00:00", jet);
        var ruta = await entorno.RutaAsync(segundoVuelo, 2, 4, 6);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            entorno.Administracion.GuardarVueloAsync(segundoVuelo, ruta._id, jet._id, 1, true));

        Assert.Contains("aeropuerto", error.Message);
        Assert.Single(await entorno.Administracion.VuelosDeAeronaveAsync(jet._id));
    }

    [Fact]
    public async Task DP_03_Preparacion_60_Minutos_Y_Enlace_Entre_Dias()
    {
        var martes = EntornoMongo.Proximo(DayOfWeek.Tuesday);
        var primerVuelo = await entorno.VueloAsync(martes);
        var jet = await entorno.Administracion.AeronaveAsync(primerVuelo.aeronave!.aeronaveId);
        Assert.NotNull(jet);

        var temprano = EntornoMongo.CrearVuelo(martes, "GYE", "UIO", "10:59:00", "11:59:00", jet);
        var rutaTemprana = await entorno.RutaAsync(temprano, 2);
        var errorTiempo = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            entorno.Administracion.GuardarVueloAsync(temprano, rutaTemprana._id, jet._id, 1, true));
        Assert.Contains("60 minutos", errorTiempo.Message);

        var sinEnlace = EntornoMongo.CrearVuelo(martes.AddDays(1), "UIO", "MEC", "09:00:00", "10:00:00", jet);
        var rutaSinEnlace = await entorno.RutaAsync(sinEnlace, 3);
        var errorEnlace = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            entorno.Administracion.GuardarVueloAsync(sinEnlace, rutaSinEnlace._id, jet._id, 1, true));
        Assert.Contains("aeropuerto", errorEnlace.Message);

        var retorno = EntornoMongo.CrearVuelo(martes, "GYE", "UIO", "11:00:00", "12:00:00", jet);
        var rutaRetorno = await entorno.RutaAsync(retorno, 2);
        await entorno.Administracion.GuardarVueloAsync(retorno, rutaRetorno._id, jet._id, 1, true);
        Assert.Equal(TimeSpan.FromHours(1), retorno.SalidaUtc - primerVuelo.LlegadaUtc);

        await entorno.Administracion.GuardarVueloAsync(sinEnlace, rutaSinEnlace._id, jet._id, 1, true);
        Assert.Equal(3, (await entorno.Administracion.VuelosDeAeronaveAsync(jet._id)).Count);
    }

    [Fact]
    public async Task DP_07_Expiracion_Libera_Asiento_En_Consulta_Y_Evita_Pago()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "titular");
        var antes = await entorno.Reservas.ObtenerAsync(id, "titular", false);
        Assert.NotNull(antes);
        Assert.Equal(antes.fechaCreacion.AddHours(24), antes.fechaExpiracion);
        Assert.Equal(6, (await entorno.Vuelos.ObtenerDetalleAsync(vuelo._id))!.AsientosDisponibles);

        // Adelanta el vencimiento en la base aislada para evitar esperar 24 horas.
        await entorno.Datos.Reservas.UpdateOneAsync(r => r._id == id,
            Builders<Reserva>.Update.Set(r => r.fechaExpiracion, DateTime.UtcNow.AddMinutes(-1)),
            cancellationToken: Cancelacion);

        Assert.Equal(7, (await entorno.Vuelos.ObtenerDetalleAsync(vuelo._id))!.AsientosDisponibles);
        Assert.Equal("EXPIRADA", (await entorno.Reservas.ObtenerAsync(id, "titular", false))!.estado);
        Assert.Equal("LIBERADA", Assert.Single(await entorno.Reservas.AsignacionesAsync(id)).estado);
        Assert.DoesNotContain("Compra confirmada", await entorno.Reservas.PagarAsync(id, "titular", false, "1234", "Titular ficticio"));
        Assert.Null(await entorno.Reservas.CompraAsync(id));

        var cercana = DateTime.UtcNow.AddHours(4);
        var inicio = DateTime.UtcNow;
        Assert.Equal(cercana.AddHours(-2), Reserva.Vencimiento(inicio, cercana));
    }

    [Fact]
    public async Task DP_08_Cancelacion_Aerea_Reembolsa_100_Por_Ciento()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "titular");
        Assert.StartsWith("Compra confirmada", await entorno.Reservas.PagarAsync(id, "titular", false, "1234", "Titular ficticio"));
        vuelo.estado = "CANCELADO";
        await entorno.Administracion.GuardarVueloAsync(vuelo, vuelo.ruta.rutaId, vuelo.aeronave!.aeronaveId, 1, false);
        Assert.Contains("Solicite al Administrador", await entorno.Reservas.CancelarAsync(id, "titular", false, false, false));

        Assert.StartsWith("Reserva cancelada", await entorno.Reservas.CancelarAsync(id, "administrador", true, false, true));
        var compra = await entorno.Reservas.CompraAsync(id);
        Assert.NotNull(compra);
        Assert.Equal(compra.importe, compra.importeReembolso);
        Assert.Equal("ANULADA", compra.estado);
        Assert.Equal("REVERSADO", Assert.Single(compra.pagos).estado);
        Assert.Contains(compra.comprobantes, c => c.tipo == "NOTA_CREDITO" && c.estado == "EMITIDO");
        Assert.Equal("CANCELADA", Assert.Single(await entorno.Reservas.AsignacionesAsync(id)).estado);
    }

    [Fact]
    public async Task DP_08_RG_20_Cancelacion_Debe_Ser_Atomica_Ante_Fallo()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "titular");
        Assert.StartsWith("Compra confirmada", await entorno.Reservas.PagarAsync(id, "titular", false, "1234", "Titular ficticio"));

        // El validador afecta únicamente a la asignación de este escenario, en la base de pruebas.
        var validator = new BsonDocument("$or", new BsonArray
        {
            new BsonDocument("reservaId", new BsonDocument("$ne", ObjectId.Parse(id))),
            new BsonDocument("estado", new BsonDocument("$ne", "CANCELADA"))
        });
        await entorno.Datos.Database.RunCommandAsync<BsonDocument>(new BsonDocument
        {
            ["collMod"] = Colecciones.Asignaciones, ["validator"] = validator, ["validationAction"] = "error"
        }, cancellationToken: Cancelacion);

        var fallo = await Record.ExceptionAsync(() => entorno.Reservas.CancelarAsync(id, "titular", false, false, false));
        Assert.NotNull(fallo);
        var reserva = await entorno.Reservas.ObtenerAsync(id, "titular", false);
        var asiento = Assert.Single(await entorno.Reservas.AsignacionesAsync(id));
        var compra = await entorno.Reservas.CompraAsync(id);
        Assert.NotNull(reserva);
        Assert.NotNull(compra);
        Assert.Equal(new[] { "CONFIRMADA", "CONFIRMADA", "PAGADA", "APROBADO" },
            new[] { reserva.estado, asiento.estado, compra.estado, Assert.Single(compra.pagos).estado });
    }
}
