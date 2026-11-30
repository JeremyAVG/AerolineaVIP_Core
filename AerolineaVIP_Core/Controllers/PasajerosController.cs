using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;

namespace AerolineaVIP_Core.Controllers
{
    [Authorize]
    public class PasajerosController : Controller
    {
        private readonly AerolineaMongoContext _context;

        public PasajerosController(AerolineaMongoContext context)
        {
            _context = context;
        }

        // GET: Pasajeros
        public async Task<IActionResult> Index()
        {
            var pasajeros = await _context.Pasajeros
                .Find(Builders<Pasajero>.Filter.Empty)
                .SortBy(p => p.apellidos)
                .ToListAsync();

            return View(pasajeros);
        }

        // GET: Pasajeros/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id) || !ObjectId.TryParse(id, out _))
            {
                return NotFound();
            }

            var pasajero = await _context.Pasajeros
                .Find(p => p._id == id)
                .FirstOrDefaultAsync();

            if (pasajero == null)
            {
                return NotFound();
            }

            var asignaciones = await _context.Asignaciones
                .Find(a => a.pasajeroId == id)
                .ToListAsync();

            var idsVuelos = asignaciones.Select(a => a.vueloId).Distinct().ToList();
            var vuelos = await _context.Vuelos
                .Find(Builders<Vuelo>.Filter.In(v => v._id, idsVuelos))
                .ToListAsync();

            pasajero.CalcularViajes(asignaciones, vuelos);

            return View(pasajero);
        }
    }
}
