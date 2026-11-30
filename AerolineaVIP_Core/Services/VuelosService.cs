using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services
{
    // Listar y detalle de vuelos (MongoDB). Toda la consulta esta aqui, no en el controlador.
    public class VuelosService
    {
        private readonly AerolineaMongoContext _context;

        public VuelosService(AerolineaMongoContext context)
        {
            _context = context;
        }

        public async Task<List<Vuelo>> ListarAsync()
        {
            var vuelos = await _context.Vuelos
                .Find(Builders<Vuelo>.Filter.Empty)
                .SortBy(v => v.fechaOperacion)
                .ToListAsync();

            var asignaciones = await _context.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.Empty);
            Vuelo.CalcularOcupacion(vuelos, asignaciones);
            return vuelos;
        }

        public async Task<Vuelo?> ObtenerDetalleAsync(string? id)
        {
            if (string.IsNullOrEmpty(id) || !ObjectId.TryParse(id, out _))
            {
                return null;
            }

            var vuelo = await _context.Vuelos.Find(v => v._id == id).FirstOrDefaultAsync();
            if (vuelo == null)
            {
                return null;
            }

            var asignaciones = await _context.ObtenerAsignacionesQueOcupanAsync(
                Builders<Asignacion>.Filter.Eq(a => a.vueloId, id));

            Aeronave? aeronave = null;
            if (vuelo.aeronave != null)
            {
                aeronave = await _context.Aeronaves.Find(a => a._id == vuelo.aeronave.aeronaveId).FirstOrDefaultAsync();
            }

            vuelo.CalcularAsientos(aeronave, asignaciones);
            return vuelo;
        }
    }
}
