using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

// Operaciones del pasajero. Identity entrega el titular; el formulario nunca decide usuario, precio ni estado.
public class ReservasService(AerolineaMongoContext db)
{
    private static int Identificador() => RandomNumberGenerator.GetInt32(100000, int.MaxValue);
    private static bool IdValido(string? id) => ObjectId.TryParse(id, out _);
    private static DateTime SalidaUtc(Vuelo vuelo)
    {
        var hora = TimeSpan.Parse(vuelo.frecuencia.horaSalida, CultureInfo.InvariantCulture);
        // Las frecuencias se expresan en hora continental de Ecuador (UTC-5).
        return DateTime.SpecifyKind(vuelo.fechaOperacion.Date.Add(hora).AddHours(5), DateTimeKind.Utc);
    }

    private async Task ExpirarAsync()
    {
        var vencidas = await db.Reservas.Find(r => r.estado == "PENDIENTE" && r.fechaExpiracion <= DateTime.UtcNow).ToListAsync();
        foreach (var reserva in vencidas)
        {
            var cambio = await db.Reservas.UpdateOneAsync(r => r._id == reserva._id && r.estado == "PENDIENTE",
                Builders<Reserva>.Update.Set(r => r.estado, "EXPIRADA"));
            if (cambio.ModifiedCount > 0)
                await db.Asignaciones.UpdateManyAsync(a => a.reservaId == reserva._id && a.estado == "PENDIENTE",
                    Builders<Asignacion>.Update.Set(a => a.estado, "LIBERADA"));
        }
    }

    public async Task<List<Reserva>> ListarAsync(string usuarioId, bool personal)
    {
        await ExpirarAsync();
        return await db.Reservas.Find(personal ? Builders<Reserva>.Filter.Empty : Builders<Reserva>.Filter.Eq(r => r.usuarioId, usuarioId))
            .SortByDescending(r => r.fechaCreacion).ToListAsync();
    }

    public async Task<Reserva?> ObtenerAsync(string? id, string usuarioId, bool personal)
    {
        if (!IdValido(id)) return null;
        await ExpirarAsync();
        var reserva = await db.Reservas.Find(r => r._id == id).FirstOrDefaultAsync();
        if (reserva == null || (!personal && reserva.usuarioId != usuarioId)) return null;
        return reserva;
    }

    public async Task<List<Asignacion>> AsignacionesAsync(string reservaId) =>
        await db.Asignaciones.Find(a => a.reservaId == reservaId).ToListAsync();

    public async Task<Compra?> CompraAsync(string reservaId) =>
        await db.Compras.Find(c => c.reservaId == reservaId).SortByDescending(c => c.fechaCompra).FirstOrDefaultAsync();

