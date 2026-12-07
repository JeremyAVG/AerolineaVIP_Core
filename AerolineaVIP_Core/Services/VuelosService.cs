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

        public async Task<List<Vuelo>> BuscarAsync(string? origen, string? destino, DateTime? fecha, int pasajeros)
        {
            await ReservasService.ExpirarPendientesAsync(_context);
            var filtro = Builders<Vuelo>.Filter.Empty;
            if (!string.IsNullOrWhiteSpace(origen)) filtro &= Builders<Vuelo>.Filter.Eq(v => v.ruta.origen.codigoIATA, origen.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(destino)) filtro &= Builders<Vuelo>.Filter.Eq(v => v.ruta.destino.codigoIATA, destino.Trim().ToUpperInvariant());
            if (fecha.HasValue)
            {
                var inicio = DateTime.SpecifyKind(fecha.Value.Date, DateTimeKind.Utc);
                filtro &= Builders<Vuelo>.Filter.Gte(v => v.fechaOperacion, inicio) & Builders<Vuelo>.Filter.Lt(v => v.fechaOperacion, inicio.AddDays(1));
            }
            var vuelos = await _context.Vuelos.Find(filtro).SortBy(v => v.fechaOperacion).ToListAsync();
            var asignaciones = await _context.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, vuelos.Select(v => v._id)));
            Vuelo.CalcularOcupacion(vuelos, asignaciones);
            if (string.IsNullOrWhiteSpace(origen) && string.IsNullOrWhiteSpace(destino) && !fecha.HasValue) return vuelos;
            var aeronaves = await AeronavesDisponiblesAsync(vuelos);
            return vuelos.Where(v => v.AdmiteReserva && !v.EsTramoDominical &&
                v.AsientosDisponibles >= pasajeros && aeronaves.Contains(v.aeronave!.aeronaveId)).ToList();
        }

        // Pantalla 6 y DP-09: itinerarios activos con escalas (domingo) que coinciden con la búsqueda.
        // La disponibilidad del itinerario es el mínimo de sus tramos.
        public async Task<List<(Itinerario Itinerario, List<Vuelo> Vuelos, int Disponibles)>> BuscarItinerariosAsync(string? origen, string? destino, DateTime? fecha)
        {
            await ReservasService.ExpirarPendientesAsync(_context);
            var resultado = new List<(Itinerario, List<Vuelo>, int)>();
            var itinerarios = await _context.Itinerarios.Find(i => i.estado == "ACTIVO").ToListAsync();
            var ids = itinerarios.SelectMany(i => i.tramos.Select(t => t.vueloId)).Distinct().ToList();
            var porId = (await _context.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, ids)).ToListAsync()).ToDictionary(v => v._id);
            var asignaciones = await _context.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, ids));
            Vuelo.CalcularOcupacion(porId.Values, asignaciones);
            var aeronaves = await AeronavesDisponiblesAsync(porId.Values);
            foreach (var itinerario in itinerarios)
            {
                var vuelos = itinerario.TramosOrdenados().Where(t => porId.ContainsKey(t.vueloId)).Select(t => porId[t.vueloId]).ToList();
                if (vuelos.Count == 0 || vuelos.Count != itinerario.tramos.Count || !itinerario.TieneContinuidad(porId) ||
                    vuelos.Any(v => !v.AdmiteReserva || !aeronaves.Contains(v.aeronave!.aeronaveId))) continue;
                if (vuelos.Any(v => v.EsTramoDominical) && !Itinerario.ConexionGalapagosValida(vuelos, AdministracionService.MinutosConexion)) continue;
                if (!string.IsNullOrWhiteSpace(origen) && vuelos[0].ruta.origen.codigoIATA != origen.Trim().ToUpperInvariant()) continue;
                if (!string.IsNullOrWhiteSpace(destino) && vuelos[^1].ruta.destino.codigoIATA != destino.Trim().ToUpperInvariant()) continue;
                if (fecha.HasValue && vuelos[0].fechaOperacion.Date != fecha.Value.Date) continue;
                resultado.Add((itinerario, vuelos, vuelos.Min(v => v.AsientosDisponibles ?? 0)));
            }
            return resultado.OrderBy(r => r.Item2[0].SalidaUtc).ToList();
        }

        private async Task<HashSet<string>> AeronavesDisponiblesAsync(IEnumerable<Vuelo> vuelos)
        {
            var ids = vuelos.Where(v => v.aeronave != null).Select(v => v.aeronave!.aeronaveId).Distinct();
            var aeronaves = await _context.Aeronaves.Find(Builders<Aeronave>.Filter.In(a => a._id, ids)).ToListAsync();
            return aeronaves.Where(a => a.PuedeAsignarse()).Select(a => a._id).ToHashSet();
        }

        public async Task<Vuelo?> ObtenerDetalleAsync(string? id)
        {
            await ReservasService.ExpirarPendientesAsync(_context);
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

            vuelo.AeronaveFueraDeServicio = aeronave?.PuedeAsignarse() != true;
            vuelo.CalcularAsientos(aeronave, asignaciones);
            return vuelo;
        }
    }
}
