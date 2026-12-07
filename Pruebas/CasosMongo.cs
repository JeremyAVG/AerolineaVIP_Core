using System.Security.Claims;
using AerolineaVIP_Core.Controllers;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Xunit;

namespace AerolineaVIP.Pruebas;

public class CasosMongo(EntornoMongo entorno) : IClassFixture<EntornoMongo>
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CP_005_Buscar_Por_Origen_Destino_Fecha()
    {
        var fecha = EntornoMongo.Proximo(DayOfWeek.Monday);
        var encontrado = await entorno.VueloAsync(fecha, "UIO", "MEC");
        await entorno.VueloAsync(fecha.AddDays(2), "UIO", "MEC");
        await entorno.VueloAsync(fecha, "MEC", "UIO");
        var resultado = await entorno.Vuelos.BuscarAsync("UIO", "MEC", fecha, 1);
        Assert.Contains(resultado, v => v._id == encontrado._id);
        Assert.All(resultado, v =>
        {
            Assert.Equal("UIO", v.ruta.origen.codigoIATA);
            Assert.Equal("MEC", v.ruta.destino.codigoIATA);
            Assert.Equal(fecha, v.fechaOperacion.Date);
        });
    }

    [Fact]
    public async Task CP_006_Dia_De_Operacion_No_Valido()
    {
        var martes = EntornoMongo.Proximo(DayOfWeek.Tuesday);
        var vuelo = await entorno.VueloAsync(martes, "UIO", "GYE");
        var ruta = await entorno.RutaAsync(vuelo, 2, 4, 6);
        var miercoles = martes.AddDays(1);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => entorno.Administracion.GuardarVueloAsync(
            new Vuelo { fechaOperacion = miercoles, estado = "PROGRAMADO" }, ruta._id, vuelo.aeronave!.aeronaveId, 1, true));
        Assert.Contains("no opera", error.Message);
        Assert.Empty(await entorno.Vuelos.BuscarAsync("UIO", "GYE", miercoles, 1));
    }

    [Fact]
    public async Task CP_007_Horario_Y_Sentido()
    {
        var vuelo = await entorno.VueloAsync(salida: "14:00:00", llegada: "15:00:00");
        var detalle = await entorno.Vuelos.ObtenerDetalleAsync(vuelo._id);
        Assert.NotNull(detalle);
        Assert.Equal("UIO → GYE", detalle.RutaTexto);
        Assert.Equal("14:00 - 15:00", detalle.HorarioTexto);
        Assert.Equal(19, detalle.SalidaUtc.Hour);
    }

    [Fact]
    public async Task CP_008_Programacion_Completa_De_Galapagos()
    {
        var vuelos = await entorno.DomingoAsync();
        var itinerarios = await entorno.Vuelos.BuscarItinerariosAsync(null, null, vuelos[0].fechaOperacion);
        var tramos = itinerarios.SelectMany(i => i.Vuelos).ToList();
        Assert.Equal(vuelos.Select(v => v._id), tramos.Select(v => v._id));
        Assert.Equal(new[] { "UIO → GYE", "GYE → GPS", "GPS → GYE", "GYE → UIO" }, tramos.Select(v => v.RutaTexto));
        var ida = Assert.Single(await entorno.Vuelos.BuscarItinerariosAsync("UIO", "GPS", vuelos[0].fechaOperacion));
        Assert.Equal(2, ida.Vuelos.Count);
        Assert.Equal(7, ida.Disponibles);
        Assert.Null((await entorno.Reservas.CrearAsync("cliente-ficticio", vuelos[0]._id, 1, EntornoMongo.Pasajero())).Id);
    }

    [Fact]
    public async Task CP_009_Limite_De_Siete_Asientos()
    {
        var vuelo = await entorno.VueloAsync();
        for (var asiento = 1; asiento <= 7; asiento++) await entorno.ReservarAsync(vuelo, "cliente-" + asiento, asiento);
        var octavo = await entorno.Reservas.CrearAsync("octavo", vuelo._id, 8, EntornoMongo.Pasajero());
        Assert.Null(octavo.Id);
        Assert.Contains("1 y 7", octavo.Mensaje);
        Assert.Equal(7, await entorno.Datos.Asignaciones.CountDocumentsAsync(a => a.vueloId == vuelo._id, cancellationToken: Cancelacion));
    }

    [Fact]
    public async Task CP_010_Rechaza_Conflicto_De_Aeronave()
    {
        var primero = await entorno.VueloAsync();
        var ruta = await entorno.RutaAsync(primero, 2);
        var solicitud = new Vuelo { fechaOperacion = primero.fechaOperacion, estado = "PROGRAMADO" };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => entorno.Administracion.GuardarVueloAsync(
            solicitud, ruta._id, primero.aeronave!.aeronaveId, 1, true));
        Assert.Contains("preparación", error.Message);
    }

    [Fact]
    public async Task CP_011_Rechaza_Aeronave_No_Disponible()
    {
        var avion = EntornoMongo.Aeronave("AV-03", false);
        var vuelo = await entorno.VueloAsync(avion: avion);
        var ruta = await entorno.RutaAsync(vuelo, 2);
        var solicitud = new Vuelo { fechaOperacion = vuelo.fechaOperacion.AddDays(7), estado = "PROGRAMADO" };
        await Assert.ThrowsAsync<InvalidOperationException>(() => entorno.Administracion.GuardarVueloAsync(
            solicitud, ruta._id, avion._id, 1, true));
        Assert.Null((await entorno.Reservas.CrearAsync("cliente", vuelo._id, 1, EntornoMongo.Pasajero())).Id);
        Assert.DoesNotContain(await entorno.Vuelos.BuscarAsync("UIO", "GYE", vuelo.fechaOperacion, 1), v => v._id == vuelo._id);
    }

    [Fact]
    public async Task CP_012_No_Se_Reserva_Asiento_Ya_Ocupado()
    {
        var vuelo = await entorno.VueloAsync();
        await entorno.ReservarAsync(vuelo, "primera");
        var segunda = await entorno.Reservas.CrearAsync("segunda", vuelo._id, 1, EntornoMongo.Pasajero());
        Assert.Null(segunda.Id);
        Assert.Contains("no está disponible", segunda.Mensaje);
    }

    [Fact]
    public async Task CP_013_Dos_Solicitudes_Compiten_Por_Un_Asiento()
    {
        var vuelo = await entorno.VueloAsync();
        for (var i = 1; i < 7; i++) await entorno.ReservarAsync(vuelo, $"cliente-{i}", i);
        var dosSolicitudes = await Task.WhenAll(
            entorno.Reservas.CrearAsync("cliente-a", vuelo._id, 7, EntornoMongo.Pasajero()),
            entorno.Reservas.CrearAsync("cliente-b", vuelo._id, 7, EntornoMongo.Pasajero()));
        var ganadora = Assert.Single(dosSolicitudes, r => r.Id != null);
        var almacenada = await entorno.Datos.Asignaciones.Find(a => a.vueloId == vuelo._id && a.numeroAsiento == 7).SingleAsync(Cancelacion);
        Assert.Equal(ganadora.Id, almacenada.reservaId);

        almacenada._id = EntornoMongo.Id();
        almacenada.pasajeroId = EntornoMongo.Id();
        var error = await Assert.ThrowsAsync<MongoWriteException>(() => entorno.Datos.Asignaciones.InsertOneAsync(almacenada, cancellationToken: Cancelacion));
        Assert.Equal(ServerErrorCategory.DuplicateKey, error.WriteError.Category);
    }

    [Fact]
    public async Task CP_014_Pasajero_Sin_Datos_Obligatorios()
    {
        var vuelo = await entorno.VueloAsync();
        var pasajero = EntornoMongo.Pasajero();
        pasajero.apellidos = "";
        var (id, mensaje) = await entorno.Reservas.CrearAsync("cliente", vuelo._id, 1, pasajero);
        Assert.Null(id);
        Assert.Contains("apellidos", mensaje);
        Assert.False(await entorno.Datos.Asignaciones.Find(a => a.vueloId == vuelo._id).AnyAsync(Cancelacion));
    }

    [Fact]
    public async Task CP_015_Reserva_Identificable_YPendiente()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "titular");
        var reserva = await entorno.Reservas.ObtenerAsync(id, "titular", false);
        Assert.NotNull(reserva);
        Assert.StartsWith("RV-", reserva.codigoReserva);
        Assert.Equal("PENDIENTE", reserva.estado);
        Assert.InRange(reserva.fechaExpiracion!.Value, DateTime.UtcNow, DateTime.UtcNow.AddHours(24));
        Assert.Equal(vuelo._id, Assert.Single(await entorno.Reservas.AsignacionesAsync(id)).vueloId);
    }

    [Fact]
    public async Task CP_016_Cada_Titular_Ve_Sus_Reservas()
    {
        var vuelo = await entorno.VueloAsync();
        var titular = EntornoMongo.Id();
        var propia = await entorno.ReservarAsync(vuelo, titular, 1);
        var ajena = await entorno.ReservarAsync(vuelo, "otro-titular", 2);
        Assert.Equal(propia, Assert.Single(await entorno.Reservas.ListarAsync(titular, false))._id);
        Assert.Null(await entorno.Reservas.ObtenerAsync(ajena, titular, false));
    }

    [Fact]
    public async Task CP_017_Pago_Aprobado_Confirma_Reserva_Y_Compra()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "cliente");
        Assert.StartsWith("Compra confirmada", await entorno.Reservas.PagarAsync(id, "cliente", false, "1234", "Titular ficticio"));
        var compra = await entorno.Reservas.CompraAsync(id);
        Assert.NotNull(compra);
        Assert.True(compra.EstaPagada);
        Assert.Equal(450m, compra.importe);
        Assert.Equal("APROBADO", Assert.Single(compra.pagos).estado);
        Assert.Contains(compra.comprobantes, c => c.tipo == "FACTURA" && c.estado == "EMITIDO");
        Assert.Equal("CONFIRMADA", (await entorno.Reservas.ObtenerAsync(id, "cliente", false))!.estado);
        Assert.Equal("CONFIRMADA", Assert.Single(await entorno.Reservas.AsignacionesAsync(id)).estado);
    }

    [Fact]
    public async Task CP_018_Pago_Rechazado_No_Confirma()
    {
        var id = await entorno.ReservarAsync(await entorno.VueloAsync(), "cliente");
        Assert.Contains("rechazado", await entorno.Reservas.PagarAsync(id, "cliente", false, "0000", "Titular ficticio"));
        var compra = await entorno.Reservas.CompraAsync(id);
        Assert.NotNull(compra);
        Assert.False(compra.EstaPagada);
        Assert.Equal("RECHAZADO", Assert.Single(compra.pagos).estado);
        Assert.Empty(compra.comprobantes);
        Assert.Equal("PENDIENTE", (await entorno.Reservas.ObtenerAsync(id, "cliente", false))!.estado);
    }

    [Fact]
    public async Task CP_019_Cancelar_Libera_Asiento_Y_Reembolsa()
    {
        var vuelo = await entorno.VueloAsync();
        var id = await entorno.ReservarAsync(vuelo, "cliente");
        Assert.StartsWith("Compra confirmada", await entorno.Reservas.PagarAsync(id, "cliente", false, "1234", "Titular ficticio"));
        Assert.StartsWith("Reserva cancelada", await entorno.Reservas.CancelarAsync(id, "cliente", false, false, false));
        var compra = await entorno.Reservas.CompraAsync(id);
        Assert.Equal(360m, compra!.importeReembolso);
        Assert.Contains(compra.comprobantes, c => c.tipo == "NOTA_CREDITO");
        Assert.Equal("CANCELADA", (await entorno.Reservas.ObtenerAsync(id, "cliente", false))!.estado);
        Assert.NotNull(await entorno.ReservarAsync(vuelo, "nuevo-cliente"));
    }

    [Fact]
    public async Task CP_020_CheckIn_Valido_Y_Repeticion()
    {
        var (_, reserva) = await entorno.PrepararCheckInAsync("titular");
        Assert.StartsWith("Check-in completado", await entorno.Reservas.CheckInAsync(reserva, "titular", false));
        var primero = Assert.Single(await entorno.Reservas.AsignacionesAsync(reserva)).checkIn;
        Assert.NotNull(primero);
        Assert.Equal("COMPLETADO", primero.estado);
        Assert.DoesNotContain("Check-in completado", await entorno.Reservas.CheckInAsync(reserva, "titular", false));
        Assert.Equal(primero.fechaRegistro, Assert.Single(await entorno.Reservas.AsignacionesAsync(reserva)).checkIn!.fechaRegistro);
    }

    [Fact]
    public async Task CP_021_CheckIn_Ajeno_O_No_Elegible()
    {
        var (_, reserva) = await entorno.PrepararCheckInAsync("propietario");
        Assert.Contains("requiere", await entorno.Reservas.CheckInAsync(reserva, "otro", false));
        Assert.False(Assert.Single(await entorno.Reservas.AsignacionesAsync(reserva)).TieneCheckIn);
        var futuro = await entorno.ReservarAsync(await entorno.VueloAsync(), "propietario");
        Assert.Contains("requiere", await entorno.Reservas.CheckInAsync(futuro, "propietario", false));
    }

    [Fact]
    public async Task CP_022_Comprobante_Consulta_Estado_Y_Propietario()
    {
        var (_, id) = await entorno.PrepararCheckInAsync("titular");
        await entorno.Reservas.CheckInAsync(id, "titular", false);
        var controlador = new ReservasController(entorno.Reservas, entorno.Vuelos, null!);
        var http = new DefaultHttpContext();
        controlador.ControllerContext = new ControllerContext { HttpContext = http };
        http.User = Usuario("titular");
        var vista = Assert.IsType<ViewResult>(await controlador.Comprobante(id));
        var compra = Assert.IsType<Compra>(vista.Model);
        Assert.Contains(compra.comprobantes, c => c.tipo == "FACTURA" && c.estado == "EMITIDO");
        var asignaciones = Assert.IsType<List<Asignacion>>(vista.ViewData["Asignaciones"]);
        Assert.True(Assert.Single(asignaciones).TieneCheckIn);
        http.User = Usuario("no-titular");
        Assert.IsType<NotFoundResult>(await controlador.Comprobante(id));
    }

    [Fact]
    public async Task CP_024_Gestion_Actualiza_Y_Valida_Entidad()
    {
        var avion = (await entorno.Datos.Aeronaves.Find(a => a.matricula == "AV-02").ToListAsync(Cancelacion)).First();
        avion.estado = "NO_DISPONIBLE";
        await entorno.Administracion.GuardarAeronaveAsync(avion, false);
        Assert.Equal("NO_DISPONIBLE", (await entorno.Administracion.AeronaveAsync(avion._id))!.estado);
        avion.estado = "DESCONOCIDO";
        await Assert.ThrowsAsync<InvalidOperationException>(() => entorno.Administracion.GuardarAeronaveAsync(avion, false));
        Assert.Equal("NO_DISPONIBLE", (await entorno.Administracion.AeronaveAsync(avion._id))!.estado);
    }

    [Fact]
    public async Task CP_025_Reporte_Concuerda_Con_Los_Datos()
    {
        var vuelo = await entorno.VueloAsync(EntornoMongo.Proximo(DayOfWeek.Wednesday), "MEC", "UIO");
        var id = await entorno.ReservarAsync(vuelo, "cliente");
        Assert.StartsWith("Compra confirmada", await entorno.Reservas.PagarAsync(id, "cliente", false, "1234", "Titular ficticio"));
        var hoy = DateTime.UtcNow.Date;
        var informe = await new DashboardService(entorno.Datos).ReporteAsync(hoy, hoy, "vuelo");
        var fila = Assert.Single(informe, f => f.Grupo.Contains(vuelo.FechaTexto) && f.Grupo.Contains("MEC → UIO"));
        Assert.Equal(1, fila.Reservas);
        Assert.Equal(1, fila.Pasajeros);
        Assert.Equal(450m, fila.Vendido);
        var detalle = await entorno.Vuelos.ObtenerDetalleAsync(vuelo._id);
        Assert.Equal(6, detalle!.AsientosDisponibles);
    }

    [Fact]
    public async Task CP_026_No_Se_Asocia_Reserva_A_Vuelo_Inexistente()
    {
        var vuelo = EntornoMongo.Id();
        var cliente = EntornoMongo.Id();
        Assert.Null((await entorno.Reservas.CrearAsync(cliente, vuelo, 1, EntornoMongo.Pasajero())).Id);
        Assert.False(await entorno.Datos.Reservas.Find(r => r.usuarioId == cliente).AnyAsync(Cancelacion));
        Assert.False(await entorno.Datos.Asignaciones.Find(a => a.vueloId == vuelo).AnyAsync(Cancelacion));
    }

    [Fact]
    public async Task CP_028_Repetir_Pago_No_Crea_Operacion_Duplicada()
    {
        var id = await entorno.ReservarAsync(await entorno.VueloAsync(), "titular");
        var respuestas = await Task.WhenAll(
            entorno.Reservas.PagarAsync(id, "titular", false, "9820", "Titular ficticio"),
            entorno.Reservas.PagarAsync(id, "titular", false, "9820", "Titular ficticio"));
        Assert.Single(respuestas, t => t.StartsWith("Compra confirmada"));
        var documento = Assert.Single(await entorno.Datos.Compras.Find(c => c.reservaId == id).ToListAsync(Cancelacion));
        Assert.Single(documento.pagos, p => p.estado == "APROBADO");
        Assert.Single(documento.comprobantes, c => c.tipo == "FACTURA");
    }

    [Fact]
    public async Task CP_031_Restaurar_Respaldo_Mongo_En_Otra_Base()
    {
        var id = await entorno.ReservarAsync(await entorno.VueloAsync(), "cliente-respaldado");
        var reserva = await entorno.Datos.Reservas.Find(r => r._id == id).SingleAsync(Cancelacion);
        var asignacion = await entorno.Datos.Asignaciones.Find(a => a.reservaId == id).SingleAsync(Cancelacion);
        var cliente = new MongoClient(entorno.Conexion);
        var destino = cliente.GetDatabase(entorno.Nombre + "_Copia");
        var respaldo = Path.Combine(Path.GetTempPath(), entorno.Nombre + ".bson");
        var contenido = new BsonDocument
        {
            ["reserva"] = reserva.ToBsonDocument(), ["asignacion"] = asignacion.ToBsonDocument()
        };
        await File.WriteAllBytesAsync(respaldo, contenido.ToBson(), cancellationToken: Cancelacion);
        try
        {
            var recuperado = BsonSerializer.Deserialize<BsonDocument>(await File.ReadAllBytesAsync(respaldo, Cancelacion));
            var reservas = destino.GetCollection<BsonDocument>("reservas");
            var asignaciones = destino.GetCollection<BsonDocument>("asignaciones");
            Assert.Equal(0, await reservas.CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty, cancellationToken: Cancelacion));
            await reservas.InsertOneAsync(recuperado["reserva"].AsBsonDocument, cancellationToken: Cancelacion);
            await asignaciones.InsertOneAsync(recuperado["asignacion"].AsBsonDocument, cancellationToken: Cancelacion);
            var copia = Assert.Single(await reservas.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync(Cancelacion));
            var asiento = Assert.Single(await asignaciones.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync(Cancelacion));
            Assert.Equal(contenido["reserva"], copia);
            Assert.Equal(contenido["asignacion"], asiento);
            Assert.Equal(copia["_id"], asiento["reservaId"]);
        }
        finally
        {
            File.Delete(respaldo);
        }
    }

    [Fact]
    public async Task CP_032_Auditoria_Persiste_Actor_Fecha_Operacion_Resultado()
    {
        var fecha = DateTime.UtcNow.AddSeconds(-1);
        var vuelo = await entorno.VueloAsync();
        var (id, _) = await entorno.Reservas.CrearAsync("cliente-ficticio", vuelo._id, 1, EntornoMongo.Pasajero(), "counter-ficticio");
        Assert.NotNull(id);
        var evento = await entorno.Datos.Auditoria.Find(a => a.entidadId == id).SingleAsync(Cancelacion);
        Assert.Equal("counter-ficticio", evento.actorId);
        Assert.Equal("RESERVAR", evento.operacion);
        Assert.Equal("APROBADO", evento.resultado);
        Assert.InRange(evento.fechaUtc, fecha, DateTime.UtcNow);
    }

    private static ClaimsPrincipal Usuario(string id) => new(new ClaimsIdentity([
        new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, RolesSistema.Pasajero)
    ], "Prueba de controlador"));
}
