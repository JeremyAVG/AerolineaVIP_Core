using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class DashboardController(DashboardService dashboard) : Controller
{
    // Pantalla 17: panel del administrador con filtros de fecha y estado
    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, string? estado)
    {
        var datos = await dashboard.ObtenerAsync(desde, hasta, estado);
        ViewData["Indicadores"] = datos.Indicadores;
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd"); ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd"); ViewBag.Estado = estado;
        return View(datos.Compras);
    }

    // Pantalla 21: consultas y reportes administrativos
    public async Task<IActionResult> Reportes(DateTime? desde, DateTime? hasta, string? agrupacion)
    {
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd"); ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd"); ViewBag.Agrupacion = DashboardService.Agrupaciones.Contains(agrupacion) ? agrupacion : "ruta";
        return View(await dashboard.ReporteAsync(desde, hasta, agrupacion));
    }

    public async Task<IActionResult> ExportarCsv(DateTime? desde, DateTime? hasta, string? agrupacion) =>
        File(await dashboard.ReporteCsvAsync(desde, hasta, agrupacion), "text/csv", "reporte_aerolinea_vip.csv");
}
