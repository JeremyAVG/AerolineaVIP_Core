using System.Globalization;
using System.Security.Cryptography;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

// Operaciones del pasajero y del Counter. Identity entrega el titular; el formulario nunca decide usuario, precio ni estado.
public class ReservasService(AerolineaMongoContext db, ILogger<ReservasService> logger)
{
    private static readonly SemaphoreSlim Operaciones = new(1, 1);

    public static async Task ExpirarPendientesAsync(AerolineaMongoContext db)
    {
        await Operaciones.WaitAsync();
        try { await ExpirarAsync(db); }
        finally { Operaciones.Release(); }
    }

    private static async Task<T> EjecutarOperacionAsync<T>(Func<Task<T>> operacion)
    {
        await Operaciones.WaitAsync();
        try { return await operacion(); }
        finally { Operaciones.Release(); }
    }

    private async Task RegistrarOperacionAsync(string actorId, string reservaId, string operacion, string resultado)
    {
        try
        {
            await db.Auditoria.InsertOneAsync(new Auditoria
            {
                actorId = actorId, entidadId = reservaId, tipoEntidad = "Reserva",
                operacion = operacion, resultado = resultado, fechaUtc = DateTime.UtcNow
            });
        }
        catch (MongoException ex)
        {
            logger.LogError(ex, "Falló el registro de auditoría de {Operacion} para la reserva {ReservaId}.", operacion, reservaId);
        }
    }

    private static int Identificador() => RandomNumberGenerator.GetInt32(100000, int.MaxValue);
    private static bool IdValido(string? id) => ObjectId.TryParse(id, out _);

    private static DateTime SalidaUtc(Vuelo vuelo) => vuelo.SalidaUtc;

    private static async Task ExpirarAsync(AerolineaMongoContext db)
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