    public async Task<(string? Id, string Mensaje)> CrearAsync(string usuarioId, string vueloId, int asiento,
        string documento, string nombres, string apellidos, string? correo)
    {
        await ExpirarAsync();
        if (!IdValido(vueloId) || !Asignacion.AsientoValido(asiento)) return (null, "Seleccione un vuelo y un asiento entre 1 y 7.");
        var vuelo = await db.Vuelos.Find(v => v._id == vueloId).FirstOrDefaultAsync();
        if (vuelo?.aeronave == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO") || SalidaUtc(vuelo) <= DateTime.UtcNow)
            return (null, "El vuelo ya no admite reservas.");
        if (vuelo.frecuencia.diaSemana == 7)
            return (null, "La compra de itinerarios completos con escalas del domingo continúa pendiente en esta entrega.");
        if (vuelo.Precio <= 0) return (null, "El vuelo no tiene una tarifa válida. Solicite revisión administrativa.");
        var limitePago = SalidaUtc(vuelo).AddHours(-2);
        if (limitePago <= DateTime.UtcNow) return (null, "Las reservas cierran dos horas antes de la salida.");
        var aeronave = await db.Aeronaves.Find(a => a._id == vuelo.aeronave.aeronaveId).FirstOrDefaultAsync();
        if (aeronave == null || !aeronave.asientos.Any(a => a.numeroAsiento == asiento)) return (null, "El asiento no existe en esta aeronave.");
        var ocupadas = await db.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.Eq(a => a.vueloId, vueloId));
        if (ocupadas.Any(a => a.numeroAsiento == asiento)) return (null, "El asiento ya no está disponible.");
        var pasajero = new Pasajero
        {
            _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(),
            tipoDocumento = new TipoDocumento { codigo = "CEDULA", descripcion = "Documento de identidad" },
            numeroDocumento = documento?.Trim() ?? "", nombres = nombres?.Trim() ?? "", apellidos = apellidos?.Trim() ?? "",
            correo = string.IsNullOrWhiteSpace(correo) ? null : correo.Trim(), fechaRegistro = DateTime.UtcNow
        };
        // La metadata MVC también se valida explícitamente para esta operación de servicio.
        if (pasajero.numeroDocumento.Length is < 5 or > 20 || string.IsNullOrWhiteSpace(pasajero.nombres) || pasajero.nombres.Length > 80 ||
            string.IsNullOrWhiteSpace(pasajero.apellidos) || pasajero.apellidos.Length > 80 ||
            (pasajero.correo != null && !new EmailAddressAttribute().IsValid(pasajero.correo)))
            return (null, "Revise documento (5–20 caracteres), nombres, apellidos y correo del pasajero.");
        var existente = await db.Pasajeros.Find(p => p.tipoDocumento.codigo == pasajero.tipoDocumento.codigo && p.numeroDocumento == pasajero.numeroDocumento).FirstOrDefaultAsync();
        if (existente != null)
        {
            if (!string.Equals(existente.nombres.Trim(), pasajero.nombres, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(existente.apellidos.Trim(), pasajero.apellidos, StringComparison.OrdinalIgnoreCase))
                return (null, "El documento ya está registrado con otros nombres. Solicite asistencia al Counter.");
            pasajero = existente;
        }
        else
        {
            try { await db.Pasajeros.InsertOneAsync(pasajero); }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            { return (null, "El documento fue registrado al mismo tiempo. Vuelva a intentarlo."); }
        }
        if (ocupadas.Any(a => a.pasajeroId == pasajero._id)) return (null, "El pasajero ya tiene un asiento activo en este vuelo.");
        var vencimiento = DateTime.UtcNow.AddHours(24);
        if (limitePago < vencimiento) vencimiento = limitePago;
        var reserva = new Reserva
        {
            _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), usuarioId = usuarioId,
            codigoReserva = "RV-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            fechaCreacion = DateTime.UtcNow, fechaExpiracion = vencimiento, estado = "PENDIENTE"
        };
        try { await db.Reservas.InsertOneAsync(reserva); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        { return (null, "No se pudo generar el código de reserva. Vuelva a intentarlo."); }
        try
        {
            await db.Asignaciones.InsertOneAsync(new Asignacion
            {
                _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), reservaId = reserva._id,
                pasajeroId = pasajero._id, vueloId = vueloId, numeroAsiento = asiento,
                importeTramo = vuelo.Precio, fechaAsignacion = DateTime.UtcNow, estado = "PENDIENTE"
            });
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            await db.Reservas.UpdateOneAsync(r => r._id == reserva._id, Builders<Reserva>.Update.Set(r => r.estado, "CANCELADA"));
            return (null, "El asiento o el pasajero ya no están disponibles para este vuelo. Seleccione otro asiento.");
        }
        return (reserva._id, "Reserva creada. Retención de hasta 24 horas o hasta dos horas antes de la salida, lo que ocurra primero.");
    }

    public async Task<string> PagarAsync(string id, string usuarioId, string ultimosCuatro, string titular)
    {
        var reserva = await ObtenerAsync(id, usuarioId, false);
        if (reserva == null) return "Reserva no encontrada.";
        if (reserva.estado != "PENDIENTE") return "Solo se puede pagar una reserva pendiente y vigente.";
        if (ultimosCuatro == null || ultimosCuatro.Length != 4 || !ultimosCuatro.All(char.IsDigit) || string.IsNullOrWhiteSpace(titular) || titular.Length > 100)
            return "Ingrese cuatro dígitos ficticios y un titular de hasta 100 caracteres.";
        var asignaciones = await AsignacionesAsync(id);
        if (asignaciones.Count == 0 || asignaciones.Any(a => a.estado != "PENDIENTE")) return "La reserva no tiene asientos pendientes válidos.";
        foreach (var asignacion in asignaciones)
        {
            var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
            if (vuelo == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO") || SalidaUtc(vuelo) <= DateTime.UtcNow)
                return "El vuelo ya no permite realizar el pago.";
        }
        var compra = await CompraAsync(id);
        if (compra?.EstaPagada == true) return "La compra ya está pagada.";
        if (compra == null)
        {
            compra = new Compra { _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), reservaId = id,
                fechaCompra = DateTime.UtcNow, importe = asignaciones.Sum(a => a.importeTramo), estado = "PENDIENTE", claveIdempotencia = id };
            try { await db.Compras.InsertOneAsync(compra); }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            { return "La compra se está procesando. Consulte la reserva antes de reintentar."; }
        }
        var rechazado = Compra.PagoSimuladoRechazado(ultimosCuatro);
        var pago = new PagoCompra { idSql = Identificador(), fechaPago = DateTime.UtcNow, importe = compra.importe,
            estado = rechazado ? "RECHAZADO" : "APROBADO", metodoPago = "TARJETA_CREDITO", marcaTarjeta = "VISA",
            ultimosCuatroDigitos = ultimosCuatro, nombreTitular = titular.Trim(), codigoOperacion = "SIM-" + Guid.NewGuid().ToString("N"),
            esSimulado = true, mensajeResultado = rechazado ? "Pago simulado rechazado." : "Pago simulado aprobado." };
        var cambio = Builders<Compra>.Update.Push(c => c.pagos, pago);
        if (!rechazado)
            cambio = cambio.Set(c => c.estado, "PAGADA").Push(c => c.comprobantes, new ComprobanteCompra
            { idSql = Identificador(), tipo = "CONFIRMACION", numero = "ACAD-" + compra._id.ToUpperInvariant(), fechaEmision = DateTime.UtcNow, estado = "EMITIDO" });
        var resultado = await db.Compras.UpdateOneAsync(c => c._id == compra._id && c.estado == "PENDIENTE", cambio);
        if (resultado.ModifiedCount == 0) return "La compra ya fue procesada. Consulte su comprobante.";
        if (rechazado) return "Pago simulado rechazado: los dígitos ficticios terminan en 0000. Puede reintentar.";
        await db.Reservas.UpdateOneAsync(r => r._id == id && r.estado == "PENDIENTE", Builders<Reserva>.Update.Set(r => r.estado, "CONFIRMADA"));
        await db.Asignaciones.UpdateManyAsync(a => a.reservaId == id && a.estado == "PENDIENTE", Builders<Asignacion>.Update.Set(a => a.estado, "CONFIRMADA"));
        return "Compra confirmada y pago simulado aprobado. Ya puede consultar su comprobante académico.";
    }

