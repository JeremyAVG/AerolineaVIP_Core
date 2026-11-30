using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services
{
    // Listar y detalle de pasajeros (MongoDB)
    public class PasajerosService
    {
        private readonly AerolineaMongoContext _context;

        public PasajerosService(AerolineaMongoContext context)
        {
            _context = context;
        }

        public async Task<List<Pasajero>> ListarAsync()
        {
            return await _context.Pasajeros
                .Find(Builders<Pasajero>.Filter.Empty)
                .SortBy(p => p.apellidos)
                .ToListAsync();
        }

        public async Task<Pasajero?> ObtenerDetalleAsync(string? id)
        {
            if (string.IsNullOrEmpty(id) || !ObjectId.TryParse(id, out _))
            {
                return null;
            }

            var pasajero = await _context.Pasajeros.Find(p => p._id == id).FirstOrDefaultAsync();
            if (pasajero == null)
            {
                return null;
            }

            var asignaciones = await _context.Asignaciones.Find(a => a.pasajeroId == id).ToListAsync();
            var idsVuelos = asignaciones.Select(a => a.vueloId).Distinct().ToList();
            var vuelos = await _context.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, idsVuelos)).ToListAsync();

            pasajero.CalcularViajes(asignaciones, vuelos);
            return pasajero;
        }
    }
}