    // Pantalla 13: consulta con filtros por estado, fecha, código y documento del pasajero (DP-12: localizar por reserva y documento)
    public async Task<List<Reserva>> ListarAsync(string usuarioId, bool personal, string? estado = null, DateTime? desde = null,
        DateTime? hasta = null, string? codigo = null, string? documento = null)
    {
        await ExpirarPendientesAsync(db);
        var f = Builders<Reserva>.Filter;
        var filtro = personal ? f.Empty : f.Eq(r => r.usuarioId, usuarioId);
        if (!string.IsNullOrWhiteSpace(estado)) filtro &= f.Eq(r => r.estado, estado.Trim().ToUpperInvariant());
        if (desde.HasValue) filtro &= f.Gte(r => r.fechaCreacion, DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc));
        if (hasta.HasValue) filtro &= f.Lt(r => r.fechaCreacion, DateTime.SpecifyKind(hasta.Value.Date.AddDays(1), DateTimeKind.Utc));
        if (!string.IsNullOrWhiteSpace(codigo)) filtro &= f.Eq(r => r.codigoReserva, codigo.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(documento))
        {
            var doc = documento.Trim();
            var pasajeros = await db.Pasajeros.Find(p => p.numeroDocumento == doc).Project(p => p._id).ToListAsync();
            var reservas = await db.Asignaciones.Find(Builders<Asignacion>.Filter.In(a => a.pasajeroId, pasajeros)).Project(a => a.reservaId).ToListAsync();
            filtro &= f.In(r => r._id, reservas.Distinct());
        }
        return await db.Reservas.Find(filtro).SortByDescending(r => r.fechaCreacion).ToListAsync();
    }

    public Task<Reserva?> ObtenerAsync(string? id, string usuarioId, bool personal) =>
        EjecutarOperacionAsync(() => ObtenerConExpiracionAsync(id, usuarioId, personal));

    private async Task<Reserva?> ObtenerConExpiracionAsync(string? id, string usuarioId, bool personal)
    {
        if (!IdValido(id)) return null;
        await ExpirarAsync(db);
        var reserva = await db.Reservas.Find(r => r._id == id).FirstOrDefaultAsync();
        if (reserva == null || (!personal && reserva.usuarioId != usuarioId)) return null;
        return reserva;
    }

    public async Task<List<Asignacion>> AsignacionesAsync(string reservaId) =>
        await db.Asignaciones.Find(a => a.reservaId == reservaId).ToListAsync();

    public async Task<Compra?> CompraAsync(string reservaId) =>
        await db.Compras.Find(c => c.reservaId == reservaId).SortByDescending(c => c.fechaCompra).FirstOrDefaultAsync();

    // Datos para mostrar vuelos y pasajeros de una reserva o comprobante (solo lectura)
    public async Task<(Dictionary<string, Vuelo> Vuelos, Dictionary<string, Pasajero> Pasajeros)> DetalleAsignacionesAsync(List<Asignacion> asignaciones)
    {
        var vuelos = await db.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, asignaciones.Select(a => a.vueloId).Distinct())).ToListAsync();
        var pasajeros = await db.Pasajeros.Find(Builders<Pasajero>.Filter.In(p => p._id, asignaciones.Select(a => a.pasajeroId).Distinct())).ToListAsync();
        return (vuelos.ToDictionary(v => v._id), pasajeros.ToDictionary(p => p._id));
    }

    public async Task<DatosEmisor?> EmisorAsync() => await db.DatosEmisor.Find(Builders<DatosEmisor>.Filter.Empty).FirstOrDefaultAsync();

    // Pantallas 7-8 para itinerarios: vuelos del itinerario y asientos libres en TODOS los tramos (DP-09: mínimo de los tramos)
    public async Task<(Itinerario? Itinerario, List<Vuelo> Vuelos, List<int> AsientosLibres)> DisponibilidadItinerarioAsync(string? itinerarioId)
    {
        await ExpirarPendientesAsync(db);
        return await ConsultarItinerarioAsync(itinerarioId);
    }

    private async Task<(Itinerario? Itinerario, List<Vuelo> Vuelos, List<int> AsientosLibres)> ConsultarItinerarioAsync(string? itinerarioId)
    {
        if (!IdValido(itinerarioId)) return (null, new(), new());
        var itinerario = await db.Itinerarios.Find(i => i._id == itinerarioId).FirstOrDefaultAsync();
        if (itinerario == null) return (null, new(), new());
        var ids = itinerario.TramosOrdenados().Select(t => t.vueloId).ToList();
        var porId = (await db.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, ids)).ToListAsync()).ToDictionary(v => v._id);
        var vuelos = ids.Where(porId.ContainsKey).Select(id => porId[id]).ToList();
        if (!itinerario.EstaActivo || vuelos.Count == 0 || vuelos.Count != ids.Count || !itinerario.TieneContinuidad(porId) ||
            vuelos.Any(v => !v.HorarioValido || v.aeronave == null || v.estado is not ("PROGRAMADO" or "CONFIRMADO") ||
                v.SalidaUtc.AddHours(-2) <= DateTime.UtcNow) ||
            (vuelos.Any(v => v.EsTramoDominical) && !Itinerario.ConexionGalapagosValida(vuelos, AdministracionService.MinutosConexion)))
            return (itinerario, vuelos, new());
        var ocupadas = await db.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, ids));
        var libres = Enumerable.Range(1, Vuelo.CapacidadMaximaPorVuelo)
            .Where(n => vuelos.All(v => !ocupadas.Any(a => a.vueloId == v._id && a.numeroAsiento == n))).ToList();
        return (itinerario, vuelos, libres);
    }

    // Pantallas 8-10: reserva de un vuelo individual (no se venden tramos dominicales aislados, DP-09)
    public Task<(string? Id, string Mensaje)> CrearAsync(string usuarioId, string vueloId, int asiento,
        Pasajero datosPasajero, string? actorId = null) =>
        EjecutarOperacionAsync(() => CrearVueloAsync(usuarioId, vueloId, asiento, datosPasajero, actorId));

    private async Task<(string? Id, string Mensaje)> CrearVueloAsync(string usuarioId, string vueloId, int asiento,
        Pasajero datosPasajero, string? actorId)
    {
        await ExpirarAsync(db);
        if (!IdValido(vueloId)) return (null, "Seleccione un vuelo válido.");
        var vuelo = await db.Vuelos.Find(v => v._id == vueloId).FirstOrDefaultAsync();
        if (vuelo == null) return (null, "El vuelo ya no admite reservas.");
        if (vuelo.frecuencia.diaSemana == 7)
            return (null, "Los vuelos del domingo se venden solo como itinerario completo con escalas. Búsquelo en la sección de itinerarios.");
        return await CrearEnVuelosAsync(usuarioId, new List<Vuelo> { vuelo }, asiento, datosPasajero, actorId);
    }

    // DP-09 / DP-10: reserva de un itinerario completo; el pasajero ocupa el mismo asiento en cada tramo
    public Task<(string? Id, string Mensaje)> CrearItinerarioAsync(string usuarioId, string itinerarioId, int asiento,
        Pasajero datosPasajero, string? actorId = null) =>
        EjecutarOperacionAsync(() => CrearItinerarioInternoAsync(usuarioId, itinerarioId, asiento, datosPasajero, actorId));

    private async Task<(string? Id, string Mensaje)> CrearItinerarioInternoAsync(string usuarioId, string itinerarioId, int asiento,
        Pasajero datosPasajero, string? actorId)
    {
        await ExpirarAsync(db);
        var (itinerario, vuelos, _) = await ConsultarItinerarioAsync(itinerarioId);
        if (itinerario == null || !itinerario.EstaActivo) return (null, "El itinerario no está disponible para la venta.");
        if (vuelos.Count != itinerario.tramos.Count || vuelos.Count == 0) return (null, "El itinerario tiene tramos sin vuelo. Solicite revisión administrativa.");
        var porId = vuelos.ToDictionary(v => v._id);
        if (!itinerario.TieneContinuidad(porId) || (vuelos.Any(v => v.EsTramoDominical) &&
            !Itinerario.ConexionGalapagosValida(vuelos, AdministracionService.MinutosConexion)))
            return (null, "El itinerario no tiene una conexión válida.");
        return await CrearEnVuelosAsync(usuarioId, vuelos, asiento, datosPasajero, actorId);
    }

    // Asientos libres en todos los vuelos de la reserva (para añadir otro pasajero)
    public async Task<List<int>> AsientosLibresAsync(List<Asignacion> asignaciones)
    {
        var ids = asignaciones.Where(a => a.OcupaAsiento).Select(a => a.vueloId).Distinct().ToList();
        if (ids.Count == 0) return new();
        var ocupadas = await db.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, ids));
        return Enumerable.Range(1, Vuelo.CapacidadMaximaPorVuelo)
            .Where(n => ids.All(v => !ocupadas.Any(a => a.vueloId == v && a.numeroAsiento == n))).ToList();
    }

    // Pantalla 9 "añadir pasajero": agrega otro pasajero a una reserva pendiente sin compra iniciada
    public Task<(bool Ok, string Mensaje)> AgregarPasajeroAsync(string reservaId, string usuarioId, bool personal, int asiento,
        Pasajero datosPasajero) =>
        EjecutarOperacionAsync(() => AgregarPasajeroInternoAsync(reservaId, usuarioId, personal, asiento, datosPasajero));

    private async Task<(bool Ok, string Mensaje)> AgregarPasajeroInternoAsync(string reservaId, string usuarioId, bool personal, int asiento,
        Pasajero datosPasajero)
    {
        var reserva = await ObtenerConExpiracionAsync(reservaId, usuarioId, personal);
        if (reserva == null) return (false, "Reserva no encontrada.");
        if (reserva.estado != "PENDIENTE") return (false, "Solo se agregan pasajeros a una reserva pendiente.");
        if (await CompraAsync(reservaId) != null) return (false, "La reserva ya tiene un proceso de pago iniciado; cree una reserva nueva.");
        var actuales = (await AsignacionesAsync(reservaId)).Where(a => a.OcupaAsiento).ToList();
        var ids = actuales.Select(a => a.vueloId).Distinct().ToList();
        var vuelos = await db.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, ids)).ToListAsync();
        if (vuelos.Count == 0) return (false, "La reserva no tiene vuelos vigentes.");
        var validacion = await ValidarAsync(vuelos, asiento);
        if (validacion != null) return (false, validacion);
        var (pasajero, error) = await ResolverPasajeroAsync(datosPasajero);
        if (pasajero == null) return (false, error!);
        var insertado = await InsertarAsignacionesAsync(reserva._id, pasajero._id, vuelos, asiento);
        return insertado == null ? (true, "Pasajero añadido a la reserva.") : (false, insertado);
    }

    // Valida estado, horario, asiento existente y disponibilidad en cada vuelo; devuelve null si todo está bien
    private async Task<string?> ValidarAsync(List<Vuelo> vuelos, int asiento)
    {
        if (!Asignacion.AsientoValido(asiento)) return "Seleccione un asiento entre 1 y 7.";
        foreach (var vuelo in vuelos)
        {
            if (!vuelo.HorarioValido || vuelo.aeronave == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO") || SalidaUtc(vuelo) <= DateTime.UtcNow)
                return "El vuelo ya no admite reservas.";
            if (vuelo.Precio <= 0) return "El vuelo no tiene una tarifa válida. Solicite revisión administrativa.";
            if (SalidaUtc(vuelo).AddHours(-2) <= DateTime.UtcNow) return "Las reservas cierran dos horas antes de la salida.";
            var aeronave = await db.Aeronaves.Find(a => a._id == vuelo.aeronave.aeronaveId).FirstOrDefaultAsync();
            if (aeronave == null || !aeronave.PuedeAsignarse() || !aeronave.asientos.Any(a => a.numeroAsiento == asiento)) return "El asiento no existe en esta aeronave.";
            var ocupadas = await db.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.Eq(a => a.vueloId, vuelo._id));
            if (ocupadas.Any(a => a.numeroAsiento == asiento)) return "El asiento ya no está disponible en " + vuelo.RutaTexto + ".";
        }
        return null;
    }

    // Busca el pasajero por documento o lo registra (pantalla 9)
    private async Task<(Pasajero? Pasajero, string? Error)> ResolverPasajeroAsync(Pasajero datosPasajero)
    {
        var pasajero = new Pasajero
        {
            _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(),
            tipoDocumento = new TipoDocumento { codigo = "CEDULA", descripcion = "Documento de identidad" },
            numeroDocumento = datosPasajero.numeroDocumento?.Trim() ?? "",
            nombres = datosPasajero.nombres?.Trim() ?? "",
            apellidos = datosPasajero.apellidos?.Trim() ?? "",
            correo = string.IsNullOrWhiteSpace(datosPasajero.correo) ? null : datosPasajero.correo.Trim(),
            fechaRegistro = DateTime.UtcNow
        };
        if (!pasajero.DatosDeReservaValidos())
            return (null, "Revise documento (5–20 caracteres), nombres, apellidos y correo del pasajero.");
        var existente = await db.Pasajeros.Find(p => p.tipoDocumento.codigo == pasajero.tipoDocumento.codigo && p.numeroDocumento == pasajero.numeroDocumento).FirstOrDefaultAsync();
        if (existente != null)
        {
            if (!string.Equals(existente.nombres.Trim(), pasajero.nombres, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(existente.apellidos.Trim(), pasajero.apellidos, StringComparison.OrdinalIgnoreCase))
                return (null, "El documento ya está registrado con otros nombres. Solicite asistencia al Counter.");
            return (existente, null);
        }
        try { await db.Pasajeros.InsertOneAsync(pasajero); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        { return (null, "El documento fue registrado al mismo tiempo. Vuelva a intentarlo."); }
        return (pasajero, null);
    }

    // Inserta una asignación por vuelo; si un índice único rechaza alguna, revierte las insertadas. Devuelve null si todo salió bien.
    private async Task<string?> InsertarAsignacionesAsync(string reservaId, string pasajeroId, List<Vuelo> vuelos, int asiento)
    {
        var insertadas = new List<string>();
        try
        {
            foreach (var vuelo in vuelos)
            {
                var asignacion = new Asignacion
                {
                    _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), reservaId = reservaId,
                    pasajeroId = pasajeroId, vueloId = vuelo._id, numeroAsiento = asiento,
                    importeTramo = vuelo.Precio, fechaAsignacion = DateTime.UtcNow, estado = "PENDIENTE"
                };
                await db.Asignaciones.InsertOneAsync(asignacion);
                insertadas.Add(asignacion._id);
            }
            return null;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            if (insertadas.Count > 0)
                await db.Asignaciones.UpdateManyAsync(Builders<Asignacion>.Filter.In(a => a._id, insertadas),
                    Builders<Asignacion>.Update.Set(a => a.estado, "CANCELADA"));
            return "El asiento o el pasajero ya no están disponibles para este vuelo. Seleccione otro asiento.";
        }
    }

    private async Task<(string? Id, string Mensaje)> CrearEnVuelosAsync(string usuarioId, List<Vuelo> vuelos, int asiento,
        Pasajero datosPasajero, string? actorId)
    {
        var validacion = await ValidarAsync(vuelos, asiento);
        if (validacion != null) return (null, validacion);
        var (pasajero, error) = await ResolverPasajeroAsync(datosPasajero);
        if (pasajero == null) return (null, error!);
        var activas = await db.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, vuelos.Select(v => v._id)));
        if (activas.Any(a => a.pasajeroId == pasajero._id)) return (null, "El pasajero ya tiene un asiento activo en este vuelo.");
        // DP-07: retención de 24 horas o hasta dos horas antes de la primera salida
        var creacion = DateTime.UtcNow;
        var vencimiento = Reserva.Vencimiento(creacion, vuelos.Min(SalidaUtc));
        var reserva = new Reserva
        {
            _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), usuarioId = usuarioId,
            codigoReserva = "RV-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            fechaCreacion = creacion, fechaExpiracion = vencimiento, estado = "PENDIENTE"
        };
        try { await db.Reservas.InsertOneAsync(reserva); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        { return (null, "No se pudo generar el código de reserva. Vuelva a intentarlo."); }
        var fallo = await InsertarAsignacionesAsync(reserva._id, pasajero._id, vuelos, asiento);
        if (fallo != null)
        {
            await db.Reservas.UpdateOneAsync(r => r._id == reserva._id, Builders<Reserva>.Update.Set(r => r.estado, "CANCELADA"));
            return (null, fallo);
        }
        await RegistrarOperacionAsync(actorId ?? usuarioId, reserva._id, "RESERVAR", "APROBADO");
        return (reserva._id, "Reserva creada. Retención de hasta 24 horas o hasta dos horas antes de la salida, lo que ocurra primero.");
    }

    // DP-05: número de factura académica secuencial ACAD-000001
    private async Task<string> SiguienteFacturaAsync()
    {
        var emitidas = await db.Compras.CountDocumentsAsync(Builders<Compra>.Filter.ElemMatch(c => c.comprobantes, x => x.tipo == "FACTURA"));
        return "ACAD-" + (emitidas + 1).ToString("D6", CultureInfo.InvariantCulture);
    }

    // Pantalla 11: pago simulado. El Counter puede pagar por un cliente existente (DP-13).
    public Task<string> PagarAsync(string id, string usuarioId, bool personal, string ultimosCuatro, string titular) =>
        EjecutarOperacionAsync(() => PagarInternoAsync(id, usuarioId, personal, ultimosCuatro, titular));

    private async Task<string> PagarInternoAsync(string id, string usuarioId, bool personal, string ultimosCuatro, string titular)
    {
        var reserva = await ObtenerConExpiracionAsync(id, usuarioId, personal);
        if (reserva == null) return "Reserva no encontrada.";
        if (reserva.estado != "PENDIENTE") return "Solo se puede pagar una reserva pendiente y vigente.";
        if (ultimosCuatro == null || ultimosCuatro.Length != 4 || !ultimosCuatro.All(char.IsDigit) || string.IsNullOrWhiteSpace(titular) || titular.Length > 100)
            return "Ingrese cuatro dígitos ficticios y un titular de hasta 100 caracteres.";
        var asignaciones = (await AsignacionesAsync(id)).Where(a => a.estado != "CANCELADA").ToList();
        if (asignaciones.Count == 0 || asignaciones.Any(a => a.estado != "PENDIENTE")) return "La reserva no tiene asientos pendientes válidos.";
        foreach (var asignacion in asignaciones)
        {
            var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
            if (vuelo == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO") || SalidaUtc(vuelo) <= DateTime.UtcNow)
                return "El vuelo ya no permite realizar el pago.";
        }
        var compra = await CompraAsync(id);
        if (compra?.EstaPagada == true) return "La compra ya está pagada.";
        if (compra == null || compra.estado != "PENDIENTE")
        {
            compra = new Compra { _id = ObjectId.GenerateNewId().ToString(), idSql = Identificador(), reservaId = id,
                fechaCompra = DateTime.UtcNow, importe = Compra.CalcularImporte(asignaciones), estado = "PENDIENTE", claveIdempotencia = id };
            try { await db.Compras.InsertOneAsync(compra); }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            { return "La compra se está procesando. Consulte la reserva antes de reintentar."; }
        }
        var rechazado = Compra.PagoSimuladoRechazado(ultimosCuatro);
        var pago = new PagoCompra { idSql = Identificador(), fechaPago = DateTime.UtcNow, importe = compra.importe,
            estado = rechazado ? "RECHAZADO" : "APROBADO", metodoPago = "TARJETA_CREDITO", marcaTarjeta = "VISA",
            ultimosCuatroDigitos = ultimosCuatro, nombreTitular = titular.Trim(), codigoOperacion = "SIM-" + Guid.NewGuid().ToString("N"),
            esSimulado = true, mensajeResultado = rechazado ? "Pago simulado rechazado." : "Pago simulado aprobado." };
        if (rechazado)
        {
            await db.Compras.UpdateOneAsync(c => c._id == compra._id && c.estado == "PENDIENTE", Builders<Compra>.Update.Push(c => c.pagos, pago));
            await RegistrarOperacionAsync(usuarioId, id, "PAGAR", "RECHAZADO");
            return "Pago simulado rechazado: los dígitos ficticios terminan en 0000. Puede reintentar.";
        }
        // La factura secuencial puede chocar con otra emitida al mismo tiempo: el índice único lo detecta y se reintenta.
        for (var intento = 0; intento < 5; intento++)
        {
            var cambio = Builders<Compra>.Update.Push(c => c.pagos, pago).Set(c => c.estado, "PAGADA")
                .PushEach(c => c.comprobantes, new[]
                {
                    new ComprobanteCompra { idSql = Identificador(), tipo = "CONFIRMACION", numero = "CONF-" + reserva.CodigoTexto, fechaEmision = DateTime.UtcNow, estado = "EMITIDO" },
                    new ComprobanteCompra { idSql = Identificador(), tipo = "FACTURA", numero = await SiguienteFacturaAsync(), fechaEmision = DateTime.UtcNow, estado = "EMITIDO" }
                });
            try
            {
                var resultado = await db.Compras.UpdateOneAsync(c => c._id == compra._id && c.estado == "PENDIENTE", cambio);
                if (resultado.ModifiedCount == 0) return "La compra ya fue procesada. Consulte su comprobante.";
                await db.Reservas.UpdateOneAsync(r => r._id == id && r.estado == "PENDIENTE", Builders<Reserva>.Update.Set(r => r.estado, "CONFIRMADA"));
                await db.Asignaciones.UpdateManyAsync(a => a.reservaId == id && a.estado == "PENDIENTE", Builders<Asignacion>.Update.Set(a => a.estado, "CONFIRMADA"));
                await RegistrarOperacionAsync(usuarioId, id, "PAGAR", "APROBADO");
                return "Compra confirmada y pago simulado aprobado. Ya puede consultar su comprobante académico.";
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey) { }
        }
        return "No se pudo emitir el comprobante. Vuelva a intentar el pago en unos segundos.";
    }

    // Pantalla 14 y DP-08: cancelación de la reserva completa (incluye todos los tramos del itinerario)
    public Task<string> CancelarAsync(string id, string usuarioId, bool personal, bool counter, bool administrador) =>
        EjecutarOperacionAsync(() => CancelarInternoAsync(id, usuarioId, personal, counter, administrador));

    private async Task<string> CancelarInternoAsync(string id, string usuarioId, bool personal, bool counter, bool administrador)
    {
        var reserva = await ObtenerConExpiracionAsync(id, usuarioId, personal);
        if (reserva == null || !Reserva.TransicionPermitida(reserva.estado, "CANCELADA")) return "La reserva no admite cancelación.";
        var asignaciones = (await AsignacionesAsync(id)).Where(a => a.estado != "CANCELADA").ToList();
        if (asignaciones.Any(a => a.TieneCheckIn)) return "No se puede cancelar una reserva con check-in completado.";
        var compra = await CompraAsync(id);
        var pagada = compra?.EstaPagada == true;
        if (counter && !administrador && pagada) return "El Counter solamente puede cancelar reservas pendientes de pago.";
        var vuelos = await db.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, asignaciones.Select(a => a.vueloId))).ToListAsync();
        if (vuelos.Count != asignaciones.Select(a => a.vueloId).Distinct().Count() || vuelos.Any(v => !v.HorarioValido))
            return "No se encontró un vuelo válido para la reserva. Solicite asistencia administrativa.";

        var vueloCancelado = vuelos.Any(v => v.estado == "CANCELADO");
        if (pagada && vueloCancelado && !administrador) return "Solicite al Administrador el reembolso simulado del 100 % por vuelo cancelado.";
        if (!vueloCancelado && vuelos.Any(v => SalidaUtc(v) <= DateTime.UtcNow))
            return "No se puede cancelar después de la salida del vuelo.";
        if (pagada && !vueloCancelado && vuelos.Any(v => SalidaUtc(v) - DateTime.UtcNow < TimeSpan.FromHours(24)))
            return "Una reserva pagada solo admite cancelación hasta 24 horas antes de la salida.";

        var cambio = await db.Reservas.UpdateOneAsync(r => r._id == id && r.estado == reserva.estado,
            Builders<Reserva>.Update.Set(r => r.estado, "CANCELADA"));
        if (cambio.ModifiedCount == 0) return "La reserva cambió de estado. Consulte su detalle.";
        await db.Asignaciones.UpdateManyAsync(a => a.reservaId == id, Builders<Asignacion>.Update.Set(a => a.estado, "CANCELADA"));
        if (compra != null)
        {
            compra.estado = "ANULADA";
            compra.importeReembolso = pagada ? Compra.CalcularReembolso(compra.importe, vueloCancelado) : 0m;
            foreach (var pago in compra.pagos.Where(p => p.estado == "APROBADO")) pago.estado = "REVERSADO";
            foreach (var comprobante in compra.comprobantes) comprobante.estado = "ANULADO";
            if (pagada) compra.comprobantes.Add(new ComprobanteCompra { idSql = Identificador(), tipo = "NOTA_CREDITO",
                numero = "NC-" + compra._id.ToUpperInvariant(), fechaEmision = DateTime.UtcNow, estado = "EMITIDO" });
            await db.Compras.ReplaceOneAsync(c => c._id == compra._id, compra);
        }
        await RegistrarOperacionAsync(usuarioId, id, "CANCELAR", "APROBADO");
        return pagada ? $"Reserva cancelada y asientos liberados. Reembolso exclusivamente simulado: USD {compra!.importeReembolso!.Value.ToString("N2", CultureInfo.InvariantCulture)}." : "Reserva pendiente cancelada sin costo y asientos liberados.";
    }

    // Pantalla 15 y DP-12: check-in entre 24 h y 1 h antes de cada tramo, con pago aprobado
    public Task<string> CheckInAsync(string id, string usuarioId, bool personal) =>
        EjecutarOperacionAsync(() => CheckInInternoAsync(id, usuarioId, personal));

    private async Task<string> CheckInInternoAsync(string id, string usuarioId, bool personal)
    {
        var reserva = await ObtenerConExpiracionAsync(id, usuarioId, personal);
        var compra = reserva == null ? null : await CompraAsync(id);
        if (reserva?.estado != "CONFIRMADA" || compra?.EstaPagada != true) return "El check-in requiere reserva confirmada y pago aprobado.";
        var asignaciones = (await AsignacionesAsync(id)).Where(a => a.estado == "CONFIRMADA" && !a.TieneCheckIn).ToList();
        if (asignaciones.Count == 0) return "Todos los pasajeros de la reserva ya tienen check-in.";
        var habilitadas = new List<string>();
        foreach (var asignacion in asignaciones)
        {
            var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
            if (vuelo == null || vuelo.estado is not ("PROGRAMADO" or "CONFIRMADO")) continue;
            if (vuelo.CheckInHabilitado(DateTime.UtcNow)) habilitadas.Add(asignacion._id);
        }
        if (habilitadas.Count == 0) return "El check-in está disponible entre 24 horas y 1 hora antes de la salida de cada tramo (hora de Ecuador).";
        var filtro = Builders<Asignacion>.Filter.In(a => a._id, habilitadas) &
            Builders<Asignacion>.Filter.Eq(a => a.estado, "CONFIRMADA") &
            Builders<Asignacion>.Filter.Ne(a => a.checkIn!.estado, "COMPLETADO");
        var resultado = await db.Asignaciones.UpdateManyAsync(filtro, Builders<Asignacion>.Update.Set(a => a.checkIn,
            new CheckInAsignacion { idSql = Identificador(), fechaRegistro = DateTime.UtcNow, estado = "COMPLETADO" }));
        if (resultado.ModifiedCount == 0) return "El check-in ya fue procesado o la asignación dejó de estar confirmada.";
        await RegistrarOperacionAsync(usuarioId, id, "CHECK_IN", "APROBADO");
        return resultado.ModifiedCount == asignaciones.Count
            ? "Check-in completado. Presente su documento y el comprobante académico."
            : "Check-in completado para los tramos dentro de la ventana. Los demás tramos se habilitan 24 horas antes de su salida.";
    }

    // DP-12: el Counter anula un check-in registrado por error, antes de la salida
    public Task<string> AnularCheckInAsync(string reservaId, string asignacionId, string? actorId = null) =>
        EjecutarOperacionAsync(() => AnularCheckInInternoAsync(reservaId, asignacionId, actorId));

    private async Task<string> AnularCheckInInternoAsync(string reservaId, string asignacionId, string? actorId)
    {
        if (!IdValido(reservaId) || !IdValido(asignacionId)) return "Asignación no encontrada.";
        var asignacion = await db.Asignaciones.Find(a => a._id == asignacionId && a.reservaId == reservaId).FirstOrDefaultAsync();
        if (asignacion == null || !asignacion.TieneCheckIn) return "La asignación no tiene un check-in completado.";
        var vuelo = await db.Vuelos.Find(v => v._id == asignacion.vueloId).FirstOrDefaultAsync();
        if (vuelo == null || SalidaUtc(vuelo) <= DateTime.UtcNow) return "No se anula un check-in después de la salida del vuelo.";
        var anulacion = await db.Asignaciones.UpdateOneAsync(
            a => a._id == asignacionId && a.checkIn != null && a.checkIn.estado == "COMPLETADO",
            Builders<Asignacion>.Update.Set(a => a.checkIn!.estado, "ANULADO"));
        if (anulacion.ModifiedCount == 0) return "El check-in ya fue anulado.";
        if (actorId != null) await RegistrarOperacionAsync(actorId, reservaId, "ANULAR_CHECK_IN", "APROBADO");
        return "Check-in anulado. El pasajero puede volver a registrarlo dentro de la ventana permitida.";
    }
}
