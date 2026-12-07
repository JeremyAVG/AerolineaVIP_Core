using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

// Operaciones administrativas con el driver oficial. Los subdocumentos se reconstruyen
// desde los registros existentes: el formulario no decide los datos relacionados.
public class AdministracionService(AerolineaMongoContext db)
{
    // DP-03 y DP-10: parámetro de preparación entre operaciones y tiempo mínimo de conexión
    public const int MinutosPreparacion = 60;
    public const int MinutosConexion = 60;

    // Pantalla 19: revisar asignaciones (vuelos) de una aeronave
    public Task<List<Vuelo>> VuelosDeAeronaveAsync(string id) =>
        db.Vuelos.Find(v => v.aeronave != null && v.aeronave.aeronaveId == id).SortByDescending(v => v.fechaOperacion).Limit(30).ToListAsync();

    public Task<List<Aeropuerto>> AeropuertosAsync() => db.Aeropuertos.Find(_ => true).SortBy(x => x.codigoIATA).ToListAsync();
    public Task<List<Aeronave>> AeronavesAsync() => db.Aeronaves.Find(_ => true).SortBy(x => x.matricula).ToListAsync();
    public Task<List<Ruta>> RutasAsync() => db.Rutas.Find(_ => true).ToListAsync();
    public Task<List<Itinerario>> ItinerariosAsync() => db.Itinerarios.Find(_ => true).SortBy(x => x.referencia).ToListAsync();
    public Task<List<Vuelo>> VuelosAsync() => db.Vuelos.Find(_ => true).SortBy(x => x.fechaOperacion).ToListAsync();
    public Task<Aeropuerto?> AeropuertoAsync(string? id) => ObtenerAsync(db.Aeropuertos, id);
    public Task<Aeronave?> AeronaveAsync(string? id) => ObtenerAsync(db.Aeronaves, id);
    public Task<Ruta?> RutaAsync(string? id) => ObtenerAsync(db.Rutas, id);
    public Task<Vuelo?> VueloAsync(string? id) => ObtenerAsync(db.Vuelos, id);
    public Task<Pasajero?> PasajeroAsync(string? id) => ObtenerAsync(db.Pasajeros, id);
    public Task<Itinerario?> ItinerarioAsync(string? id) => ObtenerAsync(db.Itinerarios, id);

    private static async Task<T?> ObtenerAsync<T>(IMongoCollection<T> coleccion, string? id)
    {
        if (!ObjectId.TryParse(id, out var oid)) return default;
        return await coleccion.Find(Builders<T>.Filter.Eq("_id", oid)).FirstOrDefaultAsync();
    }

    private static async Task<int> SiguienteAsync<T>(IMongoCollection<T> coleccion)
    {
        var documento = await coleccion.Find(Builders<T>.Filter.Empty)
            .Sort(Builders<T>.Sort.Descending("idSql"))
            .Project(Builders<T>.Projection.Include("idSql")).FirstOrDefaultAsync();
        return documento == null ? 1 : documento.GetValue("idSql", 0).ToInt32() + 1;
    }

    private static async Task GuardarAsync<T>(IMongoCollection<T> coleccion, T documento, string id, bool nuevo)
    {
        try
        {
            if (nuevo) await coleccion.InsertOneAsync(documento);
            else
            {
                var resultado = await coleccion.ReplaceOneAsync(Builders<T>.Filter.Eq("_id", ObjectId.Parse(id)), documento);
                if (resultado.MatchedCount == 0) throw new InvalidOperationException("El registro ya no existe.");
            }
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        { throw new InvalidOperationException("Ya existe un registro con esos datos. Revise códigos, matrícula, documento u horario."); }
        catch (MongoWriteException)
        { throw new InvalidOperationException("Los datos no cumplen las reglas de la base. Revise los campos del formulario."); }
    }

    public async Task GuardarAeropuertoAsync(Aeropuerto dato, bool nuevo)
    {
        if (nuevo) { dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Aeropuertos); }
        else { var anterior = await AeropuertoAsync(dato._id) ?? throw new InvalidOperationException("Aeropuerto inexistente."); dato.idSql = anterior.idSql; }
        await GuardarAsync(db.Aeropuertos, dato, dato._id, nuevo);
    }

