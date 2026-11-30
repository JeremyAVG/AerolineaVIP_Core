using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers
{
    // Los datos de pasajeros solo los ve el personal (Superusuario, Administrador y Counter)
    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public class PasajerosController : Controller
    {
        private readonly PasajerosService _pasajeros;

        public PasajerosController(PasajerosService pasajeros)
        {
            _pasajeros = pasajeros;
        }

        // GET: Pasajeros
        public async Task<IActionResult> Index()
        {
            return View(await _pasajeros.ListarAsync());
        }

        // GET: Pasajeros/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var pasajero = await _pasajeros.ObtenerDetalleAsync(id);
            if (pasajero == null)
            {
                return NotFound();
            }
            return View(pasajero);
        }
    }
}
