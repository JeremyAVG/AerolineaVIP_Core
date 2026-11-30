using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers
{
    [Authorize]
    public class VuelosController : Controller
    {
        private readonly VuelosService _vuelos;

        public VuelosController(VuelosService vuelos)
        {
            _vuelos = vuelos;
        }

        // GET: Vuelos
        public async Task<IActionResult> Index()
        {
            return View(await _vuelos.ListarAsync());
        }

        // GET: Vuelos/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var vuelo = await _vuelos.ObtenerDetalleAsync(id);
            if (vuelo == null)
            {
                return NotFound();
            }
            return View(vuelo);
        }
    }
}
