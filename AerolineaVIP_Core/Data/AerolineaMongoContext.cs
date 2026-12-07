using AerolineaVIP_Core.Models;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Data
{
    // Unico punto de acceso a MongoDB: aqui se enlazan las colecciones con sus modelos.
    public class AerolineaMongoContext
    {
        public IMongoDatabase Database { get; }
        public IMongoCollection<Catalogo> Catalogos { get; }
        public IMongoCollection<Aeropuerto> Aeropuertos { get; }
        public IMongoCollection<Ruta> Rutas { get; }
        public IMongoCollection<Aeronave> Aeronaves { get; }
        public IMongoCollection<Vuelo> Vuelos { get; }
        public IMongoCollection<Pasajero> Pasajeros { get; }
        public IMongoCollection<Itinerario> Itinerarios { get; }
        public IMongoCollection<Reserva> Reservas { get; }
        public IMongoCollection<Asignacion> Asignaciones { get; }
        public IMongoCollection<Compra> Compras { get; }
        public IMongoCollection<DatosEmisor> DatosEmisor { get; }
        public IMongoCollection<Auditoria> Auditoria { get; }

        public AerolineaMongoContext(IMongoDatabase database)
        {
            Database = database;
            Catalogos = database.GetCollection<Catalogo>(Colecciones.Catalogos);
            Aeropuertos = database.GetCollection<Aeropuerto>(Colecciones.Aeropuertos);
            Rutas = database.GetCollection<Ruta>(Colecciones.Rutas);
            Aeronaves = database.GetCollection<Aeronave>(Colecciones.Aeronaves);
            Vuelos = database.GetCollection<Vuelo>(Colecciones.Vuelos);
            Pasajeros = database.GetCollection<Pasajero>(Colecciones.Pasajeros);
            Itinerarios = database.GetCollection<Itinerario>(Colecciones.Itinerarios);
            Reservas = database.GetCollection<Reserva>(Colecciones.Reservas);
            Asignaciones = database.GetCollection<Asignacion>(Colecciones.Asignaciones);
            Compras = database.GetCollection<Compra>(Colecciones.Compras);
            DatosEmisor = database.GetCollection<DatosEmisor>(Colecciones.DatosEmisor);
            Auditoria = database.GetCollection<Auditoria>(Colecciones.Auditoria);
        }

        // Estados de asignacion que ocupan un asiento (PENDIENTE y CONFIRMADA en el catalogo)
        public async Task<List<Asignacion>> ObtenerAsignacionesQueOcupanAsync(FilterDefinition<Asignacion> filtro)
        {
            var estadosQueOcupan = await Catalogos
                .Find(c => c.tipo == Colecciones.TipoEstadoAsignacion && c.ocupaInventario == true)
                .Project(c => c.codigo)
                .ToListAsync();

            var filtroOcupan = Builders<Asignacion>.Filter.In(a => a.estado, estadosQueOcupan);

            return await Asignaciones
                .Find(Builders<Asignacion>.Filter.And(filtro, filtroOcupan))
                .ToListAsync();
        }
    }
}
