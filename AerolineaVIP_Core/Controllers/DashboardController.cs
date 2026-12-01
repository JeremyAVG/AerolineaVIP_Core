using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class DashboardController(DashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index()
    {
        var datos = await dashboard.ObtenerAsync();
        ViewData["Indicadores"] = datos.Indicadores;
        return View(datos.Compras);
    }

    public async Task<IActionResult> Reportes()
    {
        var datos = await dashboard.ObtenerAsync();
        ViewData["Indicadores"] = datos.Indicadores;
        ViewData["EsReporte"] = true;
        return View("Index", datos.Compras);
    }
}