    public async Task GuardarAeronaveAsync(Aeronave dato, bool nuevo)
    {
        if (!new[] { "DISPONIBLE", "NO_DISPONIBLE" }.Contains(dato.estado)) throw new InvalidOperationException("Estado de aeronave no válido.");
        if (nuevo)
        {
            if (await db.Aeronaves.CountDocumentsAsync(_ => true) >= 3) throw new InvalidOperationException("La flota académica está limitada a tres aeronaves.");
            dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Aeronaves);
            dato.modelo = new ModeloAeronave { idSql = 1, fabricante = "Embraer", nombre = "Phenom 300E", capacidadAsientos = 7 };
            var codigos = new[] { "1D", "2D", "2I", "3D", "3I", "4D", "4I" };
            dato.asientos = codigos.Select((codigo, i) => new AsientoAeronave { numeroAsiento = i + 1, codigo = codigo, fila = codigo[0] - '0', lado = codigo[1].ToString(), ubicacion = "VENTANA" }).ToList();
        }
        else
        {
            var anterior = await AeronaveAsync(dato._id) ?? throw new InvalidOperationException("Aeronave inexistente.");
            dato.idSql = anterior.idSql; dato.modelo = anterior.modelo; dato.asientos = anterior.asientos;
            if (dato.estado != "DISPONIBLE" && await db.Vuelos.Find(v => v.aeronave != null && v.aeronave.aeronaveId == dato._id && (v.estado == "PROGRAMADO" || v.estado == "CONFIRMADO") && v.fechaOperacion >= DateTime.Today).AnyAsync())
                throw new InvalidOperationException("Reasigne primero los vuelos programados de esta aeronave.");
        }
        await GuardarAsync(db.Aeronaves, dato, dato._id, nuevo);
    }

    public async Task GuardarRutaAsync(Ruta dato, bool nuevo)
    {
        var origen = await AeropuertoAsync(dato.origen?.aeropuertoId);
        var destino = await AeropuertoAsync(dato.destino?.aeropuertoId);
        if (origen == null || destino == null || !origen.activo || !destino.activo || origen._id == destino._id) throw new InvalidOperationException("Seleccione aeropuertos activos y diferentes.");
        if (dato.frecuencias.Count == 0 || dato.frecuencias.Any(f => f.diaSemana < 1 || f.diaSemana > 7 || !TimeOnly.TryParse(f.horaSalida, out _) || !TimeOnly.TryParse(f.horaLlegada, out _)))
            throw new InvalidOperationException("Registre al menos una frecuencia con día (1 a 7) y horas válidas.");
        if (dato.frecuencias.GroupBy(f => new { f.diaSemana, f.horaSalida }).Any(g => g.Count() > 1)) throw new InvalidOperationException("No repita el día y hora de una frecuencia.");
        if (nuevo) { dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Rutas); }
        else { var anterior = await RutaAsync(dato._id) ?? throw new InvalidOperationException("Ruta inexistente."); dato.idSql = anterior.idSql; }
        dato.origen = origen.ComoResumen(); dato.destino = destino.ComoResumen();
        for (var i = 0; i < dato.frecuencias.Count; i++) if (dato.frecuencias[i].idSql == 0) dato.frecuencias[i].idSql = dato.idSql * 100 + i + 1;
        await GuardarAsync(db.Rutas, dato, dato._id, nuevo);
    }

    public async Task GuardarVueloAsync(Vuelo dato, string rutaId, string aeronaveId, int frecuenciaId, bool nuevo)
    {
        if (!nuevo && dato.estado == "CANCELADO")
        {
            var vuelo = await VueloAsync(dato._id) ?? throw new InvalidOperationException("Vuelo inexistente.");
            if (vuelo.estado == "COMPLETADO") throw new InvalidOperationException("Un vuelo completado no puede cancelarse.");
            await db.Vuelos.UpdateOneAsync(v => v._id == vuelo._id && v.estado == vuelo.estado,
                Builders<Vuelo>.Update.Set(v => v.estado, "CANCELADO"));
            return;
        }

        var ruta = await RutaAsync(rutaId);
        var avion = await AeronaveAsync(aeronaveId);
        if (ruta == null || !ruta.activa || !ruta.OperaEnFecha(dato.fechaOperacion)) throw new InvalidOperationException("La ruta no opera en la fecha seleccionada.");
        var dia = dato.fechaOperacion.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)dato.fechaOperacion.DayOfWeek;
        var frecuencia = ruta.frecuencias.FirstOrDefault(f => f.idSql == frecuenciaId && f.activa && f.diaSemana == dia);
        if (frecuencia == null) throw new InvalidOperationException("Seleccione una frecuencia activa que corresponda al día del vuelo.");
        if (avion == null || !avion.PuedeAsignarse() || avion.modelo.capacidadAsientos != 7) throw new InvalidOperationException("Seleccione una aeronave disponible de siete asientos.");
        if (!new[] { "PROGRAMADO", "CONFIRMADO", "CANCELADO", "COMPLETADO" }.Contains(dato.estado)) throw new InvalidOperationException("Estado de vuelo no válido.");
        if (!nuevo)
        {
            var anterior = await VueloAsync(dato._id) ?? throw new InvalidOperationException("Vuelo inexistente.");
            dato.idSql = anterior.idSql;
            if (await db.Asignaciones.Find(a => a.vueloId == dato._id).AnyAsync()) throw new InvalidOperationException("Un vuelo con pasajeros asignados no se modifica; gestione sus reservas primero.");
        }
        else { dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Vuelos); }
        dato.fechaOperacion = DateTime.SpecifyKind(dato.fechaOperacion.Date, DateTimeKind.Utc);
        dato.ruta = new RutaVuelo { rutaId = ruta._id, origen = ruta.origen, destino = ruta.destino, tarifaReferencial = ruta.tarifaReferencial };
        dato.frecuencia = new FrecuenciaVuelo { idSql = frecuencia.idSql, diaSemana = frecuencia.diaSemana, horaSalida = frecuencia.horaSalida, horaLlegada = frecuencia.horaLlegada };
        dato.aeronave = new AeronaveVuelo { aeronaveId = avion._id, matricula = avion.matricula, fabricante = avion.modelo.fabricante, modelo = avion.modelo.nombre, capacidadAsientos = avion.modelo.capacidadAsientos };
        if (!dato.HorarioValido) throw new InvalidOperationException("La hora de llegada debe ser posterior a la salida.");
        if (dato.estado is "PROGRAMADO" or "CONFIRMADO")
        {
            var programados = await db.Vuelos.Find(v => v._id != dato._id && v.aeronave != null &&
                v.aeronave.aeronaveId == avion._id && v.estado != "CANCELADO").ToListAsync();
            var operaciones = programados.Where(v => v.HorarioValido).OrderBy(v => v.SalidaUtc).ToList();
            var anterior = operaciones.LastOrDefault(v => v.SalidaUtc <= dato.SalidaUtc);
            var siguiente = operaciones.FirstOrDefault(v => v.SalidaUtc > dato.SalidaUtc);
            if ((anterior != null && anterior.LlegadaUtc.AddMinutes(MinutosPreparacion) > dato.SalidaUtc) ||
                (siguiente != null && dato.LlegadaUtc.AddMinutes(MinutosPreparacion) > siguiente.SalidaUtc))
            {
                throw new InvalidOperationException($"La aeronave necesita {MinutosPreparacion} minutos de preparación entre vuelos.");
            }
            if ((anterior != null && anterior.ruta.destino.aeropuertoId != dato.ruta.origen.aeropuertoId) ||
                (siguiente != null && dato.ruta.destino.aeropuertoId != siguiente.ruta.origen.aeropuertoId))
            {
                throw new InvalidOperationException("La salida debe coincidir con el aeropuerto donde quedó la aeronave y su llegada con el origen de la siguiente operación.");
            }
        }
        await GuardarAsync(db.Vuelos, dato, dato._id, nuevo);
    }

    public async Task GuardarPasajeroAsync(Pasajero dato, string tipoDocumento, bool nuevo)
    {
        var tipo = await db.Catalogos.Find(c => c.tipo == "TipoDocumentoIdentidad" && c.codigo == tipoDocumento).FirstOrDefaultAsync();
        if (tipo == null) throw new InvalidOperationException("Seleccione un tipo de documento válido.");
        if (dato.fechaNacimiento > DateTime.Today) throw new InvalidOperationException("La fecha de nacimiento no puede estar en el futuro.");
        dato.tipoDocumento = new TipoDocumento { codigo = tipo.codigo, descripcion = tipo.descripcion };
        if (nuevo) { dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Pasajeros); dato.fechaRegistro = DateTime.UtcNow; }
        else { var anterior = await PasajeroAsync(dato._id) ?? throw new InvalidOperationException("Pasajero inexistente."); dato.idSql = anterior.idSql; dato.fechaRegistro = anterior.fechaRegistro; }
        await GuardarAsync(db.Pasajeros, dato, dato._id, nuevo);
    }

    // ---- Catálogos (punto 7: CRUD de entidades administrables)
    public Task<List<Catalogo>> CatalogosAsync(string? tipo) =>
        db.Catalogos.Find(string.IsNullOrWhiteSpace(tipo) ? Builders<Catalogo>.Filter.Empty : Builders<Catalogo>.Filter.Eq(c => c.tipo, tipo)).SortBy(c => c.tipo).ThenBy(c => c.codigo).ToListAsync();
    public async Task<List<string>> TiposCatalogoAsync() => (await db.Catalogos.Distinct(c => c.tipo, Builders<Catalogo>.Filter.Empty).ToListAsync()).OrderBy(t => t).ToList();
    public Task<Catalogo?> CatalogoAsync(string? id) => ObtenerAsync(db.Catalogos, id);

    public async Task GuardarCatalogoAsync(Catalogo dato, bool nuevo)
    {
        if (nuevo)
        {
            if (!Catalogo.TiposExtensibles.Contains(dato.tipo)) throw new InvalidOperationException("Solo se agregan códigos a los catálogos de tipo de documento y marca de tarjeta.");
            dato._id = ObjectId.GenerateNewId().ToString();
            dato.codigo = dato.codigo.Trim().ToUpperInvariant();
            dato.ocupaInventario = null; dato.activa = null;
            dato.activo ??= true;
        }
        else
        {
            // Tipo, código y comportamiento de inventario no cambian: el sistema depende de ellos
            var anterior = await CatalogoAsync(dato._id) ?? throw new InvalidOperationException("Catálogo inexistente.");
            anterior.descripcion = dato.descripcion.Trim();
            if (anterior.EsExtensible) anterior.activo = dato.activo ?? true;
            dato = anterior;
        }
        await GuardarAsync(db.Catalogos, dato, dato._id, nuevo);
    }

    public async Task EliminarCatalogoAsync(string id)
    {
        var dato = await CatalogoAsync(id) ?? throw new InvalidOperationException("Catálogo inexistente.");
        if (!dato.EsExtensible) throw new InvalidOperationException("Los estados del sistema no se eliminan; solo puede editarse su descripción.");
        if (dato.tipo == "TipoDocumentoIdentidad" && await db.Pasajeros.Find(p => p.tipoDocumento.codigo == dato.codigo).AnyAsync())
            throw new InvalidOperationException("El tipo de documento está registrado en pasajeros. Puede marcarlo como inactivo.");
        if (dato.tipo == "MarcaTarjeta" && await db.Compras.Find(Builders<Compra>.Filter.ElemMatch(c => c.pagos, p => p.marcaTarjeta == dato.codigo)).AnyAsync())
            throw new InvalidOperationException("La marca está registrada en pagos. Puede marcarla como inactiva.");
        await db.Catalogos.DeleteOneAsync(c => c._id == id);
    }

    // ---- Datos del emisor (DP-05): un solo documento, solo consulta y edición
    public Task<DatosEmisor?> EmisorAsync() => db.DatosEmisor.Find(Builders<DatosEmisor>.Filter.Empty).FirstOrDefaultAsync()!;

    public async Task GuardarEmisorAsync(DatosEmisor dato)
    {
        var anterior = await EmisorAsync() ?? throw new InvalidOperationException("No existe el documento del emisor. Ejecute el script de MongoDB.");
        if (dato._id != anterior._id) throw new InvalidOperationException("Registro de emisor no válido.");
        dato.idSql = anterior.idSql;
        await GuardarAsync(db.DatosEmisor, dato, dato._id, false);
    }

    public Task<List<Catalogo>> TiposDocumentoAsync() => db.Catalogos.Find(c => c.tipo == "TipoDocumentoIdentidad").ToListAsync();

    public async Task GuardarItinerarioAsync(Itinerario dato, bool nuevo)
    {
        if (!new[] { "ACTIVO", "INACTIVO" }.Contains(dato.estado)) throw new InvalidOperationException("Estado de itinerario no válido.");
        if (dato.tramos.Count == 0 || dato.tramos.Any(t => !ObjectId.TryParse(t.vueloId, out _)) || dato.tramos.Select(t => t.vueloId).Distinct().Count() != dato.tramos.Count)
            throw new InvalidOperationException("Agregue al menos un vuelo válido sin repetir tramos.");
        var vuelos = await db.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, dato.tramos.Select(t => t.vueloId))).ToListAsync();
        if (vuelos.Count != dato.tramos.Count || vuelos.Any(v => v.estado == "CANCELADO")) throw new InvalidOperationException("Todos los vuelos deben existir y estar habilitados.");
        for (var i = 0; i < dato.tramos.Count; i++) dato.tramos[i].orden = i + 1;
        var porId = vuelos.ToDictionary(v => v._id);
        if (!dato.TieneContinuidad(porId)) throw new InvalidOperationException("El destino de cada tramo debe coincidir con el origen del siguiente.");
        var ordenados = dato.TramosOrdenados().Select(t => porId[t.vueloId]).ToList();
        if (ordenados.Any(v => !v.HorarioValido))
            throw new InvalidOperationException("Todos los vuelos deben tener horarios válidos.");
        if (ordenados.Any(v => v.EsTramoDominical) && !Itinerario.ConexionGalapagosValida(ordenados, MinutosConexion))
            throw new InvalidOperationException("El itinerario dominical debe unir Quito y Galápagos con escala en Guayaquil, el mismo día y con la misma aeronave.");
        for (var i = 1; i < dato.tramos.Count; i++)
        {
            var anterior = porId[dato.tramos[i - 1].vueloId]; var siguiente = porId[dato.tramos[i].vueloId];
            var llegada = anterior.fechaOperacion.Date.Add(TimeOnly.Parse(anterior.frecuencia.horaLlegada).ToTimeSpan());
            var salida = siguiente.fechaOperacion.Date.Add(TimeOnly.Parse(siguiente.frecuencia.horaSalida).ToTimeSpan());
            if (salida < llegada.AddMinutes(MinutosConexion)) throw new InvalidOperationException($"Cada conexión necesita al menos {MinutosConexion} minutos entre la llegada y la siguiente salida.");
            // DP-10: la conexión se opera con la misma aeronave
            if (anterior.aeronave?.aeronaveId != siguiente.aeronave?.aeronaveId) throw new InvalidOperationException("Los tramos de un itinerario deben operarse con la misma aeronave.");
        }
        if (nuevo) { dato._id = ObjectId.GenerateNewId().ToString(); dato.idSql = await SiguienteAsync(db.Itinerarios); }
        else { var anterior = await ItinerarioAsync(dato._id) ?? throw new InvalidOperationException("Itinerario inexistente."); dato.idSql = anterior.idSql; }
        for (var i = 0; i < dato.tramos.Count; i++) dato.tramos[i].idSql = dato.idSql * 100 + i + 1;
        await GuardarAsync(db.Itinerarios, dato, dato._id, nuevo);
    }

    public async Task EliminarItinerarioAsync(string id)
    {
        // Las reservas enlazan vuelos mediante asignaciones, por lo que se conserva
        // el itinerario si cualquiera de sus tramos tiene reservas relacionadas.
        var itinerario = await ItinerarioAsync(id) ?? throw new InvalidOperationException("Itinerario inexistente.");
        if (await db.Asignaciones.Find(Builders<Asignacion>.Filter.In(a => a.vueloId, itinerario.tramos.Select(t => t.vueloId))).AnyAsync()) throw new InvalidOperationException("El itinerario contiene vuelos con pasajeros asignados.");
        await db.Itinerarios.DeleteOneAsync(x => x._id == id);
    }

    public async Task EliminarAeropuertoAsync(string id)
    {
        if (await db.Rutas.Find(r => r.origen.aeropuertoId == id || r.destino.aeropuertoId == id).AnyAsync() || await db.Vuelos.Find(v => v.ruta.origen.aeropuertoId == id || v.ruta.destino.aeropuertoId == id).AnyAsync()) throw new InvalidOperationException("El aeropuerto está utilizado por rutas o vuelos.");
        await db.Aeropuertos.DeleteOneAsync(x => x._id == id);
    }
    public async Task EliminarAeronaveAsync(string id)
    {
        if (await db.Vuelos.Find(v => v.aeronave != null && v.aeronave.aeronaveId == id).AnyAsync()) throw new InvalidOperationException("La aeronave está utilizada por vuelos.");
        await db.Aeronaves.DeleteOneAsync(x => x._id == id);
    }
    public async Task EliminarRutaAsync(string id)
    {
        if (await db.Vuelos.Find(v => v.ruta.rutaId == id).AnyAsync()) throw new InvalidOperationException("La ruta está utilizada por vuelos.");
        await db.Rutas.DeleteOneAsync(x => x._id == id);
    }
    public async Task EliminarVueloAsync(string id)
    {
        if (await db.Asignaciones.Find(a => a.vueloId == id).AnyAsync() || await db.Itinerarios.Find(i => i.tramos.Any(t => t.vueloId == id)).AnyAsync()) throw new InvalidOperationException("El vuelo tiene pasajeros o pertenece a un itinerario.");
        await db.Vuelos.DeleteOneAsync(x => x._id == id);
    }
    public async Task EliminarPasajeroAsync(string id)
    {
        if (await db.Asignaciones.Find(a => a.pasajeroId == id).AnyAsync()) throw new InvalidOperationException("El pasajero tiene asignaciones de vuelos.");
        await db.Pasajeros.DeleteOneAsync(x => x._id == id);
    }
}