    public async Task<string> CancelarAsync(string id, string usuarioId, bool personal, bool counter, bool administrador)
    {
        var reserva = await ObtenerAsync(id, usuarioId, personal);
        if (reserva == null || !Reserva.TransicionPermitida(reserva.estado, "CANCELADA")) return "La reserva no admite cancelación.";
        var asignaciones = await AsignacionesAsync(id);
        if (asignaciones.Any(a => a.TieneCheckIn)) return "No se puede cancelar una reserva con check-in completado.";
        var compra = await CompraAsync(id);
        var pagada = compra?.EstaPagada == true;
        if (counter && !administrador && pagada) return "El Counter solamente puede cancelar reservas pendientes de pago.";
        var vueloCancelado = false;
        foreach (var asignacion in asignaciones)
        {
            var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
            if (vuelo == null) return "No se encontró el vuelo de la reserva. Solicite asistencia administrativa.";
            if (vuelo.estado == "CANCELADO") { vueloCancelado = true; continue; }
            if (SalidaUtc(vuelo) <= DateTime.UtcNow) return "No se puede cancelar después de la salida del vuelo.";
            if (pagada && SalidaUtc(vuelo) - DateTime.UtcNow < TimeSpan.FromHours(24))
                return "Una reserva pagada solo admite cancelación hasta 24 horas antes de la salida.";
        }
        if (pagada && vueloCancelado && !administrador) return "Solicite al Administrador el reembolso simulado del 100 % por vuelo cancelado.";
        await db.Reservas.UpdateOneAsync(r => r._id == id, Builders<Reserva>.Update.Set(r => r.estado, "CANCELADA"));
        await db.Asignaciones.UpdateManyAsync(a => a.reservaId == id, Builders<Asignacion>.Update.Set(a => a.estado, "CANCELADA"));
        if (compra != null)
        {
            compra.estado = "ANULADA";
            compra.importeReembolso = pagada ? decimal.Round(compra.importe * (vueloCancelado ? 1m : .8m), 2) : 0m;
            foreach (var pago in compra.pagos.Where(p => p.estado == "APROBADO")) pago.estado = "REVERSADO";
            foreach (var comprobante in compra.comprobantes) comprobante.estado = "ANULADO";
            if (pagada) compra.comprobantes.Add(new ComprobanteCompra { idSql = Identificador(), tipo = "NOTA_CREDITO",
                numero = "NC-" + compra._id.ToUpperInvariant(), fechaEmision = DateTime.UtcNow, estado = "EMITIDO" });
            await db.Compras.ReplaceOneAsync(c => c._id == compra._id, compra);
        }
        return pagada ? $"Reserva cancelada y asientos liberados. Reembolso exclusivamente simulado: USD {compra!.importeReembolso:N2}." : "Reserva pendiente cancelada sin costo y asientos liberados.";
    }

    public async Task<string> CheckInAsync(string id, string usuarioId, bool personal)
    {
        var reserva = await ObtenerAsync(id, usuarioId, personal);
        var compra = reserva == null ? null : await CompraAsync(id);
        if (reserva?.estado != "CONFIRMADA" || compra?.EstaPagada != true) return "El check-in requiere reserva confirmada y pago aprobado.";
        var asignaciones = await AsignacionesAsync(id);
        foreach (var asignacion in asignaciones)
        {
            var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
            if (vuelo == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO")) return "El vuelo no está habilitado para check-in.";
            var faltan = SalidaUtc(vuelo) - DateTime.UtcNow;
            if (faltan > TimeSpan.FromHours(24) || faltan < TimeSpan.FromHours(1)) return "El check-in está disponible entre 24 horas y 1 hora antes de la salida (hora de Ecuador).";
        }
        await db.Asignaciones.UpdateManyAsync(a => a.reservaId == id && a.estado == "CONFIRMADA" && a.checkIn == null,
            Builders<Asignacion>.Update.Set(a => a.checkIn, new CheckInAsignacion { idSql = Identificador(), fechaRegistro = DateTime.UtcNow, estado = "COMPLETADO" }));
        return "Check-in completado. Presente su documento y el comprobante académico.";
    }
}
