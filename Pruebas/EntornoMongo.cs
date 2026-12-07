using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace AerolineaVIP.Pruebas;

public sealed class EntornoMongo : IAsyncLifetime
{
    public string Conexion { get; } = Environment.GetEnvironmentVariable("AEROLINEAVIP_MONGO_PRUEBAS")
        ?? "mongodb://127.0.0.1:27017/?serverSelectionTimeoutMS=5000";
    public string Nombre { get; } = $"AerolineaVIP_Pruebas_{Guid.NewGuid():N}";
    public AerolineaMongoContext Datos { get; private set; } = null!;
    public ReservasService Reservas { get; private set; } = null!;
    public VuelosService Vuelos { get; private set; } = null!;
    public AdministracionService Administracion { get; private set; } = null!;

    public static string Id() => ObjectId.GenerateNewId().ToString();

    public async ValueTask InitializeAsync()
    {
        var cliente = new MongoClient(Conexion);
        Datos = new AerolineaMongoContext(cliente.GetDatabase(Nombre));
        await Datos.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
        await Datos.Catalogos.InsertManyAsync(Asignacion.EstadosActivos.Select(estado => new Catalogo
        {
            _id = Id(), tipo = Colecciones.TipoEstadoAsignacion, codigo = estado, descripcion = estado, ocupaInventario = true
        }));

        var filtro = Builders<Asignacion>.Filter.In(a => a.estado, Asignacion.EstadosActivos);
        await Datos.Asignaciones.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<Asignacion>(Builders<Asignacion>.IndexKeys.Ascending(a => a.vueloId).Ascending(a => a.numeroAsiento),
                new CreateIndexOptions<Asignacion> { Name = "ux_asiento_activo_por_vuelo", Unique = true, PartialFilterExpression = filtro }),
            new CreateIndexModel<Asignacion>(Builders<Asignacion>.IndexKeys.Ascending(a => a.vueloId).Ascending(a => a.pasajeroId),
                new CreateIndexOptions<Asignacion> { Name = "ux_pasajero_activo_por_vuelo", Unique = true, PartialFilterExpression = filtro })
        });
        await Datos.Pasajeros.Indexes.CreateOneAsync(new CreateIndexModel<Pasajero>(
            Builders<Pasajero>.IndexKeys.Ascending(p => p.tipoDocumento.codigo).Ascending(p => p.numeroDocumento),
            new CreateIndexOptions { Unique = true }));
        await Datos.Compras.Indexes.CreateOneAsync(new CreateIndexModel<Compra>(
            Builders<Compra>.IndexKeys.Ascending(c => c.claveIdempotencia), new CreateIndexOptions { Unique = true }));

        var aviones = new[] { Aeronave("AV-01"), Aeronave("AV-02"), Aeronave("AV-03", false) };
        await Datos.Aeronaves.InsertManyAsync(aviones);
        Reservas = new ReservasService(Datos, NullLogger<ReservasService>.Instance);
        Vuelos = new VuelosService(Datos);
        Administracion = new AdministracionService(Datos);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public static DateTime Proximo(DayOfWeek dia)
    {
        var fecha = DateTime.UtcNow.Date.AddDays(8);
        while (fecha.DayOfWeek != dia) fecha = fecha.AddDays(1);
        return fecha;
    }

    public static int Dia(DateTime fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    public static Aeronave Aeronave(string matricula, bool disponible = true) => new()
    {
        _id = Id(), matricula = matricula, estado = disponible ? "DISPONIBLE" : "NO_DISPONIBLE",
        modelo = new ModeloAeronave { fabricante = "Embraer", nombre = "Phenom 300E", capacidadAsientos = 7 },
        asientos = Enumerable.Range(1, 7).Select(n => new AsientoAeronave
        {
            numeroAsiento = n, codigo = Asignacion.CodigoAsiento(n), ubicacion = "VENTANA"
        }).ToList()
    };

    private static AeropuertoResumen Aeropuerto(string iata) => new()
    {
        aeropuertoId = iata switch
        {
            "UIO" => "100000000000000000000001",
            "GYE" => "100000000000000000000002",
            "MEC" => "100000000000000000000003",
            _ => "100000000000000000000004"
        },
        codigoIATA = iata, nombre = iata, localidad = iata
    };

    public static Vuelo CrearVuelo(DateTime fecha, string origen, string destino, string salida = "09:00:00",
        string llegada = "10:00:00", Aeronave? avion = null)
    {
        avion ??= Aeronave("AV-01");
        return new()
        {
            _id = Id(), fechaOperacion = fecha.Date, estado = "PROGRAMADO",
            ruta = new RutaVuelo
            {
                rutaId = Id(), origen = Aeropuerto(origen), destino = Aeropuerto(destino),
                tarifaReferencial = origen == "GPS" || destino == "GPS" ? 650m : 450m
            },
            frecuencia = new FrecuenciaVuelo { idSql = 1, diaSemana = Dia(fecha), horaSalida = salida, horaLlegada = llegada },
            aeronave = new AeronaveVuelo
            {
                aeronaveId = avion._id, matricula = avion.matricula, fabricante = avion.modelo.fabricante,
                modelo = avion.modelo.nombre, capacidadAsientos = avion.modelo.capacidadAsientos
            }
        };
    }

    public async Task<Vuelo> VueloAsync(DateTime? fecha = null, string origen = "UIO", string destino = "GYE",
        string salida = "09:00:00", string llegada = "10:00:00", Aeronave? avion = null)
    {
        avion ??= Aeronave("AV-01");
        await Datos.Aeronaves.FindOneAndReplaceAsync(a => a._id == avion._id, avion,
            new FindOneAndReplaceOptions<Aeronave> { IsUpsert = true });
        var vuelo = CrearVuelo(fecha ?? Proximo(DayOfWeek.Tuesday), origen, destino, salida, llegada, avion);
        await Datos.Vuelos.InsertOneAsync(vuelo);
        return vuelo;
    }

    public async Task<Ruta> RutaAsync(Vuelo vuelo, params int[] dias)
    {
        var ruta = new Ruta
        {
            _id = vuelo.ruta.rutaId, activa = true, origen = vuelo.ruta.origen,
            destino = vuelo.ruta.destino, tarifaReferencial = vuelo.Precio,
            frecuencias = dias.Select((dia, indice) => new FrecuenciaRuta
            {
                idSql = 1 + indice, diaSemana = dia, horaSalida = vuelo.frecuencia.horaSalida,
                horaLlegada = vuelo.frecuencia.horaLlegada, activa = true
            }).ToList()
        };
        await Datos.Rutas.InsertOneAsync(ruta);
        return ruta;
    }

    public static Pasajero Pasajero() => new()
    {
        numeroDocumento = "PR-" + Guid.NewGuid().ToString("N")[..16],
        nombres = "Alicia", apellidos = "Pasajera Ficticia", correo = "alicia@example.invalid"
    };

    public async Task<string> ReservarAsync(Vuelo vuelo, string titular, int asiento = 1)
    {
        var (id, mensaje) = await Reservas.CrearAsync(titular, vuelo._id, asiento, Pasajero());
        Assert.True(id != null, mensaje);
        return id!;
    }

    public async Task<(Vuelo Vuelo, string Reserva)> PrepararCheckInAsync(string titular)
    {
        var salidaContinental = DateTime.UtcNow.AddHours(6).AddHours(-5);
        if (salidaContinental.DayOfWeek == DayOfWeek.Sunday)
            salidaContinental = salidaContinental.Date.AddDays(1).AddHours(1);
        if (salidaContinental.Hour >= 22)
            salidaContinental = salidaContinental.Date.AddDays(1).AddHours(1);
        if (salidaContinental.DayOfWeek == DayOfWeek.Sunday)
            salidaContinental = salidaContinental.Date.AddDays(-1).AddHours(23);
        var vuelo = await VueloAsync(salidaContinental, salida: salidaContinental.ToString("HH:mm:ss"),
            llegada: salidaContinental.AddMinutes(45).ToString("HH:mm:ss"));
        Assert.True(vuelo.CheckInHabilitado(DateTime.UtcNow));
        var reserva = await ReservarAsync(vuelo, titular);
        Assert.StartsWith("Compra confirmada", await Reservas.PagarAsync(reserva, titular, false, "7231", "Titular ficticio"));
        return (vuelo, reserva);
    }

    public async Task<Vuelo[]> DomingoAsync()
    {
        var fecha = Proximo(DayOfWeek.Sunday);
        var avion = Aeronave("AV-01");
        var vuelos = new[]
        {
            await VueloAsync(fecha, "UIO", "GYE", "09:00:00", "10:00:00", avion),
            await VueloAsync(fecha, "GYE", "GPS", "11:00:00", "13:00:00", avion),
            await VueloAsync(fecha, "GPS", "GYE", "15:00:00", "17:00:00", avion),
            await VueloAsync(fecha, "GYE", "UIO", "18:00:00", "19:00:00", avion)
        };
        foreach (var grupo in vuelos.Chunk(2))
        {
            await Administracion.GuardarItinerarioAsync(new Itinerario
            {
                referencia = $"IT-{Id()[^12..]}", nombre = "Itinerario de prueba", estado = "ACTIVO",
                tramos = grupo.Select(v => new TramoItinerario { vueloId = v._id }).ToList()
            }, true);
        }
        return vuelos;
    }
}
