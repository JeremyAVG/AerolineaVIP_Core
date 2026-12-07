using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using AerolineaVIP_Core.Services;

namespace AerolineaVIP_Core.Controllers
{
    public class HomeController : Controller
    {
        private readonly InicioService _inicio;

        public HomeController(InicioService inicio) => _inicio = inicio;

        public async Task<IActionResult> Index()
        {
            return View(await _inicio.AeropuertosAsync());
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewData["Solicitud"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View();
        }
    }
}
